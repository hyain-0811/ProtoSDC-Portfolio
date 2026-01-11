using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using DG.Tweening;
using System.Collections.Generic;

public class ThemeSliderAnimation : Slider
{
	[SerializeField] private bool _useThemeAnimation = true;

	public string hoverKey = "Btn_Hover";
	public string clickKey = "Btn_Click"; // Usually Pressed
	public string normalKey = "Btn_Normal";
	public string selectedKey = "Btn_Selected";
	public string disabledKey = "Btn_Disabled";

	private RectTransform _rectTransform;
	private Image _targetImage; // Usually the Handle
	private CanvasGroup _canvasGroup;
	private UIThemeBinder _binder;
	private Bloom _bloom;

	private Sequence _currentSequence;
	private bool _isLockedByClick;
	private string _pendingKey;

	private HashSet<ThemeData.AnimationType> _modifiedProperties = new HashSet<ThemeData.AnimationType>();
	private Color _originalColor;

	public bool UseThemeAnimation
	{
		get => _useThemeAnimation;
		set => _useThemeAnimation = value;
	}

	protected override void Awake()
	{
		base.Awake();
		_rectTransform = GetComponent<RectTransform>();

		// For Slider, usually we want to animate the Handle or the whole slider?
		// Button animates itself (targetGraphic).
		// Slider has targetGraphic too (usually Handle).
		if (targetGraphic != null)
		{
			_targetImage = targetGraphic as Image;
			if (_targetImage != null) _originalColor = _targetImage.color;
		}

		_canvasGroup = GetComponent<CanvasGroup>();
		_binder = GetComponent<UIThemeBinder>(); // Binder on the root (optional)
		_bloom = GetComponent<Bloom>(); // Bloom on the root or handle? Usually root for whole glow.
	}

	protected override void OnDisable()
	{
		base.OnDisable();
		_currentSequence?.Kill();
		_isLockedByClick = false;
		_pendingKey = null;

		if (_rectTransform != null) _rectTransform.localScale = Vector3.one;
		if (_canvasGroup != null) _canvasGroup.alpha = 1f;

		// Re-apply theme if binder exists
		if (_targetImage != null)
		{
			// If targetImage has its own binder, let it handle.
			// But here we might have modified color directly.
			// Ideally we should rely on binder.
			var handleBinder = _targetImage.GetComponent<UIThemeBinder>();
			if (handleBinder != null) handleBinder.ApplyTheme();
			else if (_binder != null) _binder.ApplyTheme();
			else if (_targetImage != null) _targetImage.color = _originalColor;
		}

		_modifiedProperties.Clear();
	}

	protected override void DoStateTransition(SelectionState state, bool instant)
	{
		base.DoStateTransition(state, instant);

		if (!gameObject.activeInHierarchy) return;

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

		if (_isLockedByClick)
		{
			_pendingKey = key;
			if (_currentSequence != null && _currentSequence.IsPlaying())
			{
				_currentSequence.timeScale = 3f;
			}
			return;
		}

		if (key == clickKey)
		{
			_isLockedByClick = true;
			_pendingKey = null;
		}

		Sequence nextSequence = DOTween.Sequence().SetUpdate(true);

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
		// Try to get color from the target image's binder first
		if (_targetImage != null)
		{
			var handleBinder = _targetImage.GetComponent<UIThemeBinder>();
			if (handleBinder != null && !string.IsNullOrEmpty(handleBinder.colorKey))
			{
				return theme.GetColor(handleBinder.colorKey);
			}
		}

		if (_binder != null && !string.IsNullOrEmpty(_binder.colorKey))
		{
			return theme.GetColor(_binder.colorKey);
		}
		return _originalColor;
	}
}
