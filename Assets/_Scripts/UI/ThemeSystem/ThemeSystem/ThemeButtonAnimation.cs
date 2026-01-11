using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using DG.Tweening;
using System.Collections.Generic;

public class ThemeButtonAnimation : Button
{
	[SerializeField] private bool _useThemeAnimation = true;

	public string hoverKey = "Btn_Hover";
	public string clickKey = "Btn_Click";
	public string normalKey = "Btn_Normal";
	public string selectedKey = "Btn_Selected";
	public string disabledKey = "Btn_Disabled";

	private RectTransform _rectTransform;
	private Image _targetImage;
	private CanvasGroup _canvasGroup;
	private UIThemeBinder _binder;
	private Bloom _bloom;

	private Sequence _currentSequence;
	private bool _isLockedByClick;
	private string _pendingKey; // 클릭 중 들어온 다음 애니메이션 키

	private HashSet<ThemeData.AnimationType> _modifiedProperties = new HashSet<ThemeData.AnimationType>();
	private Color _originalColor;

	// Property to toggle Theme Animation (used by Editor)
	public bool UseThemeAnimation
	{
		get => _useThemeAnimation;
		set => _useThemeAnimation = value;
	}

	protected override void Awake()
	{
		base.Awake();
		_rectTransform = GetComponent<RectTransform>();
		_targetImage = GetComponent<Image>();
		_canvasGroup = GetComponent<CanvasGroup>();
		_binder = GetComponent<UIThemeBinder>();
		_bloom = GetComponent<Bloom>();

		if (_targetImage != null) _originalColor = _targetImage.color;
	}

	protected override void OnDisable()
	{
		base.OnDisable();
		_currentSequence?.Kill();
		_isLockedByClick = false;
		_pendingKey = null;

		// Reset to normal state on disable
		if (_rectTransform != null) _rectTransform.localScale = Vector3.one;
		if (_canvasGroup != null) _canvasGroup.alpha = 1f;
		if (_targetImage != null && _binder != null) _binder.ApplyTheme();

		_modifiedProperties.Clear();
	}

	protected override void DoStateTransition(SelectionState state, bool instant)
	{
		// 1. Always call base to handle standard transitions (ColorTint, SpriteSwap, etc.)
		// If _useThemeAnimation is true, the Editor ensures base.transition is None, so base does nothing.
		base.DoStateTransition(state, instant);

		if (!gameObject.activeInHierarchy) return;

		// 2. If Theme Animation is enabled, run our logic
		if (_useThemeAnimation)
		{
			string targetKey = normalKey;
			switch (state)
			{
				case SelectionState.Normal: targetKey = normalKey; break;
				case SelectionState.Highlighted: targetKey = hoverKey; break;
				case SelectionState.Pressed: targetKey = clickKey; break;
				case SelectionState.Selected: targetKey = selectedKey; break;
				case SelectionState.Disabled: targetKey = disabledKey; break;
			}
			PlayAnimation(targetKey);
		}
	}

	private void PlayAnimation(string key)
	{
		if (string.IsNullOrEmpty(key)) return;
		if (ThemeManager.Instance == null) return;

		var theme = ThemeManager.Instance.CurrentTheme;
		if (theme == null) return;

		// 1. Handle Click Locking
		if (_isLockedByClick)
		{
			_pendingKey = key;
			// Fast-forward current sequence to finish quickly
			if (_currentSequence != null && _currentSequence.IsPlaying())
			{
				_currentSequence.timeScale = 3f; // Speed up to finish
			}
			return;
		}

		if (key == clickKey)
		{
			_isLockedByClick = true;
			_pendingKey = null;
		}

		// 2. Build Sequence
		Sequence nextSequence = DOTween.Sequence().SetUpdate(true);

		// 3. Reset Logic (Only when going to Normal)
		if (key == normalKey)
		{
			float resetDuration = 0.05f;
			foreach (var type in _modifiedProperties)
			{
				Tween tween = null;
				switch (type)
				{
					case ThemeData.AnimationType.Scale:
						if (_rectTransform != null)
							tween = _rectTransform.DOScale(1f, resetDuration).SetEase(Ease.OutQuad);
						break;
					case ThemeData.AnimationType.Fade:
						if (_canvasGroup != null)
							tween = _canvasGroup.DOFade(1f, resetDuration).SetEase(Ease.Linear);
						break;
					case ThemeData.AnimationType.Intensity:
						if (_targetImage != null)
						{
							Color baseColor = GetBaseColor(theme);
							tween = _targetImage.DOColor(baseColor, resetDuration).SetEase(Ease.Linear);
						}
						break;
					case ThemeData.AnimationType.Bloom:
						if (_bloom != null)
						{
							tween = DOTween.To(() => _bloom.Intensity, x => _bloom.Intensity = x, 0f, resetDuration).SetEase(Ease.Linear);
						}
						break;
				}
				if (tween != null) nextSequence.Insert(0f, tween);
			}
			_modifiedProperties.Clear();
		}

		// 4. Apply New Animation Steps
		var animDef = theme.GetAnimation(key);
		if (animDef != null)
		{
			bool isFirstStep = true;
			foreach (var step in animDef.steps)
			{
				_modifiedProperties.Add(step.type);
				ApplyStep(step, theme, nextSequence, isFirstStep);
				isFirstStep = false;
			}
		}

		// 5. Execute Sequence
		_currentSequence?.Kill();
		_currentSequence = nextSequence;

		if (key == clickKey)
		{
			_currentSequence.OnComplete(() =>
			{
				_isLockedByClick = false;
				if (!string.IsNullOrEmpty(_pendingKey))
				{
					PlayAnimation(_pendingKey);
				}
			});
		}

		_currentSequence.Play();
	}

	private void ApplyStep(ThemeData.AnimationStep step, ThemeData theme, Sequence targetSequence, bool isFirstStep)
	{
		Tween tween = null;

		switch (step.type)
		{
			case ThemeData.AnimationType.Scale:
				if (_rectTransform != null)
					tween = _rectTransform.DOScale(step.targetValue, step.duration).SetEase(step.ease);
				break;
			case ThemeData.AnimationType.Fade:
				if (_canvasGroup == null) _canvasGroup = gameObject.AddComponent<CanvasGroup>();
				tween = _canvasGroup.DOFade(step.targetValue, step.duration).SetEase(step.ease);
				break;
			case ThemeData.AnimationType.Intensity:
				if (_targetImage != null)
				{
					Color baseColor = GetBaseColor(theme);
					Color targetColor = new Color(
						baseColor.r * step.targetValue,
						baseColor.g * step.targetValue,
						baseColor.b * step.targetValue,
						baseColor.a
					);
					tween = _targetImage.DOColor(targetColor, step.duration).SetEase(step.ease);
				}
				break;
			case ThemeData.AnimationType.Bloom:
				if (_bloom == null) _bloom = gameObject.AddComponent<Bloom>();
				tween = DOTween.To(() => _bloom.Intensity, x => _bloom.Intensity = x, step.targetValue, step.duration).SetEase(step.ease);
				break;
		}

		if (tween != null)
		{
			if (step.isJoin) targetSequence.Join(tween);
			else if (isFirstStep) targetSequence.Insert(0f, tween);
			else targetSequence.Append(tween);
		}
	}

	private Color GetBaseColor(ThemeData theme)
	{
		if (_binder != null && !string.IsNullOrEmpty(_binder.colorKey))
		{
			return theme.GetColor(_binder.colorKey);
		}
		return _originalColor;
	}
}
