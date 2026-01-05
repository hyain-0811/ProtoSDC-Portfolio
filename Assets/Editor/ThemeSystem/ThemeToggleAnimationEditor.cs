using UnityEngine;
using UnityEngine.UI;
using UnityEditor;
using UnityEditor.UI; // Required for ToggleEditor
using System.Collections.Generic;
using System.Linq;

[CustomEditor(typeof(ThemeToggleAnimation))]
[CanEditMultipleObjects]
public class ThemeToggleAnimationEditor : ToggleEditor
{
	SerializedProperty m_InteractableProperty;
	SerializedProperty m_TargetGraphicProperty;
	SerializedProperty m_TransitionProperty;
	SerializedProperty m_ColorBlockProperty;
	SerializedProperty m_SpriteStateProperty;
	SerializedProperty m_AnimationTriggersProperty;
	SerializedProperty m_NavigationProperty;
	SerializedProperty m_IsOnProperty;
	SerializedProperty m_ToggleTransitionProperty;
	SerializedProperty m_GraphicProperty;
	SerializedProperty m_GroupProperty;
	SerializedProperty m_OnValueChangedProperty;

	SerializedProperty _useThemeAnimationProp;
	SerializedProperty hoverKeyProp;
	SerializedProperty clickKeyProp;
	SerializedProperty normalKeyProp;
	SerializedProperty selectedKeyProp;
	SerializedProperty disabledKeyProp;

	private enum ExtendedTransition
	{
		None = 0,
		ColorTint = 1,
		SpriteSwap = 2,
		Animation = 3,
		ThemeAnimation = 4
	}

	protected override void OnEnable()
	{
		base.OnEnable();

		// Find Selectable properties
		m_InteractableProperty = serializedObject.FindProperty("m_Interactable");
		m_TargetGraphicProperty = serializedObject.FindProperty("m_TargetGraphic");
		m_TransitionProperty = serializedObject.FindProperty("m_Transition");
		m_ColorBlockProperty = serializedObject.FindProperty("m_Colors");
		m_SpriteStateProperty = serializedObject.FindProperty("m_SpriteState");
		m_AnimationTriggersProperty = serializedObject.FindProperty("m_AnimationTriggers");
		m_NavigationProperty = serializedObject.FindProperty("m_Navigation");

		// Find Toggle properties
		m_IsOnProperty = serializedObject.FindProperty("m_IsOn");
		m_ToggleTransitionProperty = serializedObject.FindProperty("toggleTransition");
		m_GraphicProperty = serializedObject.FindProperty("graphic");
		m_GroupProperty = serializedObject.FindProperty("m_Group");
		m_OnValueChangedProperty = serializedObject.FindProperty("onValueChanged");

		// Find ThemeToggleAnimation properties
		_useThemeAnimationProp = serializedObject.FindProperty("_useThemeAnimation");
		hoverKeyProp = serializedObject.FindProperty("hoverKey");
		clickKeyProp = serializedObject.FindProperty("clickKey");
		normalKeyProp = serializedObject.FindProperty("normalKey");
		selectedKeyProp = serializedObject.FindProperty("selectedKey");
		disabledKeyProp = serializedObject.FindProperty("disabledKey");
	}

	public override void OnInspectorGUI()
	{
		// Do NOT call base.OnInspectorGUI()

		serializedObject.Update();

		// 1. Draw Interactable & Target Graphic
		EditorGUILayout.PropertyField(m_InteractableProperty);
		EditorGUILayout.PropertyField(m_TargetGraphicProperty);

		// 2. Draw Custom Transition Dropdown
		ExtendedTransition currentTransition = GetCurrentTransition();
		ExtendedTransition newTransition = (ExtendedTransition)EditorGUILayout.EnumPopup("Transition", currentTransition);

		if (newTransition != currentTransition)
		{
			SetTransition(newTransition);
		}

		// 3. Draw Transition Specific Fields
		EditorGUI.indentLevel++;
		switch (newTransition)
		{
			case ExtendedTransition.ColorTint:
				EditorGUILayout.PropertyField(m_ColorBlockProperty);
				break;
			case ExtendedTransition.SpriteSwap:
				EditorGUILayout.PropertyField(m_SpriteStateProperty);
				break;
			case ExtendedTransition.Animation:
				EditorGUILayout.PropertyField(m_AnimationTriggersProperty);
				break;
			case ExtendedTransition.ThemeAnimation:
				DrawThemeAnimationSettings();
				break;
		}
		EditorGUI.indentLevel--;

		EditorGUILayout.Space();

		// 4. Draw Navigation
		EditorGUILayout.PropertyField(m_NavigationProperty);

		EditorGUILayout.Space();

		// 5. Draw Toggle Specifics
		EditorGUILayout.PropertyField(m_IsOnProperty);
		EditorGUILayout.PropertyField(m_ToggleTransitionProperty);
		EditorGUILayout.PropertyField(m_GraphicProperty);
		EditorGUILayout.PropertyField(m_GroupProperty);

		EditorGUILayout.Space();

		// 6. Draw OnValueChanged
		EditorGUILayout.PropertyField(m_OnValueChangedProperty);

		serializedObject.ApplyModifiedProperties();
	}

	private ExtendedTransition GetCurrentTransition()
	{
		if (_useThemeAnimationProp.boolValue)
		{
			return ExtendedTransition.ThemeAnimation;
		}

		Selectable.Transition nativeTransition = (Selectable.Transition)m_TransitionProperty.enumValueIndex;
		return (ExtendedTransition)nativeTransition;
	}

	private void SetTransition(ExtendedTransition transition)
	{
		if (transition == ExtendedTransition.ThemeAnimation)
		{
			m_TransitionProperty.enumValueIndex = (int)Selectable.Transition.None;
			_useThemeAnimationProp.boolValue = true;
		}
		else
		{
			m_TransitionProperty.enumValueIndex = (int)transition;
			_useThemeAnimationProp.boolValue = false;
		}
	}

	private void DrawThemeAnimationSettings()
	{
		// Find Theme Data
		ThemeData theme = null;

		// 1. Try Scene Manager
		var manager = FindFirstObjectByType<ThemeManager>();
		if (manager != null)
		{
			theme = manager.CurrentTheme;
		}

		// 2. Fallback: Try AssetDatabase (Editor Only)
		if (theme == null)
		{
			string[] guids = AssetDatabase.FindAssets("t:ThemeData");
			if (guids.Length > 0)
			{
				string path = AssetDatabase.GUIDToAssetPath(guids[0]);
				theme = AssetDatabase.LoadAssetAtPath<ThemeData>(path);
			}
		}

		// Draw Fields with Dropdowns if theme exists
		List<string> animOptions = theme?.Animations.Select(x => x.name).ToList();

		DrawDropdown(hoverKeyProp, "Hover Animation", animOptions);
		DrawDropdown(clickKeyProp, "Click Animation", animOptions);
		DrawDropdown(selectedKeyProp, "Selected Animation", animOptions);
		DrawDropdown(disabledKeyProp, "Disabled Animation", animOptions);
		DrawDropdown(normalKeyProp, "Normal Animation", animOptions);

		if (theme == null)
		{
			EditorGUILayout.HelpBox("No ThemeData found in Project or Scene. Please create a ThemeData asset.", MessageType.Warning);
			if (GUILayout.Button("Create Theme Data"))
			{
				ProjectWindowUtil.CreateAsset(ScriptableObject.CreateInstance<ThemeData>(), "NewThemeData.asset");
			}
		}
	}

	private void DrawDropdown(SerializedProperty property, string label, List<string> options)
	{
		if (options == null) options = new List<string>();

		int currentIndex = options.IndexOf(property.stringValue);

		// Add "None" option
		var displayOptions = new List<string> { "None" };
		displayOptions.AddRange(options);

		// Show Popup
		int selected = EditorGUILayout.Popup(label, currentIndex + 1, displayOptions.ToArray());

		if (selected != currentIndex + 1)
		{
			if (selected == 0)
			{
				property.stringValue = ""; // Set to None
			}
			else
			{
				property.stringValue = options[selected - 1];
			}
		}
	}
}
