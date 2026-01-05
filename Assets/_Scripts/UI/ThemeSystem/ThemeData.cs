using UnityEngine;
using TMPro;
using System.Collections.Generic;
using System.Linq;
using DG.Tweening; // Requires DOTween

[CreateAssetMenu(fileName = "NewThemeData", menuName = "UI/Theme Data")]
public class ThemeData : ScriptableObject
{
	[System.Serializable]
	public class ColorDef
	{
		public string name;
		public Color value = Color.white;
	}

	[System.Serializable]
	public class SpriteDef
	{
		public string name;
		public Sprite value;
	}

	[System.Serializable]
	public class FontDef
	{
		public string name;
		public TMP_FontAsset value;
	}

	[System.Serializable]
	public class FloatDef
	{
		public string name;
		public float value;
	}

	[System.Serializable]
	public enum AnimationType
	{
		Scale,
		Fade,
		Intensity, // Color Brightness (Image.color)
		Bloom	 // Bloom Component Intensity
	}

	[System.Serializable]
	public class AnimationStep
	{
		public AnimationType type;
		public float targetValue = 1.0f;
		public float duration = 0.2f;
		public Ease ease = Ease.OutQuad;
		[Tooltip("If true, this step runs in parallel with the previous one (Join). If false, it runs after (Append).")]
		public bool isJoin = false;
	}

	[System.Serializable]
	public class AnimationDef
	{
		public string name;
		public List<AnimationStep> steps = new List<AnimationStep>();
	}

	[Header("Definitions")]
	public List<ColorDef> Colors = new List<ColorDef>
	{
		new ColorDef { name = "Window_Overlay", value = new Color(0, 0, 0, 0.5f) },
		new ColorDef { name = "Section_Overlay", value = new Color(0, 0, 0, 0.3f) },
		new ColorDef { name = "Elevation_Overlay", value = new Color(1, 1, 1, 0.1f) },
		new ColorDef { name = "Accent_Primary", value = new Color(1f, 0.6f, 0f, 1f) },
		new ColorDef { name = "Accent_Secondary", value = new Color(0f, 0.7f, 0.8f, 1f) },
		new ColorDef { name = "Text_Main", value = Color.white },
		new ColorDef { name = "Text_Sub", value = new Color(1, 1, 1, 0.7f) },
		new ColorDef { name = "State_Disabled", value = new Color(0.5f, 0.5f, 0.5f, 0.5f) }
	};

	public List<SpriteDef> Sprites = new List<SpriteDef>
	{
		new SpriteDef { name = "Frame_Round_L", value = null },
		new SpriteDef { name = "Frame_Round_S", value = null },
		new SpriteDef { name = "Frame_Sharp", value = null },
		new SpriteDef { name = "Icon_Circle", value = null }
	};

	public List<FontDef> Fonts = new List<FontDef>
	{
		new FontDef { name = "Font_Main", value = null }
	};

	public List<FloatDef> Floats = new List<FloatDef>
	{
		new FloatDef { name = "Hover_Brightness", value = 0.2f },
		new FloatDef { name = "Size_Header", value = 32f },
		new FloatDef { name = "Size_Body", value = 18f },
		new FloatDef { name = "Size_Caption", value = 14f }
	};

	public List<AnimationDef> Animations = new List<AnimationDef>
	{
		// Hover: Scale Up + Brightness Up (Join)
		new AnimationDef
		{
			name = "Btn_Hover",
			steps = new List<AnimationStep>
			{
				new AnimationStep { type = AnimationType.Scale, targetValue = 1.1f, duration = 0.2f, ease = Ease.OutBack, isJoin = false },
				new AnimationStep { type = AnimationType.Intensity, targetValue = 1.2f, duration = 0.2f, ease = Ease.Linear, isJoin = true } // Color Brightness
			}
		},
		// Click: Scale Down -> Scale Normal (Append)
		new AnimationDef
		{
			name = "Btn_Click",
			steps = new List<AnimationStep>
			{
				new AnimationStep { type = AnimationType.Scale, targetValue = 0.95f, duration = 0.1f, ease = Ease.OutQuad, isJoin = false },
				new AnimationStep { type = AnimationType.Scale, targetValue = 1.0f, duration = 0.1f, ease = Ease.OutQuad, isJoin = false }
			}
		},
		// Selected: Scale Up slightly + Bloom (Append)
		new AnimationDef
		{
			name = "Btn_Selected",
			steps = new List<AnimationStep>
			{
				new AnimationStep { type = AnimationType.Scale, targetValue = 1.1f, duration = 0.2f, ease = Ease.OutQuad, isJoin = false },
				new AnimationStep { type = AnimationType.Bloom, targetValue = 1.5f, duration = 0.2f, ease = Ease.OutQuad, isJoin = true } // Bloom Effect
			}
		},
		// Disabled: Fade Out & Darken (Join)
		new AnimationDef
		{
			name = "Btn_Disabled",
			steps = new List<AnimationStep>
			{
				new AnimationStep { type = AnimationType.Fade, targetValue = 0.5f, duration = 0.2f, ease = Ease.Linear, isJoin = false },
				new AnimationStep { type = AnimationType.Intensity, targetValue = 0.5f, duration = 0.2f, ease = Ease.Linear, isJoin = true } // Darken Color
			}
		},
		// Normal: Reset Scale, Intensity & Bloom
		new AnimationDef
		{
			name = "Btn_Normal",
			steps = new List<AnimationStep>
			{
				new AnimationStep { type = AnimationType.Scale, targetValue = 1.0f, duration = 0.2f, ease = Ease.OutQuad, isJoin = false },
				new AnimationStep { type = AnimationType.Intensity, targetValue = 1.0f, duration = 0.2f, ease = Ease.Linear, isJoin = true }, // Reset Color
				new AnimationStep { type = AnimationType.Fade, targetValue = 1.0f, duration = 0.2f, ease = Ease.Linear, isJoin = true }
			}
		}
	};

	// --- Helper Methods ---

	public Color GetColor(string key)
	{
		if (string.IsNullOrEmpty(key)) return Color.white;
		var def = Colors.FirstOrDefault(x => x.name == key);
		return def != null ? def.value : Color.white; // Default fallback
	}

	public Sprite GetSprite(string key)
	{
		if (string.IsNullOrEmpty(key)) return null;
		var def = Sprites.FirstOrDefault(x => x.name == key);
		return def != null ? def.value : null;
	}

	public TMP_FontAsset GetFont(string key)
	{
		if (string.IsNullOrEmpty(key)) return null;
		var def = Fonts.FirstOrDefault(x => x.name == key);
		return def != null ? def.value : null;
	}

	public float GetFloat(string key, float defaultValue = 0f)
	{
		if (string.IsNullOrEmpty(key)) return defaultValue;
		var def = Floats.FirstOrDefault(x => x.name == key);
		return def != null ? def.value : defaultValue;
	}

	public AnimationDef GetAnimation(string key)
	{
		if (string.IsNullOrEmpty(key)) return null;
		return Animations.FirstOrDefault(x => x.name == key);
	}

	// --- Editor Helper: Reset to Standard Defaults ---
	[ContextMenu("Reset to Standard Defaults")]
	public void ResetToDefaults()
	{
		Colors = new List<ColorDef>
		{
			new ColorDef { name = "Default_Light", value = new Color(0.95f, 0.95f, 0.95f, 1f) },
			new ColorDef { name = "Default_Basic", value = new Color(0.2f, 0.2f, 0.2f, 1f) },
			new ColorDef { name = "Default_Dark", value = new Color(0.1f, 0.1f, 0.1f, 1f) },
			new ColorDef { name = "Window_Overlay", value = new Color(0, 0, 0, 0.5f) },
			new ColorDef { name = "Section_Overlay", value = new Color(0, 0, 0, 0.3f) },
			new ColorDef { name = "Elevation_Overlay", value = new Color(1, 1, 1, 0.1f) },
			new ColorDef { name = "Accent_Primary", value = new Color(1f, 0.6f, 0f, 1f) },
			new ColorDef { name = "Accent_Secondary", value = new Color(0f, 0.7f, 0.8f, 1f) },
			new ColorDef { name = "Text_Main", value = Color.white },
			new ColorDef { name = "Text_Sub", value = new Color(1, 1, 1, 0.7f) },
			new ColorDef { name = "State_Disabled", value = new Color(0.5f, 0.5f, 0.5f, 0.5f) }
		};

		Sprites = new List<SpriteDef>
		{
			new SpriteDef { name = "Default_Frame", value = null },
			new SpriteDef { name = "Frame_Round_L", value = null },
			new SpriteDef { name = "Frame_Round_S", value = null },
			new SpriteDef { name = "Frame_Sharp", value = null },
			new SpriteDef { name = "Icon_Circle", value = null }
		};

		Floats = new List<FloatDef>
		{
			new FloatDef { name = "Default_Size", value = 24f },
			new FloatDef { name = "Hover_Brightness", value = 0.2f },
			new FloatDef { name = "Size_Header", value = 32f },
			new FloatDef { name = "Size_Body", value = 18f },
			new FloatDef { name = "Size_Caption", value = 14f }
		};

		Fonts = new List<FontDef>
		{
			new FontDef { name = "Default_Font", value = null },
			new FontDef { name = "Font_Main", value = null }
		};

		Animations = new List<AnimationDef>
		{
			// Hover: Scale Up + Brightness Up (Join)
			new AnimationDef
			{
				name = "Btn_Hover",
				steps = new List<AnimationStep>
				{
					new AnimationStep { type = AnimationType.Scale, targetValue = 1.1f, duration = 0.2f, ease = Ease.OutBack, isJoin = false },
					new AnimationStep { type = AnimationType.Intensity, targetValue = 1.2f, duration = 0.2f, ease = Ease.Linear, isJoin = true }
				}
			},
			// Click: Scale Down -> Scale Normal (Append)
			new AnimationDef
			{
				name = "Btn_Click",
				steps = new List<AnimationStep>
				{
					new AnimationStep { type = AnimationType.Scale, targetValue = 0.95f, duration = 0.1f, ease = Ease.OutQuad, isJoin = false },
					new AnimationStep { type = AnimationType.Scale, targetValue = 1.0f, duration = 0.1f, ease = Ease.OutQuad, isJoin = false }
				}
			},
			// Selected: Scale Up slightly (Append)
			new AnimationDef
			{
				name = "Btn_Selected",
				steps = new List<AnimationStep>
				{
					new AnimationStep { type = AnimationType.Scale, targetValue = 1.1f, duration = 0.2f, ease = Ease.OutQuad, isJoin = false },
					new AnimationStep { type = AnimationType.Intensity, targetValue = 1.5f, duration = 0.2f, ease = Ease.OutQuad, isJoin = true }
				}
			},
			// Disabled: Fade Out & Darken (Join)
			new AnimationDef
			{
				name = "Btn_Disabled",
				steps = new List<AnimationStep>
				{
					new AnimationStep { type = AnimationType.Fade, targetValue = 0.5f, duration = 0.2f, ease = Ease.Linear, isJoin = false },
					new AnimationStep { type = AnimationType.Intensity, targetValue = 0.5f, duration = 0.2f, ease = Ease.Linear, isJoin = true }
				}
			},
			// Normal: Reset Scale & Intensity
			new AnimationDef
			{
				name = "Btn_Normal",
				steps = new List<AnimationStep>
				{
					new AnimationStep { type = AnimationType.Scale, targetValue = 1.0f, duration = 0.2f, ease = Ease.OutQuad, isJoin = false },
					new AnimationStep { type = AnimationType.Intensity, targetValue = 0.0f, duration = 0.2f, ease = Ease.Linear, isJoin = true },
					new AnimationStep { type = AnimationType.Fade, targetValue = 1.0f, duration = 0.2f, ease = Ease.Linear, isJoin = true }
				}
			}
		};
	}

	private void Reset()
	{
		ResetToDefaults();
	}
}
