using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using System;
using System.Threading.Tasks;
using DG.Tweening;

public class SceneTransitionManager : Singleton<SceneTransitionManager>
{
	[SerializeField] private GameObject fadeCanvasPrefab;

	[SerializeField] private float fadeDuration = 1.0f;
	[SerializeField] private float loadingFadeDuration = 0.2f;

	private const float GracePeriod = 0.5f;
	private static readonly int ProgressProperty = Shader.PropertyToID("_Progress");

	private CanvasGroup fadeCanvasGroup;
	private CanvasGroup loadingUICanvasGroup;
	private Image fadeImage;
	private Material wipeMaterial;
	private bool isTransitioning = false;

	public string previousSceneName;

	public void Initialize()
	{
		if (fadeCanvasPrefab == null)
			return;

		GameObject fadeCanvasInstance = Instantiate(fadeCanvasPrefab);
		DontDestroyOnLoad(fadeCanvasInstance);

		fadeCanvasGroup = fadeCanvasInstance.GetComponent<CanvasGroup>();
		loadingUICanvasGroup = fadeCanvasInstance.transform.Find("LoadingUI")?.GetComponent<CanvasGroup>();

		var fadeImageTransform = fadeCanvasInstance.transform.Find("FadeImage") ?? fadeCanvasInstance.transform.Find("Image");
		fadeImage = fadeImageTransform?.GetComponent<Image>();

		if (fadeImage != null && fadeImage.material != null && fadeImage.material.shader.name == "Custom/HexagonWipe")
		{
			wipeMaterial = new Material(fadeImage.material);
			fadeImage.material = wipeMaterial;
			wipeMaterial.SetFloat(ProgressProperty, 0f);
		}

		if (loadingUICanvasGroup != null)
		{
			loadingUICanvasGroup.alpha = 0;
			loadingUICanvasGroup.gameObject.SetActive(false);
		}

		if (fadeCanvasGroup != null)
		{
			fadeCanvasGroup.alpha = 1f;
			fadeCanvasGroup.blocksRaycasts = false;
			fadeCanvasGroup.interactable = false;
		}
	}

	public void LoadScene(string sceneName, Action onComplete = null)
	{
		if (isTransitioning)
			return;
		previousSceneName = SceneManager.GetActiveScene().name;
		_ = TransitionRoutineAsync(sceneName, LoadSceneMode.Single, onComplete);
	}

	public void LoadSceneAdditive(string sceneName, Action onComplete = null)
	{
		if (isTransitioning)
			return;

		_ = AdditiveLoadRoutineAsync(sceneName, onComplete);
	}

	public void UnloadSceneAdditive(string sceneName, Action onComplete = null)
	{
		if (isTransitioning)
			return;
		_ = UnloadRoutineAsync(sceneName, onComplete);
	}

	private async Task TransitionRoutineAsync(string sceneName, LoadSceneMode loadMode, Action onComplete)
	{
		isTransitioning = true;

		EventBus.Clear();

		var loadOp = SceneManager.LoadSceneAsync(sceneName, loadMode);
		loadOp.allowSceneActivation = false;

		await FadeAsync(1, fadeDuration);

		loadOp.allowSceneActivation = true;
		await loadOp;

		ISceneInitializer sceneInitializer = FindAnyObjectByType<MonoBehaviour>() as ISceneInitializer;
		if (sceneInitializer == null)
		{

			MonoBehaviour[] allMonoBehaviours = FindObjectsByType<MonoBehaviour>(FindObjectsSortMode.None);
			foreach (var mb in allMonoBehaviours)
			{
				if (mb is ISceneInitializer)
				{
					sceneInitializer = mb as ISceneInitializer;
					break;
				}
			}
		}

		if (sceneInitializer != null)
		{

			if (!sceneInitializer.IsInitialized && loadingUICanvasGroup != null && !loadingUICanvasGroup.gameObject.activeSelf)
			{
				await FadeLoadingUIAsync(1, loadingFadeDuration);
			}

			while (!sceneInitializer.IsInitialized)
			{
				await Task.Yield();
			}
		}

		onComplete?.Invoke();

		if (loadingUICanvasGroup != null && loadingUICanvasGroup.gameObject.activeSelf)
		{
			await FadeLoadingUIAsync(0, loadingFadeDuration);
		}

		await FadeAsync(0, fadeDuration);

		sceneInitializer?.StartGame();

		isTransitioning = false;
	}

	private async Task AdditiveLoadRoutineAsync(string sceneName, Action onComplete)
	{
		isTransitioning = true;

		await SceneManager.LoadSceneAsync(sceneName, LoadSceneMode.Additive);
		onComplete?.Invoke();
		isTransitioning = false;
	}

	private async Task UnloadRoutineAsync(string sceneName, Action onComplete)
	{
		isTransitioning = true;
		await SceneManager.UnloadSceneAsync(sceneName);
		onComplete?.Invoke();
		isTransitioning = false;
	}

	private Task FadeAsync(float targetProgress, float duration)
	{
		fadeCanvasGroup.blocksRaycasts = true;
		fadeCanvasGroup.interactable = true;

		if (wipeMaterial != null)
		{

			wipeMaterial.SetFloat("_Invert", 1f);

			float startProgress = wipeMaterial.GetFloat(ProgressProperty);
			return DOTween.To(() => startProgress, x => wipeMaterial.SetFloat(ProgressProperty, x), targetProgress, duration)
				.SetUpdate(true)
				.OnComplete(() =>
				{
					fadeCanvasGroup.blocksRaycasts = (targetProgress > 0);
					fadeCanvasGroup.interactable = (targetProgress > 0);
				})
				.AsyncWaitForCompletion();
		}

		if (fadeCanvasGroup == null)
			return Task.CompletedTask;

		return DOTween.Sequence()
			.Append(fadeCanvasGroup.DOFade(targetProgress, duration).SetUpdate(true))
			.OnComplete(() =>
			{
				fadeCanvasGroup.blocksRaycasts = (targetProgress > 0);
				fadeCanvasGroup.interactable = (targetProgress > 0);
			})
			.AsyncWaitForCompletion();
	}

	private Task FadeLoadingUIAsync(float targetAlpha, float duration)
	{
		if (loadingUICanvasGroup == null)
			return Task.CompletedTask;

		loadingUICanvasGroup.gameObject.SetActive(true);

		return loadingUICanvasGroup.DOFade(targetAlpha, duration)
			.SetUpdate(true)
			.OnComplete(() =>
			{
				if (targetAlpha == 0)
				{
					loadingUICanvasGroup.gameObject.SetActive(false);
				}
			})
			.AsyncWaitForCompletion();
	}
}
