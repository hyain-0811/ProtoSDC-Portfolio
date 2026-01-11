using UnityEngine;
using UnityEngine.UI;
using UnityEditor;
using UnityEditor.UI;
using TMPro.EditorUtilities;
using TMPro;
using System.Collections.Generic;
using System.Linq;

[CustomEditor(typeof(Image))]
[CanEditMultipleObjects]
public class ThemeImageEditor : ImageEditor
{
	SerializedProperty m_SourceImage;
	// m_Color, m_Material, m_RaycastTarget, m_Maskable are inherited from GraphicEditor
	SerializedProperty m_Type;
	SerializedProperty m_FillMethod;
	SerializedProperty m_FillOrigin;
	SerializedProperty m_FillAmount;
	SerializedProperty m_FillClockwise;
	SerializedProperty m_PreserveAspect;
	SerializedProperty m_UseSpriteMesh;
	SerializedProperty m_FillCenter;
	SerializedProperty m_PixelsPerUnitMultiplier;

	protected override void OnEnable()
	{
		base.OnEnable(); // Initializes inherited properties

		// Find Image specific properties
		m_SourceImage = serializedObject.FindProperty("m_Sprite");
		m_Type = serializedObject.FindProperty("m_Type");
		m_FillMethod = serializedObject.FindProperty("m_FillMethod");
		m_FillOrigin = serializedObject.FindProperty("m_FillOrigin");
		m_FillAmount = serializedObject.FindProperty("m_FillAmount");
		m_FillClockwise = serializedObject.FindProperty("m_FillClockwise");
		m_PreserveAspect = serializedObject.FindProperty("m_PreserveAspect");
		m_UseSpriteMesh = serializedObject.FindProperty("m_UseSpriteMesh");
		m_FillCenter = serializedObject.FindProperty("m_FillCenter");
		m_PixelsPerUnitMultiplier = serializedObject.FindProperty("m_PixelsPerUnitMultiplier");
	}

	public override void OnInspectorGUI()
	{
		var binder = (target as Component).GetComponent<UIThemeBinder>();
		if (binder == null)
		{
			base.OnInspectorGUI();
			return;
		}

		serializedObject.Update();

		// Find Theme Data
		ThemeData theme = null;
		var manager = Object.FindFirstObjectByType<ThemeManager>();
		if (manager != null) theme = manager.CurrentTheme;

		// Fallback: Try AssetDatabase (Editor Only)
		if (theme == null)
		{
			string[] guids = AssetDatabase.FindAssets("t:ThemeData");
			if (guids.Length > 0)
			{
				string path = AssetDatabase.GUIDToAssetPath(guids[0]);
				theme = AssetDatabase.LoadAssetAtPath<ThemeData>(path);
			}
		}

		// 1. Source Image -> Theme Sprite Key
		if (theme != null)
		{
			DrawThemeDropdown(binder, "spriteKey", "Source Image (Theme)", theme.Sprites.Select(x => x.name).ToList(), (key) =>
			{
				var sprite = theme.GetSprite(key);
				if (sprite != null) m_SourceImage.objectReferenceValue = sprite;
			}, (Sprite)m_SourceImage.objectReferenceValue, theme, "Sprite");

			if (string.IsNullOrEmpty(binder.spriteKey))
			{
				EditorGUILayout.PropertyField(m_SourceImage);
			}
		}
		else
		{
			// Fallback: Allow manual assignment AND draw standard field
			EditorGUILayout.BeginHorizontal();
			EditorGUILayout.PrefixLabel("Theme Data");
			var newTheme = (ThemeData)EditorGUILayout.ObjectField(theme, typeof(ThemeData), false);
			if (newTheme != null) theme = newTheme;
			EditorGUILayout.EndHorizontal();

			EditorGUILayout.PropertyField(m_SourceImage);
		}

		// 2. Color -> Theme Color Key
		if (theme != null)
		{
			DrawThemeDropdown(binder, "colorKey", "Color (Theme)", theme.Colors.Select(x => x.name).ToList(), (key) =>
			{
				// [Fix] Only apply color if key is valid (not None)
				if (!string.IsNullOrEmpty(key))
				{
					var color = theme.GetColor(key);
					m_Color.colorValue = color;
				}
			}, m_Color.colorValue, theme, "Color");

			if (string.IsNullOrEmpty(binder.colorKey))
			{
				EditorGUILayout.PropertyField(m_Color);
			}
		}
		else
		{
			EditorGUILayout.PropertyField(m_Color);
		}

		// 3. Standard Properties
		EditorGUILayout.PropertyField(m_Material);
		EditorGUILayout.PropertyField(m_RaycastTarget);
		EditorGUILayout.PropertyField(m_Maskable);

		EditorGUILayout.Space();

		// 4. Image Type Logic (Simplified replication of ImageEditor)
		if (m_SourceImage.objectReferenceValue != null)
		{
			EditorGUILayout.PropertyField(m_Type);

			Image.Type type = (Image.Type)m_Type.enumValueIndex;
			if (type == Image.Type.Sliced || type == Image.Type.Tiled)
			{
				EditorGUILayout.PropertyField(m_FillCenter);
				EditorGUILayout.PropertyField(m_PixelsPerUnitMultiplier);
			}
			else if (type == Image.Type.Filled)
			{
				EditorGUILayout.PropertyField(m_FillMethod);
				EditorGUILayout.PropertyField(m_FillOrigin);
				EditorGUILayout.PropertyField(m_FillAmount);
				EditorGUILayout.PropertyField(m_FillClockwise);
				EditorGUILayout.PropertyField(m_PreserveAspect);
			}
			else if (type == Image.Type.Simple)
			{
				EditorGUILayout.PropertyField(m_UseSpriteMesh);
				EditorGUILayout.PropertyField(m_PreserveAspect);
				EditorGUILayout.PropertyField(m_PixelsPerUnitMultiplier); // Native size button usually handles this but let's expose it
			}

			EditorGUILayout.Space();
			if (GUILayout.Button("Set Native Size"))
			{
				foreach (var obj in targets)
				{
					(obj as Image).SetNativeSize();
				}
			}
		}

		// 5. Extra Binder Settings
		SerializedObject binderSO = new SerializedObject(binder);
		binderSO.Update();
		EditorGUILayout.Space();
		EditorGUILayout.LabelField("Theme Settings", EditorStyles.boldLabel);
		EditorGUILayout.PropertyField(binderSO.FindProperty("useHoverEffect"));
		binderSO.ApplyModifiedProperties();

		serializedObject.ApplyModifiedProperties();
	}

	private void DrawThemeDropdown<T>(UIThemeBinder binder, string propertyName, string label, List<string> options, System.Action<string> onApply, T currentValue, ThemeData theme, string typeName)
	{
		SerializedObject binderSO = new SerializedObject(binder);
		binderSO.Update();
		SerializedProperty prop = binderSO.FindProperty(propertyName);

		EditorGUILayout.BeginHorizontal();
		EditorGUILayout.PrefixLabel(label);

		// Smart Auto-Link Logic
		string matchedKey = null;
		if (currentValue != null)
		{
			matchedKey = FindMatchingKey(theme, currentValue, typeName);

			// Check if we should auto-link
			if (!string.IsNullOrEmpty(matchedKey) && string.IsNullOrEmpty(prop.stringValue))
			{
				string stateKey = $"{binder.GetInstanceID()}_{propertyName}";
				bool isManuallyUnlinked = ThemeAutoMatchState.IsManuallyUnlinked(stateKey);
				string lastMatch = ThemeAutoMatchState.GetLastMatch(stateKey);

				// If match changed, reset unlinked state (user changed color to another theme color)
				if (matchedKey != lastMatch)
				{
					isManuallyUnlinked = false;
					ThemeAutoMatchState.SetManuallyUnlinked(stateKey, false);
				}

				ThemeAutoMatchState.SetLastMatch(stateKey, matchedKey);

				if (!isManuallyUnlinked)
				{
					// [Changed] Disable auto-assignment. Only show link suggestion button.
					// prop.stringValue = matchedKey;
					// onApply?.Invoke(matchedKey);
				}
			}
		}

		int currentIndex = options.IndexOf(prop.stringValue);

		var displayOptions = new List<string> { "None" };
		displayOptions.AddRange(options);

		int selected = EditorGUILayout.Popup(currentIndex + 1, displayOptions.ToArray());

		if (selected > 0)
		{
			string newKey = options[selected - 1];
			if (prop.stringValue != newKey)
			{
				prop.stringValue = newKey;
				onApply?.Invoke(newKey);

				// Reset unlinked state since user manually picked a key
				string stateKey = $"{binder.GetInstanceID()}_{propertyName}";
				ThemeAutoMatchState.SetManuallyUnlinked(stateKey, false);
			}
		}
		else
		{
			// User explicitly selected None
			if (!string.IsNullOrEmpty(prop.stringValue))
			{
				prop.stringValue = "";
				onApply?.Invoke("");

				// Mark as manually unlinked
				string stateKey = $"{binder.GetInstanceID()}_{propertyName}";
				ThemeAutoMatchState.SetManuallyUnlinked(stateKey, true);

				// [Fix] Also update lastMatch to prevent immediate re-linking if the default value matches a theme key
				string currentMatch = FindMatchingKey(theme, currentValue, typeName);
				if (!string.IsNullOrEmpty(currentMatch))
				{
					ThemeAutoMatchState.SetLastMatch(stateKey, currentMatch);
				}
			}

			// Link Suggestion (if manually unlinked but match exists)
			if (!string.IsNullOrEmpty(matchedKey) && string.IsNullOrEmpty(prop.stringValue))
			{
				if (GUILayout.Button($"Link: {matchedKey}", GUILayout.ExpandWidth(false)))
				{
					prop.stringValue = matchedKey;
					onApply?.Invoke(matchedKey);

					string stateKey = $"{binder.GetInstanceID()}_{propertyName}";
					ThemeAutoMatchState.SetManuallyUnlinked(stateKey, false);
				}
			}
			// Add New Key Button (only if no match)
			else if (currentValue != null)
			{
				if (GUILayout.Button("+", GUILayout.Width(20)))
				{
					ShowAddKeyPopup(theme, typeName, currentValue, (newKey) =>
					{
						prop.stringValue = newKey;
						binderSO.ApplyModifiedProperties();
						onApply?.Invoke(newKey);
					});
				}
			}
		}

		EditorGUILayout.EndHorizontal();
		binderSO.ApplyModifiedProperties();
	}

	private string FindMatchingKey<T>(ThemeData theme, T value, string typeName)
	{
		if (typeName == "Color" && value is Color c)
		{
			// Approximate color matching
			var match = theme.Colors.FirstOrDefault(x => IsColorEqual(x.value, c));
			return match?.name;
		}
		else if (typeName == "Sprite" && value is Sprite s)
		{
			var match = theme.Sprites.FirstOrDefault(x => x.value == s);
			return match?.name;
		}
		return null;
	}

	private bool IsColorEqual(Color a, Color b)
	{
		return Mathf.Abs(a.r - b.r) < 0.01f &&
			   Mathf.Abs(a.g - b.g) < 0.01f &&
			   Mathf.Abs(a.b - b.b) < 0.01f &&
			   Mathf.Abs(a.a - b.a) < 0.01f;
	}

	private void ShowAddKeyPopup<T>(ThemeData theme, string typeName, T value, System.Action<string> onAdded)
	{
		PopupWindow.Show(new Rect(Event.current.mousePosition, Vector2.zero), new AddKeyPopup(theme, typeName, value, onAdded));
	}
}

public static class ThemeAutoMatchState
{
	private static Dictionary<string, bool> _unlinkedState = new Dictionary<string, bool>();
	private static Dictionary<string, string> _lastMatchState = new Dictionary<string, string>();

	public static bool IsManuallyUnlinked(string key)
	{
		return _unlinkedState.ContainsKey(key) && _unlinkedState[key];
	}

	public static void SetManuallyUnlinked(string key, bool unlinked)
	{
		_unlinkedState[key] = unlinked;
	}

	public static string GetLastMatch(string key)
	{
		return _lastMatchState.ContainsKey(key) ? _lastMatchState[key] : null;
	}

	public static void SetLastMatch(string key, string match)
	{
		_lastMatchState[key] = match;
	}
}

[CustomEditor(typeof(TextMeshProUGUI))]
[CanEditMultipleObjects]
public class ThemeTMPEditor : TMP_EditorPanelUI
{
	public override void OnInspectorGUI()
	{
		var binder = (target as Component).GetComponent<UIThemeBinder>();

		// Draw Theme Controls at the TOP if binder exists
		if (binder != null)
		{
			ThemeEditorUtility.DrawBinderGUI(target as Component);
			EditorGUILayout.Space();
			EditorGUILayout.LabelField("Standard Settings", EditorStyles.boldLabel);
		}

		base.OnInspectorGUI();
	}
}

public static class ThemeEditorUtility
{
	public static void DrawBinderGUI(Component target)
	{
		if (target == null) return;

		var binder = target.GetComponent<UIThemeBinder>();
		if (binder == null) return;

		SerializedObject so = new SerializedObject(binder);
		so.Update();

		SerializedProperty colorKeyProp = so.FindProperty("colorKey");
		SerializedProperty spriteKeyProp = so.FindProperty("spriteKey");
		SerializedProperty fontKeyProp = so.FindProperty("fontKey");
		SerializedProperty fontSizeKeyProp = so.FindProperty("fontSizeKey");
		SerializedProperty useHoverProp = so.FindProperty("useHoverEffect");

		ThemeData theme = null;
		var manager = Object.FindFirstObjectByType<ThemeManager>();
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

		if (theme != null)
		{
			if (target is Image)
			{
				// Handled by ThemeImageEditor now
			}
			else if (target is TextMeshProUGUI tmp)
			{
				DrawDropdown(fontKeyProp, "Theme Font", theme.Fonts.Select(x => x.name).ToList(), theme, "Font", tmp.font);
				DrawDropdown(fontSizeKeyProp, "Theme Size", theme.Floats.Select(x => x.name).ToList(), theme, "Float", tmp.fontSize);
				DrawDropdown(colorKeyProp, "Theme Color", theme.Colors.Select(x => x.name).ToList(), theme, "Color", tmp.color);
			}

			EditorGUILayout.PropertyField(useHoverProp);
		}
		else
		{
			EditorGUILayout.HelpBox("No ThemeData found.", MessageType.Warning);
		}

		so.ApplyModifiedProperties();
	}

	private static void DrawDropdown<T>(SerializedProperty property, string label, List<string> options, ThemeData theme, string typeName, T currentValue)
	{
		if (options == null) options = new List<string>();

		EditorGUILayout.BeginHorizontal(); // Start Horizontal for Popup + Add Button

		// Smart Auto-Link Logic
		string matchedKey = null;
		if (currentValue != null)
		{
			matchedKey = FindMatchingKey(theme, currentValue, typeName);

			// Check if we should auto-link
			if (!string.IsNullOrEmpty(matchedKey) && string.IsNullOrEmpty(property.stringValue))
			{
				string stateKey = $"{property.serializedObject.targetObject.GetInstanceID()}_{property.propertyPath}";
				bool isManuallyUnlinked = ThemeAutoMatchState.IsManuallyUnlinked(stateKey);
				string lastMatch = ThemeAutoMatchState.GetLastMatch(stateKey);

				// If match changed, reset unlinked state
				if (matchedKey != lastMatch)
				{
					isManuallyUnlinked = false;
					ThemeAutoMatchState.SetManuallyUnlinked(stateKey, false);
				}

				ThemeAutoMatchState.SetLastMatch(stateKey, matchedKey);

				if (!isManuallyUnlinked)
				{
					// [Changed] Disable auto-assignment. Only show link suggestion button.
					// property.stringValue = matchedKey;
				}
			}
		}

		int currentIndex = options.IndexOf(property.stringValue);

		var displayOptions = new List<string> { "None" };
		displayOptions.AddRange(options);

		int selected = EditorGUILayout.Popup(label, currentIndex + 1, displayOptions.ToArray());

		if (selected > 0)
		{
			property.stringValue = options[selected - 1];

			// Reset unlinked state
			string stateKey = $"{property.serializedObject.targetObject.GetInstanceID()}_{property.propertyPath}";
			ThemeAutoMatchState.SetManuallyUnlinked(stateKey, false);
		}
		else
		{
			// User explicitly selected None
			if (!string.IsNullOrEmpty(property.stringValue))
			{
				property.stringValue = "";

				// Mark as manually unlinked
				string stateKey = $"{property.serializedObject.targetObject.GetInstanceID()}_{property.propertyPath}";
				ThemeAutoMatchState.SetManuallyUnlinked(stateKey, true);

				// [Fix] Also update lastMatch to prevent immediate re-linking if the default value matches a theme key
				string currentMatch = FindMatchingKey(theme, currentValue, typeName);
				if (!string.IsNullOrEmpty(currentMatch))
				{
					ThemeAutoMatchState.SetLastMatch(stateKey, currentMatch);
				}
			}

			// Link Suggestion
			if (!string.IsNullOrEmpty(matchedKey) && string.IsNullOrEmpty(property.stringValue))
			{
				if (GUILayout.Button($"Link: {matchedKey}", GUILayout.ExpandWidth(false)))
				{
					property.stringValue = matchedKey;

					string stateKey = $"{property.serializedObject.targetObject.GetInstanceID()}_{property.propertyPath}";
					ThemeAutoMatchState.SetManuallyUnlinked(stateKey, false);
				}
			}
			// Add New Key Button
			else if (currentValue != null)
			{
				if (GUILayout.Button("+", GUILayout.Width(20)))
				{
					ShowAddKeyPopup(theme, typeName, currentValue, (newKey) =>
					{
						property.stringValue = newKey;
						property.serializedObject.ApplyModifiedProperties();
					});
				}
			}
		}
		EditorGUILayout.EndHorizontal();
	}

	private static string FindMatchingKey<T>(ThemeData theme, T value, string typeName)
	{
		if (typeName == "Color" && value is Color c)
		{
			var match = theme.Colors.FirstOrDefault(x => IsColorEqual(x.value, c));
			return match?.name;
		}
		else if (typeName == "Font" && value is TMP_FontAsset f)
		{
			var match = theme.Fonts.FirstOrDefault(x => x.value == f);
			return match?.name;
		}
		else if (typeName == "Float" && value is float fl)
		{
			var match = theme.Floats.FirstOrDefault(x => Mathf.Abs(x.value - fl) < 0.01f);
			return match?.name;
		}
		return null;
	}

	private static bool IsColorEqual(Color a, Color b)
	{
		return Mathf.Abs(a.r - b.r) < 0.01f &&
			   Mathf.Abs(a.g - b.g) < 0.01f &&
			   Mathf.Abs(a.b - b.b) < 0.01f &&
			   Mathf.Abs(a.a - b.a) < 0.01f;
	}

	private static void ShowAddKeyPopup<T>(ThemeData theme, string typeName, T value, System.Action<string> onAdded)
	{
		PopupWindow.Show(new Rect(Event.current.mousePosition, Vector2.zero), new AddKeyPopup(theme, typeName, value, onAdded));
	}
}

public class AddKeyPopup : PopupWindowContent
{
	private ThemeData _theme;
	private string _typeName;
	private object _value;
	private System.Action<string> _onAdded;
	private string _newKeyName;

	public AddKeyPopup(ThemeData theme, string typeName, object value, System.Action<string> onAdded)
	{
		_theme = theme;
		_typeName = typeName;
		_value = value;
		_onAdded = onAdded;

		// Set default name based on convention
		if (_typeName == "Color") _newKeyName = "Color_Name";
		else if (_typeName == "Sprite") _newKeyName = "Sprite_Name";
		else if (_typeName == "Font") _newKeyName = "Font_Name";
		else if (_typeName == "Float") _newKeyName = "Size_Name";
		else _newKeyName = $"{_typeName}_Name";
	}

	public override Vector2 GetWindowSize()
	{
		return new Vector2(400, 80);
	}

	public override void OnGUI(Rect rect)
	{
		GUILayout.Label($"Add New {_typeName} Key", EditorStyles.boldLabel);

		GUI.SetNextControlName("KeyInput");
		_newKeyName = EditorGUILayout.TextField("Key Name", _newKeyName);

		// Auto-focus the text field
		if (Event.current.type == EventType.Repaint && GUI.GetNameOfFocusedControl() != "KeyInput")
		{
			GUI.FocusControl("KeyInput");
		}

		if (GUILayout.Button("Add & Apply"))
		{
			if (string.IsNullOrEmpty(_newKeyName)) return;

			// Check duplicate
			bool exists = false;
			if (_typeName == "Color") exists = _theme.Colors.Any(x => x.name == _newKeyName);
			else if (_typeName == "Sprite") exists = _theme.Sprites.Any(x => x.name == _newKeyName);
			else if (_typeName == "Font") exists = _theme.Fonts.Any(x => x.name == _newKeyName);
			else if (_typeName == "Float") exists = _theme.Floats.Any(x => x.name == _newKeyName);

			if (exists)
			{
				EditorUtility.DisplayDialog("Error", "Key name already exists!", "OK");
				return;
			}

			// Add to Theme
			Undo.RecordObject(_theme, "Add Theme Key");
			if (_typeName == "Color") _theme.Colors.Add(new ThemeData.ColorDef { name = _newKeyName, value = (Color)_value });
			else if (_typeName == "Sprite") _theme.Sprites.Add(new ThemeData.SpriteDef { name = _newKeyName, value = (Sprite)_value });
			else if (_typeName == "Font") _theme.Fonts.Add(new ThemeData.FontDef { name = _newKeyName, value = (TMP_FontAsset)_value });
			else if (_typeName == "Float") _theme.Floats.Add(new ThemeData.FloatDef { name = _newKeyName, value = (float)_value });

			EditorUtility.SetDirty(_theme);
			AssetDatabase.SaveAssets();

			_onAdded?.Invoke(_newKeyName);
			editorWindow.Close();
		}
	}
}
