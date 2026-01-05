using UnityEngine;
using UnityEngine.UI;
using TMPro;
using UnityEditor;
using System.Collections.Generic;
using System.Linq;

[CustomEditor(typeof(UIThemeBinder))]
[CanEditMultipleObjects]
public class UIThemeBinderEditor : Editor
{
	SerializedProperty colorKeyProp;
	SerializedProperty spriteKeyProp;
	SerializedProperty fontKeyProp;
	SerializedProperty fontSizeKeyProp;
	SerializedProperty useHoverEffectProp;

	private void OnEnable()
	{
		colorKeyProp = serializedObject.FindProperty("colorKey");
		spriteKeyProp = serializedObject.FindProperty("spriteKey");
		fontKeyProp = serializedObject.FindProperty("fontKey");
		fontSizeKeyProp = serializedObject.FindProperty("fontSizeKey");
		useHoverEffectProp = serializedObject.FindProperty("useHoverEffect");
	}

	public override void OnInspectorGUI()
	{
		// Check if host component exists (Image, TMP, etc.)
		// If so, the host editor (ThemeImageEditor, etc.) will draw the settings.
		// We just show a small info message or nothing.
		Component comp = target as Component;
		if (comp.GetComponent<Image>() != null || comp.GetComponent<TMPro.TextMeshProUGUI>() != null)
		{
			EditorGUILayout.HelpBox("Theme settings are integrated into the host component (Image/Text) inspector.", MessageType.Info);
			return;
		}

		serializedObject.Update();

		// Find Theme Data
		ThemeData theme = null;
		// ... (Rest of the existing logic for standalone binder)
		var manager = FindFirstObjectByType<ThemeManager>();
		if (manager != null) theme = manager.CurrentTheme;
		else
		{
			string[] guids = AssetDatabase.FindAssets("t:ThemeData");
			if (guids.Length > 0)
			{
				string path = AssetDatabase.GUIDToAssetPath(guids[0]);
				theme = AssetDatabase.LoadAssetAtPath<ThemeData>(path);
			}
		}

		DrawDropdown(colorKeyProp, "Color Key", theme?.Colors.Select(x => x.name).ToList());
		DrawDropdown(spriteKeyProp, "Sprite Key", theme?.Sprites.Select(x => x.name).ToList());
		DrawDropdown(fontKeyProp, "Font Key", theme?.Fonts.Select(x => x.name).ToList());
		DrawDropdown(fontSizeKeyProp, "Font Size Key", theme?.Floats.Select(x => x.name).ToList());

		EditorGUILayout.PropertyField(useHoverEffectProp);

		if (theme == null)
		{
			EditorGUILayout.HelpBox("No ThemeData found in Project or Scene.", MessageType.Warning);
		}

		serializedObject.ApplyModifiedProperties();
	}

	private void DrawDropdown(SerializedProperty property, string label, List<string> options)
	{
		if (options == null) options = new List<string>();

		int currentIndex = options.IndexOf(property.stringValue);

		var displayOptions = new List<string> { "None" };
		displayOptions.AddRange(options);

		int selected = EditorGUILayout.Popup(label, currentIndex + 1, displayOptions.ToArray());

		if (selected > 0)
		{
			property.stringValue = options[selected - 1];
		}
		else
		{
			property.stringValue = "";
		}
	}
}
