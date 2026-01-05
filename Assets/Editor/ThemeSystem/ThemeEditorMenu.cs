#if UNITY_EDITOR
using UnityEngine;
using UnityEditor;
using UnityEngine.UI;
using TMPro;

public class ThemeEditorMenu
{
	// Priority 10-15: UI Elements

	[MenuItem("GameObject/UI/Theme/Panel", false, 10)]
	public static void CreateThemeWindow(MenuCommand menuCommand)
	{
		GameObject go = CreateUIElement("Theme_Panel", menuCommand);
		Image img = go.AddComponent<Image>();
		img.type = Image.Type.Sliced;

		RectTransform rect = go.GetComponent<RectTransform>();
		rect.sizeDelta = new Vector2(300, 300);

		UIThemeBinder binder = go.AddComponent<UIThemeBinder>();
		binder.colorKey = "Default_Basic";
		binder.spriteKey = "Default_Frame";

		binder.ApplyTheme();
	}

	[MenuItem("GameObject/UI/Theme/Button", false, 11)]
	public static void CreateThemeButton(MenuCommand menuCommand)
	{
		GameObject go = CreateUIElement("Theme_Button", menuCommand);
		Image img = go.AddComponent<Image>();
		img.type = Image.Type.Sliced;

		RectTransform rect = go.GetComponent<RectTransform>();
		rect.sizeDelta = new Vector2(200, 60);

		// [Fix] Use ThemeButtonAnimation directly instead of Button
		ThemeButtonAnimation btn = go.AddComponent<ThemeButtonAnimation>();
		btn.transition = Selectable.Transition.None; // Disable default transition

		UIThemeBinder binder = go.AddComponent<UIThemeBinder>();
		binder.colorKey = "Default_Basic";
		binder.spriteKey = "Default_Frame";
		binder.useHoverEffect = false; // Disable binder's simple hover

		// ThemeButtonAnimation is already added above

		// Add Text Child
		GameObject textGO = new GameObject("Text (TMP)");
		textGO.transform.SetParent(go.transform, false);
		TextMeshProUGUI tmp = textGO.AddComponent<TextMeshProUGUI>();
		tmp.text = "Button";
		tmp.alignment = TextAlignmentOptions.Center;

		// Stretch Full with Padding
		RectTransform textRect = textGO.GetComponent<RectTransform>();
		textRect.anchorMin = Vector2.zero;
		textRect.anchorMax = Vector2.one;
		textRect.offsetMin = new Vector2(10, 0);
		textRect.offsetMax = new Vector2(-10, 0);

		UIThemeBinder textBinder = textGO.AddComponent<UIThemeBinder>();
		textBinder.colorKey = "Default_Light";
		textBinder.fontKey = "Default_Font";
		textBinder.fontSizeKey = "Default_Size";

		binder.ApplyTheme();
		textBinder.ApplyTheme();
	}



	[MenuItem("GameObject/UI/Theme/Toggle", false, 13)]
	public static void CreateThemeToggle(MenuCommand menuCommand)
	{
		GameObject go = CreateUIElement("Theme_Toggle", menuCommand);
		Image img = go.AddComponent<Image>();
		img.type = Image.Type.Sliced;

		RectTransform rect = go.GetComponent<RectTransform>();
		rect.sizeDelta = new Vector2(200, 60);

		ThemeToggleAnimation toggle = go.AddComponent<ThemeToggleAnimation>();
		toggle.transition = Selectable.Transition.None; // Disable default transition

		UIThemeBinder binder = go.AddComponent<UIThemeBinder>();
		binder.colorKey = "Default_Basic";
		binder.spriteKey = "Default_Frame";
		binder.useHoverEffect = false;

		// Add Text Child
		GameObject textGO = new GameObject("Text (TMP)");
		textGO.transform.SetParent(go.transform, false);
		TextMeshProUGUI tmp = textGO.AddComponent<TextMeshProUGUI>();
		tmp.text = "Toggle";
		tmp.alignment = TextAlignmentOptions.Center;

		// Stretch Full with Padding
		RectTransform textRect = textGO.GetComponent<RectTransform>();
		textRect.anchorMin = Vector2.zero;
		textRect.anchorMax = Vector2.one;
		textRect.offsetMin = new Vector2(10, 0);
		textRect.offsetMax = new Vector2(-10, 0);

		UIThemeBinder textBinder = textGO.AddComponent<UIThemeBinder>();
		textBinder.colorKey = "Default_Light";
		textBinder.fontKey = "Default_Font";
		textBinder.fontSizeKey = "Default_Size";

		// Setup Toggle Component
		toggle.targetGraphic = img;
		toggle.graphic = null; // No checkmark graphic
		toggle.isOn = false;

		// Apply Themes
		binder.ApplyTheme();
		textBinder.ApplyTheme();
	}

	[MenuItem("GameObject/UI/Theme/Slider", false, 13)]
	public static void CreateThemeSlider(MenuCommand menuCommand)
	{
		GameObject go = CreateUIElement("Theme_Slider", menuCommand);

		RectTransform rect = go.GetComponent<RectTransform>();
		rect.sizeDelta = new Vector2(300, 40);

		// Root Slider Component
		Slider slider = go.AddComponent<Slider>();
		slider.transition = Selectable.Transition.None;

		// 1. Background
		GameObject bg = new GameObject("Background");
		bg.transform.SetParent(go.transform, false);
		Image bgImg = bg.AddComponent<Image>();
		bgImg.type = Image.Type.Sliced;

		RectTransform bgRect = bg.GetComponent<RectTransform>();
		bgRect.anchorMin = Vector2.zero;
		bgRect.anchorMax = Vector2.one;
		bgRect.offsetMin = Vector2.zero;
		bgRect.offsetMax = Vector2.zero;

		UIThemeBinder bgBinder = bg.AddComponent<UIThemeBinder>();
		bgBinder.colorKey = "Default_Basic";
		bgBinder.spriteKey = "Default_Frame";

		// 2. Fill (Direct Child, no Fill Area)
		GameObject fill = new GameObject("Fill");
		fill.transform.SetParent(go.transform, false);
		Image fillImg = fill.AddComponent<Image>();
		fillImg.type = Image.Type.Sliced;

		RectTransform fillRect = fill.GetComponent<RectTransform>();
		fillRect.anchorMin = Vector2.zero;
		fillRect.anchorMax = Vector2.one;
		fillRect.offsetMin = Vector2.zero; // Will be driven by Slider
		fillRect.offsetMax = Vector2.zero;

		UIThemeBinder fillBinder = fill.AddComponent<UIThemeBinder>();
		fillBinder.colorKey = "Default_Light";
		fillBinder.spriteKey = "Default_Frame";

		// 3. Handle (Direct Child, no Handle Slide Area)
		GameObject handle = new GameObject("Handle");
		handle.transform.SetParent(go.transform, false);
		Image handleImg = handle.AddComponent<Image>();
		handleImg.type = Image.Type.Sliced;

		RectTransform handleRect = handle.GetComponent<RectTransform>();
		handleRect.anchorMin = new Vector2(0, 0);
		handleRect.anchorMax = new Vector2(0, 0);
		handleRect.sizeDelta = new Vector2(40, 40);

		UIThemeBinder handleBinder = handle.AddComponent<UIThemeBinder>();
		handleBinder.colorKey = "Default_Frame";
		handleBinder.spriteKey = "Default_Frame";

		// Setup Slider Component
		slider.fillRect = fillRect;
		slider.handleRect = handleRect;
		slider.targetGraphic = handleImg;
		slider.direction = Slider.Direction.LeftToRight;

		// Apply Themes
		bgBinder.ApplyTheme();
		fillBinder.ApplyTheme();
		handleBinder.ApplyTheme();
	}

	[MenuItem("GameObject/UI/Theme/Text", false, 14)]
	public static void CreateThemeText(MenuCommand menuCommand)
	{
		GameObject go = CreateUIElement("Theme_Text", menuCommand);
		RectTransform rect = go.GetComponent<RectTransform>();
		rect.sizeDelta = new Vector2(200, 50);

		TextMeshProUGUI tmp = go.AddComponent<TextMeshProUGUI>();
		tmp.text = "New Text";
		tmp.alignment = TextAlignmentOptions.Left;
		tmp.color = Color.white;

		UIThemeBinder binder = go.AddComponent<UIThemeBinder>();
		binder.colorKey = "Default_Light";
		binder.fontKey = "Default_Font";
		binder.fontSizeKey = "Default_Size";

		binder.ApplyTheme();
	}

	[MenuItem("GameObject/UI/Theme/Scrollbar", false, 15)]
	public static void CreateThemeScrollbar(MenuCommand menuCommand)
	{
		GameObject go = CreateUIElement("Theme_Scrollbar", menuCommand);

		RectTransform rect = go.GetComponent<RectTransform>();
		rect.sizeDelta = new Vector2(20, 300);

		Scrollbar scrollbar = go.AddComponent<Scrollbar>();
		scrollbar.transition = Selectable.Transition.None;

		// Background
		Image bgImg = go.AddComponent<Image>();
		bgImg.type = Image.Type.Sliced;
		UIThemeBinder bgBinder = go.AddComponent<UIThemeBinder>();
		bgBinder.colorKey = "Default_Basic";
		bgBinder.spriteKey = "Default_Frame";

		// Handle (Direct Child, no Sliding Area)
		GameObject handle = new GameObject("Handle");
		handle.transform.SetParent(go.transform, false);
		Image handleImg = handle.AddComponent<Image>();
		handleImg.type = Image.Type.Sliced;

		RectTransform handleRect = handle.GetComponent<RectTransform>();
		handleRect.offsetMin = new Vector2(0, 0);
		handleRect.offsetMax = new Vector2(0, 0);

		UIThemeBinder handleBinder = handle.AddComponent<UIThemeBinder>();
		handleBinder.colorKey = "Default_Light";
		handleBinder.spriteKey = "Default_Frame";

		scrollbar.handleRect = handleRect;
		scrollbar.targetGraphic = handleImg;
		scrollbar.direction = Scrollbar.Direction.BottomToTop;

		bgBinder.ApplyTheme();
		handleBinder.ApplyTheme();
	}

	[MenuItem("GameObject/UI/Theme/InputField", false, 16)]
	public static void CreateThemeInputField(MenuCommand menuCommand)
	{
		GameObject go = CreateUIElement("Theme_InputField", menuCommand);

		RectTransform rect = go.GetComponent<RectTransform>();
		rect.sizeDelta = new Vector2(200, 60);

		Image bgImg = go.AddComponent<Image>();
		bgImg.type = Image.Type.Sliced;

		TMP_InputField input = go.AddComponent<TMP_InputField>();
		input.transition = Selectable.Transition.None;

		UIThemeBinder bgBinder = go.AddComponent<UIThemeBinder>();
		bgBinder.colorKey = "Default_Dark";
		bgBinder.spriteKey = "Default_Frame";

		// Text Area (Kept for masking)
		GameObject textArea = new GameObject("Text Area");
		textArea.transform.SetParent(go.transform, false);
		RectTransform textAreaRect = textArea.AddComponent<RectTransform>();
		textAreaRect.anchorMin = Vector2.zero;
		textAreaRect.anchorMax = Vector2.one;
		textAreaRect.offsetMin = new Vector2(10, 10);
		textAreaRect.offsetMax = new Vector2(-10, -10);
		textArea.AddComponent<RectMask2D>();

		// Placeholder
		GameObject placeholder = new GameObject("Placeholder");
		placeholder.transform.SetParent(textArea.transform, false);
		TextMeshProUGUI placeholderText = placeholder.AddComponent<TextMeshProUGUI>();
		placeholderText.text = "Enter text...";
		placeholderText.fontStyle = FontStyles.Italic;
		placeholderText.color = new Color(1, 1, 1, 0.5f);

		RectTransform placeholderRect = placeholder.GetComponent<RectTransform>();
		placeholderRect.anchorMin = Vector2.zero;
		placeholderRect.anchorMax = Vector2.one;
		placeholderRect.offsetMin = Vector2.zero;
		placeholderRect.offsetMax = Vector2.zero;

		UIThemeBinder placeholderBinder = placeholder.AddComponent<UIThemeBinder>();
		placeholderBinder.colorKey = "Default_Light";
		placeholderBinder.fontKey = "Default_Font";
		placeholderBinder.fontSizeKey = "Default_Size";
		// Alpha handling is tricky with binder, but let's assume Default_Light is visible.
		// Ideally we'd have Default_Hint color. For now, use Default_Light.

		// Text
		GameObject text = new GameObject("Text");
		text.transform.SetParent(textArea.transform, false);
		TextMeshProUGUI textComponent = text.AddComponent<TextMeshProUGUI>();
		textComponent.text = "";

		RectTransform textRect = text.GetComponent<RectTransform>();
		textRect.anchorMin = Vector2.zero;
		textRect.anchorMax = Vector2.one;
		textRect.offsetMin = Vector2.zero;
		textRect.offsetMax = Vector2.zero;

		UIThemeBinder textBinder = text.AddComponent<UIThemeBinder>();
		textBinder.colorKey = "Default_Light";
		textBinder.fontKey = "Default_Font";
		textBinder.fontSizeKey = "Default_Size";

		input.textViewport = textAreaRect;
		input.textComponent = textComponent;
		input.placeholder = placeholderText;
		input.targetGraphic = bgImg;

		bgBinder.ApplyTheme();
		placeholderBinder.ApplyTheme();
		textBinder.ApplyTheme();
	}

	[MenuItem("GameObject/UI/Theme/Dropdown", false, 17)]
	public static void CreateThemeDropdown(MenuCommand menuCommand)
	{
		GameObject go = CreateUIElement("Theme_Dropdown", menuCommand);
		RectTransform rect = go.GetComponent<RectTransform>();
		rect.sizeDelta = new Vector2(200, 60);

		Image bgImg = go.AddComponent<Image>();
		bgImg.type = Image.Type.Sliced;

		TMP_Dropdown dropdown = go.AddComponent<TMP_Dropdown>();
		dropdown.transition = Selectable.Transition.None;

		UIThemeBinder bgBinder = go.AddComponent<UIThemeBinder>();
		bgBinder.colorKey = "Default_Basic";
		bgBinder.spriteKey = "Default_Frame";

		// Label
		GameObject label = new GameObject("Label");
		label.transform.SetParent(go.transform, false);
		TextMeshProUGUI labelText = label.AddComponent<TextMeshProUGUI>();
		labelText.text = "Option A";
		labelText.alignment = TextAlignmentOptions.Left;

		RectTransform labelRect = label.GetComponent<RectTransform>();
		labelRect.anchorMin = Vector2.zero;
		labelRect.anchorMax = Vector2.one;
		labelRect.offsetMin = new Vector2(10, 0);
		labelRect.offsetMax = new Vector2(-30, 0);

		UIThemeBinder labelBinder = label.AddComponent<UIThemeBinder>();
		labelBinder.colorKey = "Default_Light";
		labelBinder.fontKey = "Default_Font";
		labelBinder.fontSizeKey = "Default_Size";

		// Arrow
		GameObject arrow = new GameObject("Arrow");
		arrow.transform.SetParent(go.transform, false);
		Image arrowImg = arrow.AddComponent<Image>();

		RectTransform arrowRect = arrow.GetComponent<RectTransform>();
		arrowRect.anchorMin = new Vector2(1, 0.5f);
		arrowRect.anchorMax = new Vector2(1, 0.5f);
		arrowRect.sizeDelta = new Vector2(20, 20);
		arrowRect.anchoredPosition = new Vector2(-15, 0);

		UIThemeBinder arrowBinder = arrow.AddComponent<UIThemeBinder>();
		arrowBinder.colorKey = "Default_Light";
		arrowBinder.spriteKey = "Default_Frame";

		// Template (Hidden by default)
		GameObject template = new GameObject("Template");
		template.transform.SetParent(go.transform, false);
		Image templateBg = template.AddComponent<Image>();
		templateBg.type = Image.Type.Sliced;

		ScrollRect templateScroll = template.AddComponent<ScrollRect>();
		templateScroll.horizontal = false;
		templateScroll.vertical = true;

		RectTransform templateRect = template.GetComponent<RectTransform>();
		templateRect.anchorMin = new Vector2(0, 0);
		templateRect.anchorMax = new Vector2(1, 0);
		templateRect.pivot = new Vector2(0.5f, 1);
		templateRect.anchoredPosition = new Vector2(0, 2);
		templateRect.sizeDelta = new Vector2(0, 150);

		UIThemeBinder templateBinder = template.AddComponent<UIThemeBinder>();
		templateBinder.colorKey = "Default_Basic";
		templateBinder.spriteKey = "Default_Frame";

		// Viewport
		GameObject viewport = new GameObject("Viewport");
		viewport.transform.SetParent(template.transform, false);
		Image viewportImg = viewport.AddComponent<Image>();
		viewport.AddComponent<Mask>();

		RectTransform viewportRect = viewport.GetComponent<RectTransform>();
		viewportRect.anchorMin = Vector2.zero;
		viewportRect.anchorMax = Vector2.one;
		viewportRect.offsetMin = new Vector2(0, 0);
		viewportRect.offsetMax = new Vector2(0, 0);

		// Content
		GameObject content = new GameObject("Content");
		content.transform.SetParent(viewport.transform, false);
		RectTransform contentRect = content.AddComponent<RectTransform>();
		contentRect.anchorMin = new Vector2(0, 1);
		contentRect.anchorMax = new Vector2(1, 1);
		contentRect.pivot = new Vector2(0.5f, 1);
		contentRect.sizeDelta = new Vector2(0, 60);

		// Item
		GameObject item = new GameObject("Item");
		item.transform.SetParent(content.transform, false);
		Toggle itemToggle = item.AddComponent<Toggle>();
		itemToggle.transition = Selectable.Transition.None;

		RectTransform itemRect = item.GetComponent<RectTransform>();
		itemRect.anchorMin = new Vector2(0, 0.5f);
		itemRect.anchorMax = new Vector2(1, 0.5f);
		itemRect.sizeDelta = new Vector2(0, 50);

		Image itemBg = item.AddComponent<Image>();
		UIThemeBinder itemBgBinder = item.AddComponent<UIThemeBinder>();
		itemBgBinder.colorKey = "Default_Basic";
		itemBgBinder.spriteKey = "Default_Frame";

		// Item Checkmark
		GameObject itemCheck = new GameObject("Item Checkmark");
		itemCheck.transform.SetParent(item.transform, false);
		Image itemCheckImg = itemCheck.AddComponent<Image>();

		RectTransform itemCheckRect = itemCheck.GetComponent<RectTransform>();
		itemCheckRect.anchorMin = new Vector2(0, 0.5f);
		itemCheckRect.anchorMax = new Vector2(0, 0.5f);
		itemCheckRect.sizeDelta = new Vector2(20, 20);
		itemCheckRect.anchoredPosition = new Vector2(10, 0);

		UIThemeBinder itemCheckBinder = itemCheck.AddComponent<UIThemeBinder>();
		itemCheckBinder.colorKey = "Default_Light";
		itemCheckBinder.spriteKey = "Default_Frame";

		// Item Label
		GameObject itemLabel = new GameObject("Item Label");
		itemLabel.transform.SetParent(item.transform, false);
		TextMeshProUGUI itemLabelText = itemLabel.AddComponent<TextMeshProUGUI>();
		itemLabelText.text = "Option A";
		itemLabelText.alignment = TextAlignmentOptions.Left;

		RectTransform itemLabelRect = itemLabel.GetComponent<RectTransform>();
		itemLabelRect.anchorMin = Vector2.zero;
		itemLabelRect.anchorMax = Vector2.one;
		itemLabelRect.offsetMin = new Vector2(30, 0);
		itemLabelRect.offsetMax = new Vector2(-10, 0);

		UIThemeBinder itemLabelBinder = itemLabel.AddComponent<UIThemeBinder>();
		itemLabelBinder.colorKey = "Default_Light";
		itemLabelBinder.fontKey = "Default_Font";
		itemLabelBinder.fontSizeKey = "Default_Size";

		// Setup Dropdown
		dropdown.targetGraphic = bgImg;
		dropdown.template = templateRect;
		dropdown.captionText = labelText;
		dropdown.itemText = itemLabelText;

		// Setup Template
		templateScroll.content = contentRect;
		templateScroll.viewport = viewportRect;

		// Setup Item
		itemToggle.targetGraphic = itemBg;
		itemToggle.graphic = itemCheckImg;
		itemToggle.isOn = true;

		template.SetActive(false);

		// Apply Themes
		bgBinder.ApplyTheme();
		labelBinder.ApplyTheme();
		arrowBinder.ApplyTheme();
		templateBinder.ApplyTheme();
		itemBgBinder.ApplyTheme();
		itemCheckBinder.ApplyTheme();
		itemLabelBinder.ApplyTheme();
	}

	[MenuItem("GameObject/UI/Theme/ScrollView", false, 18)]
	public static void CreateThemeScrollView(MenuCommand menuCommand)
	{
		GameObject go = CreateUIElement("Theme_ScrollView", menuCommand);
		RectTransform rect = go.GetComponent<RectTransform>();
		rect.sizeDelta = new Vector2(300, 300);

		Image bgImg = go.AddComponent<Image>();
		bgImg.type = Image.Type.Sliced;

		ScrollRect scrollRect = go.AddComponent<ScrollRect>();

		UIThemeBinder bgBinder = go.AddComponent<UIThemeBinder>();
		bgBinder.colorKey = "Default_Basic";
		bgBinder.spriteKey = "Default_Frame";

		// Viewport
		GameObject viewport = new GameObject("Viewport");
		viewport.transform.SetParent(go.transform, false);
		Image viewportImg = viewport.AddComponent<Image>();
		viewport.AddComponent<Mask>();

		RectTransform viewportRect = viewport.GetComponent<RectTransform>();
		viewportRect.anchorMin = Vector2.zero;
		viewportRect.anchorMax = Vector2.one;
		viewportRect.pivot = new Vector2(0, 1);
		viewportRect.offsetMin = new Vector2(0, 0);
		viewportRect.offsetMax = new Vector2(0, 0);

		// Content
		GameObject content = new GameObject("Content");
		content.transform.SetParent(viewport.transform, false);
		RectTransform contentRect = content.AddComponent<RectTransform>();
		contentRect.anchorMin = new Vector2(0, 1);
		contentRect.anchorMax = new Vector2(1, 1);
		contentRect.pivot = new Vector2(0.5f, 1);
		contentRect.sizeDelta = new Vector2(0, 300);

		scrollRect.viewport = viewportRect;
		scrollRect.content = contentRect;

		// We could add Scrollbars here by calling CreateThemeScrollbar programmatically,
		// but MenuCommands expect a menu context.
		// For simplicity, let's just create basic themed scrollbars here.

		// Vertical Scrollbar (Flattened, matching CreateThemeScrollbar)
		GameObject vScroll = new GameObject("Scrollbar Vertical");
		vScroll.transform.SetParent(go.transform, false);
		RectTransform vScrollRect = vScroll.AddComponent<RectTransform>();
		vScrollRect.anchorMin = new Vector2(1, 0);
		vScrollRect.anchorMax = new Vector2(1, 1);
		vScrollRect.pivot = new Vector2(1, 1);
		vScrollRect.sizeDelta = new Vector2(20, 0);

		Scrollbar vScrollbar = vScroll.AddComponent<Scrollbar>();
		vScrollbar.transition = Selectable.Transition.None; // Ensure transition is None like standalone
		vScrollbar.direction = Scrollbar.Direction.BottomToTop;

		Image vBg = vScroll.AddComponent<Image>();
		vBg.type = Image.Type.Sliced;
		UIThemeBinder vBgBinder = vScroll.AddComponent<UIThemeBinder>();
		vBgBinder.colorKey = "Default_Basic";
		vBgBinder.spriteKey = "Default_Frame";

		// Handle (Direct Child)
		GameObject vHandle = new GameObject("Handle");
		vHandle.transform.SetParent(vScroll.transform, false);
		Image vHandleImg = vHandle.AddComponent<Image>();
		vHandleImg.type = Image.Type.Sliced;

		RectTransform vHandleRect = vHandle.GetComponent<RectTransform>();
		vHandleRect.offsetMin = new Vector2(0, 0);
		vHandleRect.offsetMax = new Vector2(0, 0);
		// vHandleRect.sizeDelta is not needed as anchors are driven, but ensuring offsets are 0 is key

		UIThemeBinder vHandleBinder = vHandle.AddComponent<UIThemeBinder>();
		vHandleBinder.colorKey = "Default_Light";
		vHandleBinder.spriteKey = "Default_Frame";

		vScrollbar.handleRect = vHandleRect;
		vScrollbar.targetGraphic = vHandleImg;

		scrollRect.verticalScrollbar = vScrollbar;

		// Adjust Viewport
		viewportRect.offsetMax = new Vector2(-20, 0);

		bgBinder.ApplyTheme();
		vBgBinder.ApplyTheme();
		vHandleBinder.ApplyTheme();
	}

	private static GameObject CreateUIElement(string name, MenuCommand menuCommand)
	{
		GameObject go = new GameObject(name);
		GameObjectUtility.SetParentAndAlign(go, menuCommand.context as GameObject);

		// Ensure RectTransform
		if (go.GetComponent<RectTransform>() == null)
			go.AddComponent<RectTransform>();

		Undo.RegisterCreatedObjectUndo(go, "Create " + name);
		Selection.activeObject = go;
		return go;
	}
}
#endif
