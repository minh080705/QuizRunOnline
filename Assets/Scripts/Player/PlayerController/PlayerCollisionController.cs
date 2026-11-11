using UnityEngine;

/// <summary>
/// Hitbox (CapsuleCollider) của player theo trạng thái chạy / nhảy / trượt.
///
/// CapsuleCollider chỉ nằm dọc theo trục X, Y hoặc Z nên không nghiêng chéo được. Vì vậy lúc chạy game, collider được
/// chuyển sang object con "Hitbox" (cùng tag, layer) rồi xoay object con đó; collider gốc trên prefab bị tắt.
/// Rigidbody nằm ở object gốc nên OnTriggerEnter của các script trên object gốc (PlayerCollisionHandler) vẫn chạy.
/// Script phía vật cản/item nhận Collider của Hitbox: tìm component của player bằng GetComponentInParent.
///
/// - Nhảy: dáng người vẫn thẳng. PlayerJump nâng cả nhân vật theo jumpCurve (hitbox lên theo vì là object con), còn
///   animation nhảy tự nâng cả con mèo (đầu và chân) thêm một đoạn: cả hitbox dịch lên jumpLift cho khớp.
/// - Trượt: trong slideTransitionTime giây, hitbox nghiêng dần từ dọc sang ngang quanh tâm của nó
///   (chân chúi về trước, đầu ngả về sau), đồng thời hạ thấp và đổi kích thước. Đứng dậy thì làm ngược lại.
///
/// Chọn nhân vật trong Scene view để xem trước: xanh lá = chạy, vàng = nhảy, xanh dương = nằm trượt, trắng = đang dùng.
/// </summary>
public class PlayerCollisionController : MonoBehaviour
{
    [Tooltip("CapsuleCollider gốc trên prefab: lấy cài đặt (trigger, material) để tạo Hitbox rồi tắt đi.")]
    [SerializeField] private CapsuleCollider col;

    [Header("Đứng / chạy (dọc theo trục Y)")]
    [SerializeField] private Vector3 normalCenter = new Vector3(0f, 0.5f, 0f);
    [SerializeField] private float normalHeight = 1.15f;
    [SerializeField] private float normalRadius = 0.24f;

    [Header("Nhảy")]
    [Tooltip("Trong lúc nhảy, cả hitbox (đáy lẫn đỉnh) dịch lên chừng này theo hệ trục nhân vật, vì animation nhảy " +
             "tự nâng cả con mèo (đầu và chân) lên thêm so với độ cao PlayerJump đặt.")]
    [SerializeField] private float jumpLift = 0.43f;

    [Header("Nằm trượt")]
    [Tooltip("Tâm hitbox khi đã nằm hẳn.")]
    [SerializeField] private Vector3 slideCenter = new Vector3(0f, 0.2f, 0f);
    [Tooltip("Chiều dài hitbox khi nằm (theo hướng chạy).")]
    [SerializeField] private float slideHeight = 0.8f;
    [Tooltip("Bán kính khi nằm: đỉnh hitbox cao slideCenter.y + slideRadius, phải thấp hơn đáy vật cản trên cao.")]
    [SerializeField] private float slideRadius = 0.2f;
    [Tooltip("Góc nghiêng khi nằm hẳn (độ). 90 = nằm ngang. Đầu ngả về sau, chân chúi về trước.")]
    [SerializeField] private float slideTiltAngle = 90f;
    [Tooltip("Thời gian từ đứng thẳng tới nằm hẳn (và ngược lại khi đứng dậy), giây.")]
    [SerializeField] private float slideTransitionTime = 0.15f;

    private CapsuleCollider hitbox;
    private Transform hitboxTransform;
    private float slideBlend;       // 0 = đứng, 1 = nằm hẳn
    private float slideBlendTarget;
    private bool jumping;

    private void Awake()
    {
        CreateHitbox();
        slideBlend = slideBlendTarget = 0f;
        ApplyBlend();
    }

    private void CreateHitbox()
    {
        if (col == null) return;

        var go = new GameObject("Hitbox");
        go.tag = gameObject.tag;     // vật cản/item lọc bằng CompareTag("Player")
        go.layer = col.gameObject.layer;
        hitboxTransform = go.transform;
        hitboxTransform.SetParent(col.transform, false);

        hitbox = go.AddComponent<CapsuleCollider>();
        hitbox.isTrigger = col.isTrigger;
        hitbox.sharedMaterial = col.sharedMaterial;
        hitbox.direction = 1; // trục Y của Hitbox; nghiêng bằng cách xoay object
        hitbox.center = Vector3.zero;

        col.enabled = false;
    }

    public void SetNormal()
    {
        slideBlendTarget = 0f;
        SetJumping(false);
    }

    public void SetSlide()
    {
        slideBlendTarget = 1f;
        SetJumping(false);
    }

    /// <summary>Nhảy: giữ dáng đứng, dịch lên jumpLift (PlayerJump tự nâng cả nhân vật nên hitbox lên theo).</summary>
    public void SetJump()
    {
        slideBlendTarget = 0f;
        SetJumping(true);
    }

    private void SetJumping(bool value)
    {
        if (jumping == value) return;
        jumping = value;
        ApplyBlend();
    }

    private void Update()
    {
        if (hitbox == null || Mathf.Approximately(slideBlend, slideBlendTarget)) return;

        float step = slideTransitionTime > 0f ? Time.deltaTime / slideTransitionTime : 1f;
        slideBlend = Mathf.MoveTowards(slideBlend, slideBlendTarget, step);
        ApplyBlend();
    }

    private void ApplyBlend()
    {
        if (hitbox == null) return;

        float t = slideBlend;
        float lift = jumping ? jumpLift : 0f;

        hitboxTransform.localPosition = Vector3.Lerp(normalCenter, slideCenter, t) + Vector3.up * lift;
        // Xoay quanh trục X âm: đỉnh (đầu) ngả về -Z, đáy (chân) chúi về +Z (hướng chạy).
        hitboxTransform.localRotation = Quaternion.Euler(-slideTiltAngle * t, 0f, 0f);
        hitbox.radius = Mathf.Lerp(normalRadius, slideRadius, t);
        hitbox.height = Mathf.Lerp(normalHeight, slideHeight, t);
    }

    private void OnValidate()
    {
        // Capsule có chiều cao nhỏ hơn đường kính thì Unity coi như hình cầu: giữ số trong Inspector khớp hình thật.
        normalRadius = Mathf.Max(0.01f, normalRadius);
        slideRadius = Mathf.Max(0.01f, slideRadius);
        normalHeight = Mathf.Max(normalHeight, normalRadius * 2f);
        slideHeight = Mathf.Max(slideHeight, slideRadius * 2f);
        jumpLift = Mathf.Max(0f, jumpLift);
        slideTransitionTime = Mathf.Max(0f, slideTransitionTime);
    }

    private void OnDrawGizmosSelected()
    {
        Transform root = col != null ? col.transform : transform;

        Gizmos.matrix = root.localToWorldMatrix * Matrix4x4.TRS(normalCenter, Quaternion.identity, Vector3.one);
        Gizmos.color = Color.green;
        DrawWireCapsule(normalHeight, normalRadius);

        Gizmos.matrix = root.localToWorldMatrix *
                        Matrix4x4.TRS(normalCenter + Vector3.up * jumpLift, Quaternion.identity, Vector3.one);
        Gizmos.color = Color.yellow;
        DrawWireCapsule(normalHeight, normalRadius);

        Gizmos.matrix = root.localToWorldMatrix * Matrix4x4.TRS(slideCenter, Quaternion.Euler(-slideTiltAngle, 0f, 0f), Vector3.one);
        Gizmos.color = Color.cyan;
        DrawWireCapsule(slideHeight, slideRadius);

        if (hitbox != null)
        {
            Gizmos.matrix = hitboxTransform.localToWorldMatrix;
            Gizmos.color = Color.white;
            DrawWireCapsule(hitbox.height, hitbox.radius);
        }

        Gizmos.matrix = Matrix4x4.identity;
    }

    // Capsule dọc trục Y quanh gốc tọa độ (Gizmos không có hình capsule: hai hình cầu khung nối bằng 4 đường).
    private static void DrawWireCapsule(float height, float radius)
    {
        float half = Mathf.Max(0f, height * 0.5f - radius);
        Vector3 top = Vector3.up * half;
        Vector3 bottom = -top;

        Gizmos.DrawWireSphere(top, radius);
        Gizmos.DrawWireSphere(bottom, radius);
        Gizmos.DrawLine(top + Vector3.right * radius, bottom + Vector3.right * radius);
        Gizmos.DrawLine(top - Vector3.right * radius, bottom - Vector3.right * radius);
        Gizmos.DrawLine(top + Vector3.forward * radius, bottom + Vector3.forward * radius);
        Gizmos.DrawLine(top - Vector3.forward * radius, bottom - Vector3.forward * radius);
    }
}
