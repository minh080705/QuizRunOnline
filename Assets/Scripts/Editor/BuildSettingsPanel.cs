using TMPro;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Công cụ dùng một lần: dựng nút "Cài đặt" và bảng Cài đặt (SettingsPanelUI) vào MenuScene đang mở.
/// Menu: Tools > QuizRun > Build Settings Panel. Có Undo (Ctrl+Z). Dựng xong, lưu scene rồi có thể xóa file này.
/// Nút Cài đặt nhân bản từ ShopButton (giữ nguyên kiểu nút) và chèn trước QuitButton.
/// Bảng đã dựng từ trước (chưa có mục Đồ họa): Tools > QuizRun > Add Graphics Row To Settings Panel để chèn thêm;
/// đã có mục Đồ họa thì lệnh này chỉ dựng lại nhãn nấc theo số mức hiện tại.
/// </summary>
public static class BuildSettingsPanel
{
    private static readonly Color CardColor = new Color(0.12f, 0.14f, 0.22f, 0.97f);
    private static readonly Color TrackColor = new Color(1f, 1f, 1f, 0.18f);
    private static readonly Color FillColor = new Color(1f, 0.78f, 0.2f, 1f);
    private static readonly Color MutedText = new Color(1f, 1f, 1f, 0.6f);

    [MenuItem("Tools/QuizRun/Build Settings Panel")]
    private static void Build()
    {
        MenuUI menu = Object.FindObjectOfType<MenuUI>(true);
        GameObject shopButton = GameObject.Find("ShopButton");
        GameObject quitButton = GameObject.Find("QuitButton");
        if (menu == null || shopButton == null || quitButton == null)
        {
            EditorUtility.DisplayDialog("Build Settings Panel", "Hãy mở MenuScene (cần có MenuUI, ShopButton và QuitButton).", "OK");
            return;
        }
        if (Object.FindObjectOfType<SettingsPanelUI>(true) != null)
        {
            EditorUtility.DisplayDialog("Build Settings Panel", "Scene đã có SettingsPanelUI, không dựng lại.", "OK");
            return;
        }

        Undo.SetCurrentGroupName("Build Settings Panel");
        int undoGroup = Undo.GetCurrentGroup();

        TMP_FontAsset font = shopButton.GetComponentInChildren<TMP_Text>(true)?.font;
        Canvas canvas = shopButton.GetComponentInParent<Canvas>().rootCanvas;

        // ---------- Nút Cài đặt ----------
        Button openButton = CloneButton(shopButton, quitButton.transform.parent, "SettingsButton", "⚙ Cài đặt", "CÀI ĐẶT");
        openButton.transform.SetSiblingIndex(quitButton.transform.GetSiblingIndex());

        // Năm nút trong cùng khung: giảm khoảng cách để mỗi nút không bị thấp quá.
        VerticalLayoutGroup buttonsLayout = quitButton.transform.parent.GetComponent<VerticalLayoutGroup>();
        if (buttonsLayout != null)
        {
            Undo.RecordObject(buttonsLayout, "Build Settings Panel");
            buttonsLayout.spacing = Mathf.Min(buttonsLayout.spacing, 60f);
        }

        // ---------- Nền tối phủ cả màn hình (bấm vào thì đóng) ----------
        GameObject panel = NewUI("SettingsPanel", canvas.transform);
        Stretch(panel);
        Image dim = panel.AddComponent<Image>();
        dim.color = new Color(0f, 0f, 0f, 0.65f);
        Button dimButton = panel.AddComponent<Button>();
        dimButton.transition = Selectable.Transition.None;

        // ---------- Thẻ ở giữa ----------
        GameObject card = NewUI("Card", panel.transform);
        RectTransform cardRect = card.GetComponent<RectTransform>();
        cardRect.sizeDelta = new Vector2(940f, 1240f + GraphicsBlockHeight);
        Image cardImage = card.AddComponent<Image>();
        cardImage.sprite = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UISprite.psd");
        cardImage.type = Image.Type.Sliced;
        cardImage.pixelsPerUnitMultiplier = 0.25f; // bo góc to hơn
        cardImage.color = CardColor;
        // Thẻ chặn tia bấm để bấm vào thẻ không đóng bảng (nền tối mới đóng).

        VerticalLayoutGroup cardLayout = card.AddComponent<VerticalLayoutGroup>();
        cardLayout.padding = new RectOffset(70, 70, 60, 60);
        cardLayout.spacing = 24f;
        cardLayout.childAlignment = TextAnchor.UpperCenter;
        cardLayout.childControlWidth = true;
        cardLayout.childControlHeight = true;
        cardLayout.childForceExpandWidth = true;
        cardLayout.childForceExpandHeight = false;

        TMP_Text title = NewText("Title", card.transform, font, "CÀI ĐẶT", 72f, TextAlignmentOptions.Center);
        title.fontStyle = FontStyles.Bold;
        Fixed(title.gameObject, 110f);
        Spacer(card.transform, 20f);

        TMP_Text sfxValue = Header(card.transform, font, "\U0001F50A Âm thanh", "100%");
        Slider sfxSlider = NewSlider("SfxSlider", card.transform);
        Spacer(card.transform, 30f);

        TMP_Text musicValue = Header(card.transform, font, "\U0001F3B5 Nhạc nền", "50%");
        Slider musicSlider = NewSlider("MusicSlider", card.transform);
        Spacer(card.transform, 30f);

        TMP_Text fpsValue = Header(card.transform, font, "\U0001F3AE Khung hình", "60 FPS");
        Slider fpsSlider = NewSlider("FpsSlider", card.transform);
        Ticks(card.transform, font, "FpsTicks", System.Array.ConvertAll(FrameRateSettings.Options, o => o.ToString()));
        AddGraphicsBlock(card.transform, font, out Slider graphicsSlider, out TMP_Text graphicsValue);

        // Đẩy nút Đóng xuống đáy thẻ.
        GameObject flex = NewUI("Flex", card.transform);
        flex.AddComponent<LayoutElement>().flexibleHeight = 1f;

        Button closeButton = CloneButton(shopButton, card.transform, "CloseButton", "Đóng", "ĐÓNG");
        Fixed(closeButton.gameObject, 150f);

        // ---------- Gắn script ----------
        SettingsPanelUI ui = Undo.AddComponent<SettingsPanelUI>(menu.gameObject);
        var so = new SerializedObject(ui);
        so.FindProperty("panel").objectReferenceValue = panel;
        so.FindProperty("openButton").objectReferenceValue = openButton;
        SerializedProperty closes = so.FindProperty("closeButtons");
        closes.arraySize = 2;
        closes.GetArrayElementAtIndex(0).objectReferenceValue = closeButton;
        closes.GetArrayElementAtIndex(1).objectReferenceValue = dimButton;
        so.FindProperty("sfxSlider").objectReferenceValue = sfxSlider;
        so.FindProperty("sfxValueText").objectReferenceValue = sfxValue;
        so.FindProperty("musicSlider").objectReferenceValue = musicSlider;
        so.FindProperty("musicValueText").objectReferenceValue = musicValue;
        so.FindProperty("fpsSlider").objectReferenceValue = fpsSlider;
        so.FindProperty("fpsValueText").objectReferenceValue = fpsValue;
        so.FindProperty("graphicsSlider").objectReferenceValue = graphicsSlider;
        so.FindProperty("graphicsValueText").objectReferenceValue = graphicsValue;
        so.ApplyModifiedProperties();

        panel.SetActive(false); // ẩn sẵn trong scene, SettingsPanelUI cũng tự ẩn lúc chạy
        Undo.RegisterCreatedObjectUndo(panel, "Build Settings Panel");
        Undo.CollapseUndoOperations(undoGroup);

        EditorSceneManager.MarkSceneDirty(menu.gameObject.scene);
        Selection.activeGameObject = panel;
        Debug.Log("[BuildSettingsPanel] Đã dựng nút và bảng Cài đặt. Nhớ lưu scene (Ctrl+S).");
    }

    // Khoảng trống + dòng tiêu đề + thanh trượt + nhãn nấc, cộng khoảng cách của layout.
    private const float GraphicsBlockHeight = 30f + 70f + 80f + 50f + 4 * 24f;

    // Mục "Đồ họa": thanh trượt theo nấc (GraphicsQualitySettings.Labels), đặt ngay dưới mục FPS.
    private static void AddGraphicsBlock(Transform card, TMP_FontAsset font, out Slider slider, out TMP_Text value)
    {
        Spacer(card, 30f);
        value = Header(card, font, "🖼 Đồ họa", "Trung bình");
        slider = NewSlider("GraphicsSlider", card);
        Ticks(card, font, "GraphicsTicks", GraphicsQualitySettings.Labels);
    }

    [MenuItem("Tools/QuizRun/Add Graphics Row To Settings Panel")]
    private static void AddGraphicsRow()
    {
        SettingsPanelUI ui = Object.FindObjectOfType<SettingsPanelUI>(true);
        var so = ui != null ? new SerializedObject(ui) : null;
        Slider fps = so != null ? so.FindProperty("fpsSlider").objectReferenceValue as Slider : null;
        if (fps == null)
        {
            EditorUtility.DisplayDialog("Add Graphics Row", "Hãy mở MenuScene đã có bảng Cài đặt (SettingsPanelUI có thanh FPS).", "OK");
            return;
        }
        if (so.FindProperty("graphicsSlider").objectReferenceValue is Slider existing)
        {
            RebuildGraphicsTicks(existing);
            return;
        }

        Transform card = fps.transform.parent;
        TMP_Text anyText = card.GetComponentInChildren<TMP_Text>(true);
        TMP_FontAsset font = anyText != null ? anyText.font : null;

        // Chèn ngay sau nhãn nấc FPS (hoặc sau thanh FPS nếu không có nhãn).
        Transform fpsTicks = card.Find("FpsTicks");
        int insertAt = (fpsTicks != null ? fpsTicks : fps.transform).GetSiblingIndex() + 1;
        int before = card.childCount;

        AddGraphicsBlock(card, font, out Slider graphicsSlider, out TMP_Text graphicsValue);
        for (int i = before; i < card.childCount; i++)
        {
            Transform child = card.GetChild(i);
            Undo.RegisterCreatedObjectUndo(child.gameObject, "Add Graphics Row");
        }
        // Các object vừa tạo nằm cuối: dời lên đúng chỗ theo thứ tự.
        int added = card.childCount - before;
        for (int i = 0; i < added; i++)
            card.GetChild(before + i).SetSiblingIndex(insertAt + i);

        RectTransform cardRect = (RectTransform)card;
        Undo.RecordObject(cardRect, "Add Graphics Row");
        cardRect.sizeDelta += new Vector2(0f, GraphicsBlockHeight);

        so.FindProperty("graphicsSlider").objectReferenceValue = graphicsSlider;
        so.FindProperty("graphicsValueText").objectReferenceValue = graphicsValue;
        so.ApplyModifiedProperties();

        EditorSceneManager.MarkSceneDirty(ui.gameObject.scene);
        Debug.Log("[BuildSettingsPanel] Đã thêm mục Đồ họa vào bảng Cài đặt. Nhớ lưu scene (Ctrl+S).");
    }

    // Mục Đồ họa đã có: chỉ dựng lại nhãn nấc theo GraphicsQualitySettings.Labels (vd. sau khi thêm mức Siêu cao).
    private static void RebuildGraphicsTicks(Slider slider)
    {
        Transform card = slider.transform.parent;
        Transform old = card.Find("GraphicsTicks");
        int index = old != null ? old.GetSiblingIndex() : slider.transform.GetSiblingIndex() + 1;
        TMP_Text anyText = card.GetComponentInChildren<TMP_Text>(true);
        TMP_FontAsset font = anyText != null ? anyText.font : null;

        if (old != null) Undo.DestroyObjectImmediate(old.gameObject);
        Ticks(card, font, "GraphicsTicks", GraphicsQualitySettings.Labels);
        Transform ticks = card.GetChild(card.childCount - 1);
        Undo.RegisterCreatedObjectUndo(ticks.gameObject, "Rebuild Graphics Ticks");
        ticks.SetSiblingIndex(index);

        EditorSceneManager.MarkSceneDirty(card.gameObject.scene);
        Debug.Log($"[BuildSettingsPanel] Đã cập nhật nhãn mục Đồ họa ({GraphicsQualitySettings.Labels.Length} mức). Nhớ lưu scene (Ctrl+S).");
    }

    // Nhân bản một nút có sẵn để giữ kiểu dáng; chữ viết hoa hết thì dùng upper, còn lại dùng normal.
    private static Button CloneButton(GameObject source, Transform parent, string name, string normal, string upper)
    {
        GameObject go = Object.Instantiate(source, parent);
        go.name = name;
        Undo.RegisterCreatedObjectUndo(go, "Build Settings Panel");

        foreach (TMP_Text text in go.GetComponentsInChildren<TMP_Text>(true))
        {
            if (string.IsNullOrWhiteSpace(text.text)) continue;
            text.text = text.text == text.text.ToUpperInvariant() ? upper : normal;
        }

        Button button = go.GetComponent<Button>();
        for (int i = button.onClick.GetPersistentEventCount() - 1; i >= 0; i--)
            UnityEventTools.RemovePersistentListener(button.onClick, i);
        return button;
    }

    private static GameObject NewUI(string name, Transform parent)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.layer = 5; // UI
        go.transform.SetParent(parent, false);
        return go;
    }

    private static void Stretch(GameObject go)
    {
        RectTransform rt = go.GetComponent<RectTransform>();
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
    }

    private static void Fixed(GameObject go, float height)
    {
        // Không dùng ??: trong Editor GetComponent trả về "fake null" của Unity, không phải null thật.
        if (!go.TryGetComponent(out LayoutElement le)) le = go.AddComponent<LayoutElement>();
        le.minHeight = height;
        le.preferredHeight = height;
    }

    private static void Spacer(Transform parent, float height) => Fixed(NewUI("Space", parent), height);

    private static TMP_Text NewText(string name, Transform parent, TMP_FontAsset font, string value, float size, TextAlignmentOptions align)
    {
        GameObject go = NewUI(name, parent);
        var text = go.AddComponent<TextMeshProUGUI>();
        if (font != null) text.font = font;
        text.text = value;
        text.fontSize = size;
        text.alignment = align;
        text.color = Color.white;
        text.raycastTarget = false;
        text.enableWordWrapping = false;
        return text;
    }

    // Một dòng: tên bên trái, giá trị bên phải. Trả về chữ giá trị.
    private static TMP_Text Header(Transform parent, TMP_FontAsset font, string label, string value)
    {
        GameObject row = NewUI("Header " + label, parent);
        Fixed(row, 70f);
        TMP_Text left = NewText("Label", row.transform, font, label, 46f, TextAlignmentOptions.MidlineLeft);
        Stretch(left.gameObject);
        TMP_Text right = NewText("Value", row.transform, font, value, 46f, TextAlignmentOptions.MidlineRight);
        right.color = FillColor;
        right.fontStyle = FontStyles.Bold;
        Stretch(right.gameObject);
        return right;
    }

    private const float HandleSize = 72f;

    private static Slider NewSlider(string name, Transform parent)
    {
        var res = new DefaultControls.Resources
        {
            standard = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UISprite.psd"),
            background = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/Background.psd"),
            knob = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/Knob.psd"),
        };
        GameObject go = DefaultControls.CreateSlider(res);
        go.name = name;
        go.layer = 5;
        foreach (Transform t in go.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = 5;
        go.transform.SetParent(parent, false);
        Fixed(go, 80f);

        Slider slider = go.GetComponent<Slider>();

        // Thanh nền và phần đã kéo: dày hơn mặc định, chừa hai đầu bằng nửa núm.
        RectTransform background = go.transform.Find("Background").GetComponent<RectTransform>();
        background.anchorMin = new Vector2(0f, 0.35f);
        background.anchorMax = new Vector2(1f, 0.65f);
        background.GetComponent<Image>().color = TrackColor;

        RectTransform fillArea = go.transform.Find("Fill Area").GetComponent<RectTransform>();
        fillArea.anchorMin = new Vector2(0f, 0.35f);
        fillArea.anchorMax = new Vector2(1f, 0.65f);
        fillArea.offsetMin = new Vector2(HandleSize * 0.5f, 0f);
        fillArea.offsetMax = new Vector2(-HandleSize * 0.5f, 0f);
        RectTransform fill = slider.fillRect;
        fill.offsetMin = new Vector2(-HandleSize * 0.5f, 0f);
        fill.offsetMax = new Vector2(HandleSize * 0.5f, 0f);
        fill.GetComponent<Image>().color = FillColor;

        RectTransform slideArea = go.transform.Find("Handle Slide Area").GetComponent<RectTransform>();
        slideArea.offsetMin = new Vector2(HandleSize * 0.5f, 0f);
        slideArea.offsetMax = new Vector2(-HandleSize * 0.5f, 0f);
        slider.handleRect.sizeDelta = new Vector2(HandleSize, HandleSize - 80f); // núm tròn 72x72 trong thanh cao 80

        return slider;
    }

    // Nhãn dưới thanh trượt theo nấc (vd. 30/45/60/90/120), mỗi nhãn đặt đúng vị trí nấc của núm.
    private static void Ticks(Transform parent, TMP_FontAsset font, string name, string[] labels)
    {
        GameObject row = NewUI(name, parent);
        Fixed(row, 50f);

        GameObject inner = NewUI("Inner", row.transform);
        RectTransform innerRect = inner.GetComponent<RectTransform>();
        innerRect.anchorMin = Vector2.zero;
        innerRect.anchorMax = Vector2.one;
        innerRect.offsetMin = new Vector2(HandleSize * 0.5f, 0f);
        innerRect.offsetMax = new Vector2(-HandleSize * 0.5f, 0f);

        for (int i = 0; i < labels.Length; i++)
        {
            float x = labels.Length > 1 ? (float)i / (labels.Length - 1) : 0.5f;
            TMP_Text tick = NewText("Tick " + labels[i], inner.transform, font, labels[i], 34f, TextAlignmentOptions.Center);
            tick.color = MutedText;
            RectTransform rt = tick.rectTransform;
            rt.anchorMin = new Vector2(x, 0f);
            rt.anchorMax = new Vector2(x, 1f);
            rt.sizeDelta = new Vector2(240f, 0f);
        }
    }
}
