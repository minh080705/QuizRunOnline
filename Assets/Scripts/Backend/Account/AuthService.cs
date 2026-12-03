using System;
using System.Threading.Tasks;
using Firebase;
using Firebase.Auth;
using UnityEngine;
#if UNITY_ANDROID && !UNITY_EDITOR && GOOGLE_SIGNIN
using Google;
#endif

/// <summary>
/// Đăng nhập Firebase. Trên Android dùng Google Sign-In (cần plugin + define GOOGLE_SIGNIN).
/// Trong Editor (hoặc khi chưa có plugin) dùng đăng nhập ẩn danh để test luồng dữ liệu.
/// </summary>
public class AuthService : MonoBehaviour
{
    public static AuthService Instance { get; private set; }

    [Tooltip("Web client ID (OAuth 2.0, loại Web) lấy trong Firebase > Authentication > Google.")]
    [SerializeField] private string webClientId;

    private FirebaseAuth auth;
    private bool signingIn; // chặn bấm đăng nhập chồng lên nhau

    // Thời hạn để plugin Google không làm giao diện treo mãi ở "Đang đăng nhập..." (xem WaitForGoogleAsync).
    // Lúc hộp chọn tài khoản đang mở thì KHÔNG tính giờ: người dùng có thể đang thêm tài khoản, gõ mật khẩu, mã 2 bước.
    private const float ChooserOpenTimeoutSeconds = 15f;  // bấm đăng nhập mà hộp chọn tài khoản không mở
    private const float GoogleResultTimeoutSeconds = 10f; // hộp chọn đã đóng mà plugin chưa trả kết quả
    internal const int FirebaseTimeoutSeconds = 15;       // mỗi lệnh Firebase Auth / Firestore (mất mạng thì không trả lời)

#if UNITY_ANDROID && !UNITY_EDITOR && GOOGLE_SIGNIN
    // Plugin chỉ cho gán Configuration khi chưa có DefaultInstance, hoặc gán lại ĐÚNG object cũ: tạo object mới mỗi lần
    // bấm sẽ ném SignInException(DeveloperError) ngay, nên lần bấm thứ 2 không mở hộp chọn tài khoản. Vì vậy chỉ tạo một lần.
    private GoogleSignInConfiguration googleConfig;
#endif

    // Chế độ cục bộ (BackendMode.UseFirebase == false): chỉ giữ id trong bộ nhớ.
    private string localUserId;

    public string UserId => BackendMode.UseFirebase ? auth?.CurrentUser?.UserId : localUserId;
    public string DisplayName => BackendMode.UseFirebase ? auth?.CurrentUser?.DisplayName : null;
    public string Email => BackendMode.UseFirebase ? auth?.CurrentUser?.Email : null;
    public bool IsSignedIn => !string.IsNullOrEmpty(UserId);

    public event Action OnSignedIn;
    public event Action OnSignedOut;

    private void Awake()
    {
        if (Instance != null) { Destroy(gameObject); return; }
        Instance = this;
        DontDestroyOnLoad(gameObject);
    }

    private async Task<bool> EnsureInitAsync()
    {
        if (auth != null) return true;

        DependencyStatus status = await FirebaseApp.CheckAndFixDependenciesAsync();
        if (status != DependencyStatus.Available)
        {
            Debug.LogError($"[Auth] Firebase dependency lỗi: {status}");
            return false;
        }

        DisableFirestoreCacheInEditor();
        auth = FirebaseAuth.DefaultInstance;
        return true;
    }

    /// <summary>
    /// Firestore lưu cache offline vào %LOCALAPPDATA%\firestore (LevelDB). Hai Editor chạy cùng lúc (ParrelSync)
    /// cùng mở thư mục này: bản thứ hai không lấy được khóa file và Firestore làm văng cả Editor.
    /// Editor không cần cache offline nên tắt đi. Phải đặt trước lần dùng Firestore đầu tiên.
    /// </summary>
    private static void DisableFirestoreCacheInEditor()
    {
#if UNITY_EDITOR
        try
        {
            var settings = Firebase.Firestore.FirebaseFirestore.DefaultInstance.Settings;
            if (settings.PersistenceEnabled) settings.PersistenceEnabled = false;
        }
        catch (Exception e)
        {
            Debug.LogWarning($"[Auth] Không tắt được cache Firestore (Firestore đã được dùng trước đó?): {e.Message}");
        }
#endif
    }

    /// <summary>Dùng session đã lưu nếu có, trả về true khi đã đăng nhập.</summary>
    public async Task<bool> TryRestoreSessionAsync()
    {
        if (!BackendMode.UseFirebase) return IsSignedIn;

        if (!await EnsureInitAsync()) return false;
        if (auth.CurrentUser == null) return false;

        OnSignedIn?.Invoke();
        return true;
    }

    public async Task<bool> SignInAsync()
    {
        if (signingIn) return false;
        signingIn = true;
        try
        {
            return await SignInCoreAsync();
        }
        catch (Exception e)
        {
            Debug.LogError($"[Auth] Đăng nhập thất bại: {e}");
            return false;
        }
        finally
        {
            signingIn = false;
        }
    }

    // Chờ task tối đa seconds giây; quá hạn thì ném TimeoutException (task cũ bị bỏ, không chặn lần thử sau).
    // Dùng chung cho UserProfileService (Firestore cũng chờ mãi khi mất mạng).
    internal static async Task<T> WithTimeout<T>(Task<T> task, int seconds, string what)
    {
        await WithTimeout((Task)task, seconds, what);
        return await task;
    }

    internal static async Task WithTimeout(Task task, int seconds, string what)
    {
        if (await Task.WhenAny(task, Task.Delay(seconds * 1000)) != task)
            throw new TimeoutException($"{what} không phản hồi sau {seconds} giây (mất mạng?).");
        await task;
    }

    // Chờ kết quả Google Sign-In. Hộp chọn tài khoản là Activity riêng nên lúc nó mở game mất focus (Application.isFocused):
    // - chưa mất focus lần nào sau ChooserOpenTimeoutSeconds: hộp chọn không mở được;
    // - đang mất focus: người dùng đang thao tác, chờ bao lâu cũng được;
    // - có focus lại (hộp chọn đã đóng): plugin phải trả kết quả trong GoogleResultTimeoutSeconds.
    //   Mất focus lần nữa (vd. màn hình cấp quyền mở tiếp) thì quay lại chờ không giới hạn.
    private static async Task<T> WaitForGoogleAsync<T>(Task<T> task)
    {
        float startedAt = Time.realtimeSinceStartup;
        bool chooserOpened = false;
        float refocusedAt = -1f; // < 0: hộp chọn chưa đóng

        while (!task.IsCompleted)
        {
            float now = Time.realtimeSinceStartup;
            if (!Application.isFocused)
            {
                chooserOpened = true;
                refocusedAt = -1f;
            }
            else if (chooserOpened && refocusedAt < 0f)
            {
                refocusedAt = now;
            }

            if (!chooserOpened && now - startedAt > ChooserOpenTimeoutSeconds)
                throw new TimeoutException($"Hộp chọn tài khoản Google không mở sau {ChooserOpenTimeoutSeconds:0} giây.");
            if (refocusedAt >= 0f && now - refocusedAt > GoogleResultTimeoutSeconds)
                throw new TimeoutException($"Google Sign-In không trả kết quả {GoogleResultTimeoutSeconds:0} giây sau khi đóng hộp chọn tài khoản.");

            await Task.Delay(100); // tiếp tục trên main thread (Unity SynchronizationContext) nên đọc được Time/Application
        }
        return await task;
    }

    private async Task<bool> SignInCoreAsync()
    {
        if (!BackendMode.UseFirebase)
        {
            localUserId = "local-" + Guid.NewGuid().ToString("N");
            OnSignedIn?.Invoke();
            return true;
        }

        if (!await EnsureInitAsync()) return false;

        try
        {
#if UNITY_ANDROID && !UNITY_EDITOR && GOOGLE_SIGNIN
            if (string.IsNullOrEmpty(webClientId))
            {
                Debug.LogError("[Auth] Chưa gán Web client ID cho AuthService.");
                return false;
            }

            GoogleSignInUser googleUser = await WaitForGoogleAsync(GetGoogle().SignIn());
            Debug.Log("[Auth] Google OK, đang đăng nhập Firebase...");
            Credential credential = GoogleAuthProvider.GetCredential(googleUser.IdToken, null);
            await WithTimeout(auth.SignInWithCredentialAsync(credential), FirebaseTimeoutSeconds, "Firebase Auth");
            Debug.Log("[Auth] Firebase OK.");
#elif UNITY_EDITOR
            // Editor: Google Sign-In không chạy được, dùng ẩn danh (bật Anonymous trong Firebase > Authentication).
            await WithTimeout(auth.SignInAnonymouslyAsync(), FirebaseTimeoutSeconds, "Firebase Auth");
#else
            Debug.LogError("[Auth] Build này chưa có Google Sign-In (cần Android + plugin + define GOOGLE_SIGNIN).");
            return false;
#endif
        }
#if UNITY_ANDROID && !UNITY_EDITOR && GOOGLE_SIGNIN
        catch (GoogleSignIn.SignInException e)
        {
            // Người dùng hủy hộp chọn tài khoản cũng rơi vào đây: không coi là lỗi nghiêm trọng.
            Debug.LogWarning($"[Auth] Google Sign-In không hoàn tất: {e.Status} - {e.Message}");
            return false;
        }
#endif
        catch (OperationCanceledException)
        {
            Debug.Log("[Auth] Người dùng đã hủy hộp chọn tài khoản.");
            return false;
        }
        catch (Exception e)
        {
            Debug.LogError($"[Auth] Đăng nhập thất bại: {e}");
            return false;
        }

        OnSignedIn?.Invoke();
        return true;
    }

    public void SignOut()
    {
        if (!BackendMode.UseFirebase)
        {
            localUserId = null;
            OnSignedOut?.Invoke();
            return;
        }

        if (auth == null) return;
        auth.SignOut();
#if UNITY_ANDROID && !UNITY_EDITOR && GOOGLE_SIGNIN
        GoogleClientCall("signOut"); // lần sau phải chọn lại tài khoản
#endif
        OnSignedOut?.Invoke();
    }

#if UNITY_ANDROID && !UNITY_EDITOR && GOOGLE_SIGNIN
    // Gán lại đúng object cấu hình cũ (gán object khác sau khi plugin đã tạo instance sẽ ném lỗi) rồi lấy instance của plugin.
    // Sau khi chọn tài khoản xong, plugin tự đặt lại trạng thái nên lần bấm sau (kể cả sau khi hủy) không cần reset thêm.
    private GoogleSignIn GetGoogle()
    {
        if (googleConfig == null)
        {
            googleConfig = new GoogleSignInConfiguration
            {
                WebClientId = webClientId,
                UseGameSignIn = false,
                RequestIdToken = true,
                RequestEmail = true,
            };
        }
        GoogleSignIn.Configuration = googleConfig;
        return GoogleSignIn.DefaultInstance;
    }

    // Đăng xuất / thu hồi quyền bằng GoogleSignInClient của Play Services, KHÔNG qua plugin (google-signin-unity 1.0.4):
    // - plugin.SignOut() chỉ chạy trên GoogleApiClient của chính plugin: client chưa có (phiên khôi phục lúc mở app) thì
    //   không làm gì, nên lần sau Google tự đăng nhập lại tài khoản cũ; client đã ngắt thì Java ném IllegalStateException
    //   qua JNI và game văng.
    // - plugin.Disconnect() chỉ ngắt GoogleApiClient (không thu hồi quyền) và làm lần SignOut sau đó văng như trên.
    // GoogleSignInClient lưu trạng thái theo app nên dùng được bất kể plugin đang ở trạng thái nào; lỗi Java ở đây
    // thành AndroidJavaException bắt được trong C#.
    private static void GoogleClientCall(string method)
    {
        try
        {
            using (var unityPlayer = new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
            using (var activity = unityPlayer.GetStatic<AndroidJavaObject>("currentActivity"))
            using (var options = new AndroidJavaClass("com.google.android.gms.auth.api.signin.GoogleSignInOptions"))
            using (var defaultSignIn = options.GetStatic<AndroidJavaObject>("DEFAULT_SIGN_IN"))
            using (var googleSignIn = new AndroidJavaClass("com.google.android.gms.auth.api.signin.GoogleSignIn"))
            using (var client = googleSignIn.CallStatic<AndroidJavaObject>("getClient", activity, defaultSignIn))
            using (client.Call<AndroidJavaObject>(method)) { } // trả về Task chạy nền, không cần chờ
        }
        catch (Exception e)
        {
            Debug.LogWarning($"[Auth] Google {method} lỗi: {e.Message}");
        }
    }
#endif

    /// <summary>Xóa tài khoản Auth. Có thể lỗi nếu phiên đăng nhập quá cũ (cần đăng nhập lại).</summary>
    public async Task<bool> DeleteAccountAsync()
    {
        if (!BackendMode.UseFirebase)
        {
            localUserId = null;
            OnSignedOut?.Invoke();
            return true;
        }

        if (auth?.CurrentUser == null) return false;
        try
        {
            await auth.CurrentUser.DeleteAsync();
#if UNITY_ANDROID && !UNITY_EDITOR && GOOGLE_SIGNIN
            GoogleClientCall("revokeAccess"); // thu hồi quyền đã cấp cho app
#endif
        }
        catch (Exception e)
        {
            Debug.LogError($"[Auth] Xóa tài khoản thất bại (thử đăng nhập lại rồi xóa): {e}");
            return false;
        }

        OnSignedOut?.Invoke();
        return true;
    }
}
