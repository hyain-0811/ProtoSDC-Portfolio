using UnityEngine;
using UnityEngine.UI;
using TMPro;

[ExecuteAlways]
public class UIThemeBinder : MonoBehaviour
{
	// Removed [Header] as per request
	public string colorKey;
	public string spriteKey;
	public string fontKey;
	public string fontSizeKey;

	[Header("Options")]
	public bool useHoverEffect = false;

	private Image _targetImage;
	private TextMeshProUGUI _targetText;

	private void OnEnable()
	{
		_targetImage = GetComponent<Image>();
		_targetText = GetComponent<TextMeshProUGUI>();

		if (Application.isPlaying)
		{
			ThemeManager.Instance.OnThemeChanged += ApplyTheme;
		}

		ApplyTheme();
	}

	private void OnDisable()
	{
		if (Application.isPlaying && ThemeManager.Instance != null)
		{
			ThemeManager.Instance.OnThemeChanged -= ApplyTheme;
		}
	}

	public void ApplyTheme()
	{
		ThemeData theme = null;

		if (Application.isPlaying)
		{
			if (ThemeManager.Instance != null)
				theme = ThemeManager.Instance.CurrentTheme;
		}
		else
		{
			var manager = FindFirstObjectByType<ThemeManager>();
			if (manager != null)
			{
				theme = manager.CurrentTheme;
			}
#if UNITY_EDITOR
			// Fallback: Try finding ThemeData in project if no manager in scene
			if (theme == null)
			{
				string[] guids = UnityEditor.AssetDatabase.FindAssets("t:ThemeData");
				if (guids.Length > 0)
				{
					string path = UnityEditor.AssetDatabase.GUIDToAssetPath(guids[0]);
					theme = UnityEditor.AssetDatabase.LoadAssetAtPath<ThemeData>(path);
				}
			}
#endif
		}

		if (theme == null) return;

		// 1. Apply Color
		if (!string.IsNullOrEmpty(colorKey))
		{
			Color color = theme.GetColor(colorKey);
			if (_targetImage != null) _targetImage.color = color;
			if (_targetText != null) _targetText.color = color;
		}

		// 2. Apply Sprite
		if (!string.IsNullOrEmpty(spriteKey) && _targetImage != null)
		{
			Sprite sprite = theme.GetSprite(spriteKey);
			if (sprite != null) _targetImage.sprite = sprite;
		}

		// 3. Apply Font & Size
		if (_targetText != null)
		{
			if (!string.IsNullOrEmpty(fontKey))
			{
				var font = theme.GetFont(fontKey);
				if (font != null) _targetText.font = font;
			}

			if (!string.IsNullOrEmpty(fontSizeKey))
			{
				float size = theme.GetFloat(fontSizeKey, -1f);
				if (size > 0) _targetText.fontSize = size;
			}
		}
	}

	public void OnPointerEnter()
	{
		if (!useHoverEffect || !Application.isPlaying) return;

		ThemeData theme = ThemeManager.Instance.CurrentTheme;
		if (theme == null) return;

		if (_targetImage != null)
		{
			float brightness = theme.GetFloat("Hover_Brightness", 0.2f);
			Color baseColor = _targetImage.color;
			_targetImage.color = baseColor + new Color(brightness, brightness, brightness, 0);
		}
	}

	public void OnPointerExit()
	{
		if (!useHoverEffect || !Application.isPlaying) return;
		ApplyTheme();
	}

#if UNITY_EDITOR
	private void OnValidate()
	{
		UnityEditor.EditorApplication.delayCall += () =>
		{
			if (this != null) ApplyTheme();
		};
	}
#endif
}
