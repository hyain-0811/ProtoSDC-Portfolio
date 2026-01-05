using UnityEngine;
using DG.Tweening;
using System;

public class UIAnimator : MonoBehaviour
{
	public enum AnimationPreset
	{
		PanelIn, // 캔버스 그룹 알파 0초 0 -> 0.2초 1, 오브젝트 스케일 0초 1.2 -> 0.1초 1.2 -> 0.2초 1.03 -> 0.4초 1
		PanelOut, // 캔버스 그룹 알파 0초 1 -> 0.1초 0, 오브젝트 스케일 0초 1 -> 0.1초 0.85
		PopupIn, // 캔버스 그룹 알파 0초 0 -> 0.1초 1, 오브젝트 스케일 0초 0.5 -> 0.1초 0.95 -> 0.35초 1
		PopupOut // 캔버스 그룹 알파 0초 1 -> 0.1초 0, 오브젝트 스케일 0초 1 -> 0.15초 1.25
	}

	[Header("References")]
	[Tooltip("페이드 효과를 위해 CanvasGroup이 부착된 오브젝트입니다.")]
	public CanvasGroup targetCanvasGroup;
	[Tooltip("스케일 애니메이션을 적용할 트랜스폼입니다. 보통 UI의 루트 트랜스폼입니다.")]
	public Transform targetScaleTransform;

	[Header("Auto Play")]
	[Tooltip("이 UI 요소가 활성화될 때 애니메이션을 자동으로 재생할지 여부입니다.")]
	public bool playOnEnable;
	[Tooltip("자동 재생될 애니메이션 프리셋입니다.")]
	public AnimationPreset animationToPlayOnEnable;
	public Action onCompleteCallbackForOnEnable;
	public Action onCompleteCallbackForOnDisable;

	private Sequence currentSequence;

	private void Awake()
	{
		// 참조가 유효한지 확인
		if (targetCanvasGroup == null)
			Debug.LogError("UIAnimator: Target Canvas Group이 할당되지 않았습니다.", this);
		if (targetScaleTransform == null)
			Debug.LogError("UIAnimator: Target Scale Transform이 할당되지 않았습니다.", this);
	}

	private void OnEnable()
	{
		if (playOnEnable)
		{
			ResetInitialState(animationToPlayOnEnable);
			PlayAnimation(animationToPlayOnEnable, onCompleteCallbackForOnEnable);
		}
	}

	private void OnDisable()
	{
		// GameObject가 비활성화될 때 실행 중인 모든 트윈을 강제 종료하여 문제를 방지합니다.
		currentSequence?.Kill();
	}

	// 애니메이션을 시작하기 전 초기 상태를 설정합니다.
	private void ResetInitialState(AnimationPreset preset)
	{
		if (targetCanvasGroup == null || targetScaleTransform == null)
			return;

		switch (preset)
		{
			case AnimationPreset.PanelIn:
			case AnimationPreset.PopupIn:
				targetCanvasGroup.alpha = 0f;
				// In 애니메이션은 시작 시 interactable을 비활성화하고 완료 시 활성화합니다.
				targetCanvasGroup.blocksRaycasts = false;
				targetCanvasGroup.interactable = false;

				// Scale initial state
				if (preset == AnimationPreset.PanelIn)
					targetScaleTransform.localScale = new Vector3(1.2f, 1.2f, 1.2f); // PanelIn 시작 스케일
				else
					targetScaleTransform.localScale = new Vector3(0.5f, 0.5f, 0.5f); // PopupIn 시작 스케일
				break;

			case AnimationPreset.PanelOut:
			case AnimationPreset.PopupOut:
				targetCanvasGroup.alpha = 1f;
				// Out 애니메이션은 시작 시 interactable을 비활성화합니다.
				targetCanvasGroup.blocksRaycasts = false;
				targetCanvasGroup.interactable = false;

				// Scale initial state
				targetScaleTransform.localScale = Vector3.one; // Out 애니메이션은 항상 1에서 시작
				break;
		}
	}

	public void PlayAnimation(AnimationPreset preset, Action onCompleteCallback = null)
	{
		if (targetCanvasGroup == null || targetScaleTransform == null)
		{
			onCompleteCallback?.Invoke();
			return;
		}

		// 이전에 실행 중인 시퀀스가 있다면 중지합니다.
		currentSequence?.Kill();

		Sequence mainSequence = DOTween.Sequence().SetUpdate(true).SetAutoKill(false);

		// 상호작용 설정 (애니메이션 시작 시점)
		switch (preset)
		{
			case AnimationPreset.PanelIn:
				targetCanvasGroup.blocksRaycasts = false;
				targetCanvasGroup.interactable = false;
				mainSequence.Join(targetCanvasGroup.DOFade(1f, 0.2f));

				Sequence panelInScaleSequence = DOTween.Sequence();
				panelInScaleSequence.Append(targetScaleTransform.DOScale(1.03f, 0.1f));
				panelInScaleSequence.Append(targetScaleTransform.DOScale(1f, 0.2f));
				mainSequence.Join(panelInScaleSequence);
				mainSequence.OnComplete(() =>
				{
					targetCanvasGroup.blocksRaycasts = true;
					targetCanvasGroup.interactable = true;
					onCompleteCallback?.Invoke();
				});
				break;

			case AnimationPreset.PanelOut:
				targetCanvasGroup.blocksRaycasts = false;
				targetCanvasGroup.interactable = false;
				mainSequence.Join(targetCanvasGroup.DOFade(0f, 0.1f));
				mainSequence.Join(targetScaleTransform.DOScale(0.85f, 0.1f));
				mainSequence.OnComplete(() =>
				{
					onCompleteCallbackForOnDisable?.Invoke();
					onCompleteCallback?.Invoke();
				});
				break;

			case AnimationPreset.PopupIn:
				targetCanvasGroup.blocksRaycasts = true; // User wants true at 0s
				targetCanvasGroup.interactable = true;   // User wants true at 0s
				mainSequence.Join(targetCanvasGroup.DOFade(1f, 0.1f));

				Sequence popupInScaleSequence = DOTween.Sequence();
				popupInScaleSequence.Append(targetScaleTransform.DOScale(0.95f, 0.1f));
				popupInScaleSequence.Append(targetScaleTransform.DOScale(1f, 0.35f)); // Adjusted duration
				mainSequence.Join(popupInScaleSequence);
				mainSequence.OnComplete(() =>
				{
					onCompleteCallback?.Invoke();
				});
				break;

			case AnimationPreset.PopupOut:
				targetCanvasGroup.blocksRaycasts = false;
				targetCanvasGroup.interactable = false;
				mainSequence.Join(targetCanvasGroup.DOFade(0f, 0.1f));
				mainSequence.Join(targetScaleTransform.DOScale(1.25f, 0.15f));
				mainSequence.OnComplete(() =>
				{
					onCompleteCallbackForOnDisable?.Invoke();
					onCompleteCallback?.Invoke();
				});
				break;
		}

		currentSequence = mainSequence;
		mainSequence.Play();
	}

	// GameObject가 파괴될 때 모든 트윈을 정리합니다.
	private void OnDestroy()
	{
		currentSequence?.Kill();
	}
}
