#if UNITY_EDITOR
using UnityEngine;
using UnityEditor;

[CustomPropertyDrawer(typeof(ThemeData.ColorDef))]
public class ColorDefDrawer : PropertyDrawer
{
	public override void OnGUI(Rect position, SerializedProperty property, GUIContent label)
	{
		EditorGUI.BeginProperty(position, label, property);

		var nameProp = property.FindPropertyRelative("name");
		var valueProp = property.FindPropertyRelative("value");

		float nameWidth = position.width * 0.4f;
		float valueWidth = position.width * 0.6f - 5f;

		Rect nameRect = new Rect(position.x, position.y, nameWidth, position.height);
		Rect valueRect = new Rect(position.x + nameWidth + 5f, position.y, valueWidth, position.height);

		EditorGUI.PropertyField(nameRect, nameProp, GUIContent.none);
		EditorGUI.PropertyField(valueRect, valueProp, GUIContent.none);

		EditorGUI.EndProperty();
	}
}

[CustomPropertyDrawer(typeof(ThemeData.FloatDef))]
public class FloatDefDrawer : PropertyDrawer
{
	public override void OnGUI(Rect position, SerializedProperty property, GUIContent label)
	{
		EditorGUI.BeginProperty(position, label, property);

		var nameProp = property.FindPropertyRelative("name");
		var valueProp = property.FindPropertyRelative("value");

		float nameWidth = position.width * 0.4f;
		float valueWidth = position.width * 0.6f - 5f;

		Rect nameRect = new Rect(position.x, position.y, nameWidth, position.height);
		Rect valueRect = new Rect(position.x + nameWidth + 5f, position.y, valueWidth, position.height);

		EditorGUI.PropertyField(nameRect, nameProp, GUIContent.none);
		EditorGUI.PropertyField(valueRect, valueProp, GUIContent.none);

		EditorGUI.EndProperty();
	}
}

[CustomPropertyDrawer(typeof(ThemeData.SpriteDef))]
public class SpriteDefDrawer : PropertyDrawer
{
	public override void OnGUI(Rect position, SerializedProperty property, GUIContent label)
	{
		EditorGUI.BeginProperty(position, label, property);
		var nameProp = property.FindPropertyRelative("name");
		var valueProp = property.FindPropertyRelative("value");
		float nameWidth = position.width * 0.4f;
		float valueWidth = position.width * 0.6f - 5f;
		Rect nameRect = new Rect(position.x, position.y, nameWidth, position.height);
		Rect valueRect = new Rect(position.x + nameWidth + 5f, position.y, valueWidth, position.height);
		EditorGUI.PropertyField(nameRect, nameProp, GUIContent.none);
		EditorGUI.PropertyField(valueRect, valueProp, GUIContent.none);
		EditorGUI.EndProperty();
	}
}

[CustomPropertyDrawer(typeof(ThemeData.FontDef))]
public class FontDefDrawer : PropertyDrawer
{
	public override void OnGUI(Rect position, SerializedProperty property, GUIContent label)
	{
		EditorGUI.BeginProperty(position, label, property);
		var nameProp = property.FindPropertyRelative("name");
		var valueProp = property.FindPropertyRelative("value");
		float nameWidth = position.width * 0.4f;
		float valueWidth = position.width * 0.6f - 5f;
		Rect nameRect = new Rect(position.x, position.y, nameWidth, position.height);
		Rect valueRect = new Rect(position.x + nameWidth + 5f, position.y, valueWidth, position.height);
		EditorGUI.PropertyField(nameRect, nameProp, GUIContent.none);
		EditorGUI.PropertyField(valueRect, valueProp, GUIContent.none);
		EditorGUI.EndProperty();
	}
}

[CustomPropertyDrawer(typeof(ThemeData.AnimationDef))]
public class AnimationDefDrawer : PropertyDrawer
{
	public override float GetPropertyHeight(SerializedProperty property, GUIContent label)
	{
		// Header (1 line) + Steps list (if expanded)
		// We add a small padding (4f) for visual separation
		return property.isExpanded
			? EditorGUIUtility.singleLineHeight + EditorGUI.GetPropertyHeight(property.FindPropertyRelative("steps")) + 4f
			: EditorGUIUtility.singleLineHeight;
	}

	public override void OnGUI(Rect position, SerializedProperty property, GUIContent label)
	{
		EditorGUI.BeginProperty(position, label, property);

		var nameProp = property.FindPropertyRelative("name");
		var stepsProp = property.FindPropertyRelative("steps");

		// Draw Foldout Arrow and Name Field on the same line
		Rect headerRect = new Rect(position.x, position.y, position.width, EditorGUIUtility.singleLineHeight);
		Rect foldoutRect = new Rect(position.x, position.y, 15f, EditorGUIUtility.singleLineHeight);
		// Name field takes the rest of the width
		Rect nameRect = new Rect(position.x + 15f, position.y, position.width - 15f, EditorGUIUtility.singleLineHeight);

		// Draw foldout (arrow only)
		property.isExpanded = EditorGUI.Foldout(foldoutRect, property.isExpanded, GUIContent.none, true);

		// Draw the name field directly in the header (no label)
		EditorGUI.PropertyField(nameRect, nameProp, GUIContent.none);

		if (property.isExpanded)
		{
			EditorGUI.indentLevel++;
			// Draw Steps list immediately below
			Rect stepsRect = new Rect(position.x, position.y + EditorGUIUtility.singleLineHeight + 2, position.width, EditorGUI.GetPropertyHeight(stepsProp));
			EditorGUI.PropertyField(stepsRect, stepsProp, true);
			EditorGUI.indentLevel--;
		}

		EditorGUI.EndProperty();
	}
}

[CustomPropertyDrawer(typeof(ThemeData.AnimationStep))]
public class AnimationStepDrawer : PropertyDrawer
{
	public override void OnGUI(Rect position, SerializedProperty property, GUIContent label)
	{
		EditorGUI.BeginProperty(position, label, property);

		var typeProp = property.FindPropertyRelative("type");
		var targetProp = property.FindPropertyRelative("targetValue");
		var durationProp = property.FindPropertyRelative("duration");
		var easeProp = property.FindPropertyRelative("ease");
		var joinProp = property.FindPropertyRelative("isJoin");

		// Layout: [Type (20%)] [Target (15%)] [Dur (15%)] [Ease (20%)] [Join (10%)]
		float w = position.width;
		float space = 2f;
		float typeW = w * 0.25f;
		float targetW = w * 0.15f;
		float durW = w * 0.15f;
		float easeW = w * 0.25f;
		float joinW = w * 0.15f; // Remaining

		float x = position.x;

		Rect typeRect = new Rect(x, position.y, typeW - space, position.height);
		x += typeW;
		Rect targetRect = new Rect(x, position.y, targetW - space, position.height);
		x += targetW;
		Rect durRect = new Rect(x, position.y, durW - space, position.height);
		x += durW;
		Rect easeRect = new Rect(x, position.y, easeW - space, position.height);
		x += easeW;
		Rect joinRect = new Rect(x, position.y, joinW, position.height);

		// Draw fields without labels for compactness
		EditorGUI.PropertyField(typeRect, typeProp, GUIContent.none);

		// Add simple labels or tooltips if needed, but for compactness just values
		// For float fields, maybe show a tiny label? No, user wants single line.

		EditorGUIUtility.labelWidth = 10f; // Tiny label width for icons if needed

		EditorGUI.PropertyField(targetRect, targetProp, GUIContent.none);
		EditorGUI.PropertyField(durRect, durationProp, GUIContent.none);
		EditorGUI.PropertyField(easeRect, easeProp, GUIContent.none);

		// Custom toggle for Join
		joinProp.boolValue = EditorGUI.ToggleLeft(joinRect, "Join", joinProp.boolValue);

		EditorGUI.EndProperty();
	}
}
#endif
