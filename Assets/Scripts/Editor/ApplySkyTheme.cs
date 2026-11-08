using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Công cụ dùng một lần: đổi toàn bộ giao diện (nền, thẻ, nút, chữ) của AccountScene, LobbyScene, ShopScene và các prefab
/// Generated mà chúng dùng sang bộ màu "trời xanh - mặt trời vàng - mây trắng" của ảnh nền MenuScene.
/// MenuScene và RaceScene giữ nguyên.
/// Menu: Tools > QuizRun > Apply Sky Theme. Tự mở từng scene/prefab, đổi màu, lưu, rồi mở lại scene đang làm.
///
/// Vai trò màu:
///  - Nền màn hình: giống MenuScene, ảnh MenuBackground (phủ kín, không méo) hiện 48% trên lớp xanh rêu đậm, đỡ chói mắt.
///    Chữ đặt thẳng trên nền (tiêu đề, tên phòng, trạng thái) màu trắng như ở Menu.
///  - Thẻ nội dung (YellowCards): vàng giống thẻ tạo phòng; bên trong ô nhập, rãnh trượt, chip, nút phụ trắng, nút chính xanh.
///  - Hộp thoại, bảng bật lên: trắng (nút phụ bên trong vàng).   - Nút chính, thanh trượt: xanh.
///  - Nút phụ và chip nằm thẳng trên ảnh nền (WhiteOnBackground): trắng.   - Tab Shop đang chọn: vàng.
///  - Ô nhập, nền icon, rãnh thanh trượt: xanh rất nhạt.   - Chữ: xanh đậm; nhãn phụ: xanh xám; số xu/giá: vàng đậm.
///  - Giữ nguyên: nút đỏ xác nhận rời (cảnh báo), nút đăng nhập Google (ảnh riêng).
///  - Dòng gợi ý trên nút Sẵn sàng (Lobby) có dải nền xanh đậm để đọc được trên ảnh.
/// Nhận diện vai trò theo màu hiện tại của từng phần tử (và tên với vài trường hợp đặc biệt). Chạy lại nhiều lần không sao.
/// Chạy xong có thể xóa file này.
/// </summary>
public static class ApplySkyTheme
{
    // ---------- Bảng màu ----------
    private static readonly Color Sky = Hex("52C6FE");         // xanh trời: nút chính, thanh trượt
    private static readonly Color SkyLight = Hex("DDF3FF");    // xanh rất nhạt: ô nhập, nền icon, rãnh trượt
    private static readonly Color SkyDeep = Hex("1E9BE0");     // xanh đậm hơn cho chữ trạng thái trên nền trắng
    private static readonly Color Sun = Hex("FEEE7F");         // vàng: điểm nhấn, nút phụ
    private static readonly Color SunDeep = Hex("D99A00");     // vàng đậm: số xu, giá (đọc được trên nền trắng)
    private static readonly Color White = Color.white;
    private static readonly Color Ink = Hex("12395E");         // chữ chính
    private static readonly Color InkSoft = Hex("5A84A8");     // nhãn phụ, gợi ý
    private static readonly Color Placeholder = Hex("9DB9D0");
    private static readonly Color SunInk = Hex("6B5A10");      // nhãn phụ trên thẻ vàng
    private static readonly Color RowAccent = Hex("0E6FB0");   // tên chủ phòng / "Sẵn sàng" trên thẻ vàng
    private static readonly Color Overlay = new Color(0.043f, 0.165f, 0.271f, 0.55f); // nền tối sau hộp thoại
    private const string Danger = "E5484D";

    // Nền giống MenuScene: ảnh nền ở 48% đặt trên lớp màu tối (Canvas/Background của MenuScene).
    private static readonly Color BackdropBase = Hex("1A3B3B");
    private const float BackdropAlpha = 0.48f;

    private const string BackgroundSpritePath = "Assets/Icon/MenuScene/MenuBackground.png";
    private const string BackdropName = "SkyBackdrop";

    private static readonly string[] ScenePaths =
    {
        "Assets/Scenes/AccountScene.unity",
        "Assets/Scenes/LobbyScene.unity",
        "Assets/Scenes/ShopScene.unity",
    };

    private static readonly string[] PrefabPaths =
    {
        "Assets/Prefabs/UI/Generated/PickerCard_Generated.prefab",
        "Assets/Prefabs/UI/Generated/PlayerRow_Generated.prefab",
        "Assets/Prefabs/UI/Generated/RoomItem_Generated.prefab",
        "Assets/Prefabs/UI/Generated/ShopCard_Generated.prefab",
    };

    // Nền phủ cả màn hình: thay bằng ảnh trời.
    private static readonly string[] FullScreenBackgrounds =
    {
        "ProfilePanel (Generated)", "ShopBackground (Generated)", "LobbyBackground (Generated)",
    };

    // Chip nhỏ hiển thị số (xu, số người): vàng thay vì trắng.
    private static readonly string[] Chips = { "CoinChip", "PlayerCountChip" };

    // Thẻ nội dung dùng nền vàng giống thẻ tạo phòng (thẻ vàng, ô trắng, nút xanh).
    private static readonly string[] YellowCards =
    {
        "MatchSettingsCard", "PlayerRow_Generated", "RoomItem_Generated", // Lobby
        "NameCard", "CoinCard",                                           // Account
        "ShopCard_Generated", "SkinCharacterSelector",                    // Shop
    };
    // Nút phụ và chip nằm thẳng trên ảnh nền thì trắng (vàng đã dành cho thẻ).
    private static readonly string[] WhiteOnBackground =
    {
        "AccountButton", "PlayerCountChip", "MenuButton", "SignOutButton", "BackButton", "CoinChip",
    };
    // Chữ trên thẻ vàng tô xanh đậm (tiêu đề, tên, con số); chữ còn lại là nhãn phụ màu nâu vàng.
    private static readonly string[] YellowCardStrongTexts =
    {
        "Title", "RoomNameText", "Name", "NameText", "Price", "CoinText", "SkinCharacterNameText",
    };
    private const string ReadyHintName = "ReadyHint";

    [MenuItem("Tools/QuizRun/Apply Sky Theme")]
    private static void Apply()
    {
        Sprite sky = AssetDatabase.LoadAssetAtPath<Sprite>(BackgroundSpritePath);
        if (sky == null)
        {
            EditorUtility.DisplayDialog("Apply Sky Theme", $"Không tìm thấy sprite {BackgroundSpritePath}.", "OK");
            return;
        }
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        var setup = EditorSceneManager.GetSceneManagerSetup();

        foreach (string path in ScenePaths)
        {
            Scene scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
            foreach (GameObject root in scene.GetRootGameObjects())
                ThemeTree(root, sky, isScene: true);

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            Debug.Log($"[ApplySkyTheme] Đã đổi {path}.");
        }

        foreach (string path in PrefabPaths)
        {
            GameObject root = PrefabUtility.LoadPrefabContents(path);
            if (root == null)
            {
                Debug.LogWarning($"[ApplySkyTheme] Không mở được {path}.");
                continue;
            }
            ThemeTree(root, sky, isScene: false);
            PrefabUtility.SaveAsPrefabAsset(root, path);
            PrefabUtility.UnloadPrefabContents(root);
            Debug.Log($"[ApplySkyTheme] Đã đổi {path}.");
        }

        if (setup != null && setup.Length > 0) EditorSceneManager.RestoreSceneManagerSetup(setup);
        Debug.Log("[ApplySkyTheme] Xong.");
    }

    // isScene = false với prefab: prefab (thẻ, hàng) không bao giờ là nền màn hình, nên không tô chữ "nằm trên nền" thành trắng.
    private static void ThemeTree(GameObject root, Sprite sky, bool isScene)
    {
        // Thu thập trước rồi mới sửa, vì bước nền có thể thêm object con mới.
        Image[] images = root.GetComponentsInChildren<Image>(true);
        TMP_Text[] texts = root.GetComponentsInChildren<TMP_Text>(true);

        foreach (Image image in images) ThemeImage(image, sky);
        foreach (TMP_Text text in texts) ThemeText(text);
        foreach (ShopUI shop in root.GetComponentsInChildren<ShopUI>(true)) ThemeShopTabs(shop);
        foreach (PlayerRowUI row in root.GetComponentsInChildren<PlayerRowUI>(true)) ThemePlayerRow(row);

        // Ghi đè theo tên, chạy sau bước chung và không phụ thuộc màu hiện tại (chạy lại nhiều lần vẫn ra cùng kết quả).
        foreach (Image image in images)
        {
            string name = image.gameObject.name;
            if (System.Array.IndexOf(YellowCards, name) >= 0)
            {
                ThemeYellowCard(image);
            }
            else if (System.Array.IndexOf(WhiteOnBackground, name) >= 0 && FindYellowCard(image.transform) == null)
            {
                Set(image, White);
                foreach (TMP_Text t in image.GetComponentsInChildren<TMP_Text>(true)) Set(t, Ink);
            }
        }
        foreach (TMP_Text text in texts)
        {
            if (text.gameObject.name == ReadyHintName) ThemeHintOnBackground(text);
            else if (isScene && IsOnBackground(text)) Set(text, White);
        }
    }

    /// <summary>
    /// Chữ nằm thẳng trên nền màn hình (không có thẻ, nút, chip, ô nhập nào phía sau): đi ngược lên cha, gặp Image đặc
    /// trước khi tới nền thì là chữ trong thẻ. Image gần như trong suốt (Viewport của ScrollView) được bỏ qua.
    /// </summary>
    private static bool IsOnBackground(TMP_Text text)
    {
        if (text.GetComponentInParent<Button>(true) != null || text.GetComponentInParent<TMP_InputField>(true) != null) return false;

        for (Transform t = text.transform.parent; t != null; t = t.parent)
        {
            if (!t.TryGetComponent(out Image img) || img.color.a < 0.05f) continue;
            return System.Array.IndexOf(FullScreenBackgrounds, t.name) >= 0 || t.GetComponent<Canvas>() != null;
        }
        return true; // không có gì phía sau ngoài nền camera
    }

    private static Transform FindYellowCard(Transform t)
    {
        for (Transform p = t.parent; p != null; p = p.parent)
            if (System.Array.IndexOf(YellowCards, p.name) >= 0) return p;
        return null;
    }

    // Thẻ vàng: ô nhập, rãnh trượt, chip, nút phụ bên trong thành trắng; nút chính giữ xanh; chữ xanh đậm, nhãn phụ nâu vàng.
    private static void ThemeYellowCard(Image card)
    {
        SetKeepNothing(card, Sun);
        string skyHex = ColorUtility.ToHtmlStringRGB(Sky);

        foreach (Image img in card.GetComponentsInChildren<Image>(true))
        {
            if (img == card) continue;
            Button button = img.GetComponent<Button>();
            if (button != null && button.targetGraphic == img)
            {
                string hex = ColorUtility.ToHtmlStringRGB(img.color);
                if (hex != Danger && hex != skyHex) Set(img, White); // nút chính (xanh) và nút đỏ giữ nguyên
                continue;
            }
            if (img.GetComponent<TMP_InputField>() != null) { Set(img, White); continue; }
            if (img.GetComponentInParent<Slider>(true) != null)
            {
                if (img.name == "Background") Set(img, White);
                else if (img.name == "Fill" || img.name == "Handle") Set(img, Sky); // núm trắng sẽ lẫn vào rãnh trắng
                continue;
            }
            if (img.name.Contains("Chip")) Set(img, White);
        }

        foreach (TMP_Text t in card.GetComponentsInChildren<TMP_Text>(true))
        {
            Button b = t.GetComponentInParent<Button>(true);
            if (b != null && b.targetGraphic != null && ColorUtility.ToHtmlStringRGB(b.targetGraphic.color) == Danger) continue;

            string n = t.gameObject.name;
            Transform parent = t.transform.parent;
            bool inChip = parent != null && parent.name.Contains("Chip");
            bool inInput = t.GetComponentInParent<TMP_InputField>(true) != null;

            if (inInput) Set(t, n == "Placeholder" ? Placeholder : Ink);
            else if (b != null || inChip || n.EndsWith("ValueText") || System.Array.IndexOf(YellowCardStrongTexts, n) >= 0) Set(t, Ink);
            else Set(t, SunInk);
        }
    }

    // Chữ nằm thẳng trên ảnh nền (dòng gợi ý trên nút Sẵn sàng): chữ trắng trên dải xanh đậm mờ (thẻ <mark> của TMP).
    private static void ThemeHintOnBackground(TMP_Text text)
    {
        string raw = text.text;
        int open = raw.IndexOf("<mark");
        if (open >= 0)
        {
            int start = raw.IndexOf('>', open) + 1;
            int end = raw.LastIndexOf("</mark>");
            raw = end > start ? raw.Substring(start, end - start) : raw;
        }
        text.text = $"<mark=#12395E99> {raw.Trim()} </mark>";
        text.richText = true;
        Set(text, White);
    }

    // ---------- Ảnh / nền ----------

    private static void ThemeImage(Image image, Sprite sky)
    {
        string name = image.gameObject.name;
        string hex = ColorUtility.ToHtmlStringRGB(image.color);
        Button button = image.GetComponent<Button>();

        if (System.Array.IndexOf(FullScreenBackgrounds, name) >= 0)
        {
            SetBackdrop(image, sky);
            return;
        }

        // Canvas của Lobby có ảnh nền cũ (dưới nước) nằm sau LobbyBackground: thay bằng lớp màu tối như MenuScene.
        if (image.GetComponent<Canvas>() != null)
        {
            image.sprite = null;
            SetKeepNothing(image, BackdropBase);
            return;
        }

        if (button != null && button.targetGraphic == image)
        {
            ThemeButton(image, button, hex);
            return;
        }

        bool chip = System.Array.IndexOf(Chips, name) >= 0;
        switch (hex)
        {
            case "262B52": Set(image, chip ? Sun : White); break;   // thẻ, bảng, hàng danh sách
            case "171A33": Set(image, chip ? Sun : SkyLight); break; // ô nhập
            case "343A70": Set(image, SkyLight); break;              // nền icon, rãnh thanh trượt
            case "3ECF8E": Set(image, Sky); break;                   // phần đã kéo của thanh trượt
            case "476F9B":                                           // thẻ cài đặt trận
            case "446B95":                                           // hàng người chơi
            case "1F2347": Set(image, White); break;                 // bảng chọn nhân vật
            case "FFC83D": Set(image, Sun); break;                   // dấu đang chọn
            case "050612": SetKeepNothing(image, Overlay); break;    // nền tối sau hộp thoại
        }
    }

    private static void ThemeButton(Image image, Button button, string hex)
    {
        if (hex == Danger) return; // nút xác nhận rời: giữ đỏ

        // Nút có ảnh riêng (vd. đăng nhập Google) thì giữ nguyên.
        if (image.sprite != null && AssetDatabase.GetAssetPath(image.sprite) != "Resources/unity_builtin_extra") return;

        bool redLabel = false;
        foreach (TMP_Text t in button.GetComponentsInChildren<TMP_Text>(true))
            if (ColorUtility.ToHtmlStringRGB(t.color) == Danger) redLabel = true;

        switch (hex)
        {
            case "52C6FE":                  // nút chính (đã xanh)
            case "3ECF8E": Set(image, Sky); break;
            case "FFC83D":
            case "FEEE7F": Set(image, Sun); break;
            case "262B52": Set(image, White); break; // tab chưa chọn (ShopUI tô lại lúc chạy)
            case "FFFFFF":
            case "2B3160":
            case "B82302":
                // Nút phụ: vàng để nổi trên thẻ trắng. "Thoát phòng" (chữ đỏ) giữ nền trắng.
                Set(image, redLabel ? White : Sun);
                break;
        }
    }

    // Nền phủ màn hình: lớp màu tối + một ảnh con phủ kín (giữ tỉ lệ, cắt phần thừa) ở 48%, nằm dưới cùng.
    private static void SetBackdrop(Image image, Sprite sky)
    {
        Color faded = new Color(1f, 1f, 1f, BackdropAlpha);

        // LobbyBackground đã là ảnh MenuBackground: chỉ làm mờ như Menu (lớp tối nằm ở ảnh của Canvas phía sau).
        if (image.sprite == sky)
        {
            SetKeepNothing(image, faded);
            return;
        }

        image.sprite = null;
        SetKeepNothing(image, BackdropBase);

        Transform existing = image.transform.Find(BackdropName);
        if (existing != null)
        {
            SetKeepNothing(existing.GetComponent<Image>(), faded);
            return;
        }

        var go = new GameObject(BackdropName, typeof(RectTransform), typeof(Image), typeof(AspectRatioFitter));
        go.layer = image.gameObject.layer;
        go.transform.SetParent(image.transform, false);
        go.transform.SetSiblingIndex(0);

        var backdrop = go.GetComponent<Image>();
        backdrop.sprite = sky;
        backdrop.raycastTarget = false;
        backdrop.color = faded;

        var fitter = go.GetComponent<AspectRatioFitter>();
        fitter.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
        fitter.aspectRatio = sky.rect.width / sky.rect.height;
    }

    // ---------- Chữ ----------

    private static void ThemeText(TMP_Text text)
    {
        // Chữ trên nút đỏ giữ trắng.
        Button parentButton = text.GetComponentInParent<Button>(true);
        if (parentButton != null && parentButton.targetGraphic != null
            && ColorUtility.ToHtmlStringRGB(parentButton.targetGraphic.color) == Danger)
            return;

        switch (ColorUtility.ToHtmlStringRGB(text.color))
        {
            case "FFFFFF":
            case "2B3160":
            case "073B27":
            case "323232":
            case "000000":
            case "3A2A00": Set(text, Ink); break;
            case "AAB0D8":
            case "D6DAF5": Set(text, InkSoft); break;
            case "6F76AB": Set(text, Placeholder); break;
            case "FFC83D": Set(text, SunDeep); break;   // số xu, giá, giá trị thanh trượt
            case "3ECF8E": Set(text, SkyDeep); break;   // dòng trạng thái
        }
    }

    // ---------- Màu đặt trong script (tô lúc chạy) ----------

    private static void ThemeShopTabs(ShopUI shop)
    {
        var so = new SerializedObject(shop);
        so.FindProperty("tabActiveColor").colorValue = Sun;
        so.FindProperty("tabActiveTextColor").colorValue = Ink;
        so.FindProperty("tabInactiveColor").colorValue = White;
        so.FindProperty("tabInactiveTextColor").colorValue = InkSoft;
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    private static void ThemePlayerRow(PlayerRowUI row)
    {
        var so = new SerializedObject(row);
        // Hàng người chơi là thẻ vàng (LobbyScene): dùng màu đọc được trên nền vàng.
        so.FindProperty("ownerColor").colorValue = RowAccent;  // tên chủ phòng
        so.FindProperty("normalColor").colorValue = Ink;
        so.FindProperty("readyColor").colorValue = RowAccent;
        so.FindProperty("notReadyColor").colorValue = SunInk;
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    // ---------- Tiện ích ----------

    // Giữ alpha cũ (vd. ảnh nửa trong suốt), chỉ đổi RGB.
    private static void Set(Graphic graphic, Color color)
    {
        graphic.color = new Color(color.r, color.g, color.b, graphic.color.a);
        EditorUtility.SetDirty(graphic);
    }

    // Đặt cả alpha theo bảng màu.
    private static void SetKeepNothing(Graphic graphic, Color color)
    {
        graphic.color = color;
        EditorUtility.SetDirty(graphic);
    }

    private static Color Hex(string hex)
    {
        ColorUtility.TryParseHtmlString("#" + hex, out Color c);
        return c;
    }
}
