using UnityEngine;
using System;

public class ThemeManager : Singleton<ThemeManager>
{
	[SerializeField] private ThemeData _currentTheme;
	public ThemeData CurrentTheme
	{
		get => _currentTheme;
		set
		{
			if (_currentTheme != value)
			{
				_currentTheme = value;
				OnThemeChanged?.Invoke();
			}
		}
	}

	public event Action OnThemeChanged;

	public void Initialize()
	{
		// Initialization logic if needed
	}

	// Editor support to refresh UI when theme is modified in Inspector
#if UNITY_EDITOR
	private void OnValidate()
	{
		if (_currentTheme != null)
		{
			// Delay invoke to avoid editor errors during serialization
			UnityEditor.EditorApplication.delayCall += () => OnThemeChanged?.Invoke();
		}
	}
#endif
}
