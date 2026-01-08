using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;

public class CoreManager : PersistentSingleton<CoreManager>
{
	private bool _isInitialized = false;

	[Header("Global UI")]
	[SerializeField] private GameObject globalUIPrefab;

	[Header("Global Settings")]
	[SerializeField] private Camera globalUICamera;
	[SerializeField] private UnityEngine.Rendering.Volume globalUIVolume;
	[SerializeField] private UnityEngine.Rendering.Volume globalWorldVolume;

	public Camera GlobalUICamera => globalUICamera;

	protected override void Awake()
	{
		base.Awake();

		Initialize();
	}

	public void Initialize()
	{
		if (_isInitialized)
			return; // 이미 초기화되었다면 다시 초기화하지 않습니다.

		Debug.Log("[CoreManager.Initialize] Starting CoreManager initialization.");
		Debug.Log($"[CoreManager.Initialize] Application.persistentDataPath: {Application.persistentDataPath}");
		Debug.Log($"[CoreManager.Initialize] Application.companyName: {Application.companyName}");
		Debug.Log($"[CoreManager.Initialize] Application.productName: {Application.productName}");
		GameObject globalUICanvasInstance = null;

		// Global UI Camera는 이제 자식 오브젝트로 존재하므로 인스턴스화 로직 제거
		if (globalUICamera == null)
		{
			Debug.LogWarning("[CoreManager.Initialize] Global UI Camera is not assigned in Inspector!");
		}

		if (globalUIPrefab != null)
		{
			globalUICanvasInstance = Instantiate(globalUIPrefab);
			DontDestroyOnLoad(globalUICanvasInstance);

			// Global UI Canvas에 카메라 연결
			if (GlobalUICamera != null)
			{
				Canvas canvas = globalUICanvasInstance.GetComponent<Canvas>();
				if (canvas != null)
				{
					canvas.worldCamera = GlobalUICamera;
				}
			}

			Debug.Log("[CoreManager.Initialize] Global UI Canvas instantiated and set to DontDestroyOnLoad.");
		}

		// 매니저 생성 및 Initialize() 호출
		Debug.Log("[CoreManager.Initialize] Initializing managers...");

		// 1. SceneTransitionManager
		if (SceneTransitionManager.Instance != null)
		{
			SceneTransitionManager.Instance.Initialize();
			Debug.Log("[CoreManager.Initialize] 1. SceneTransitionManager Initialized.");
		}
		else
			Debug.LogWarning("[CoreManager.Initialize] 1. SceneTransitionManager is NULL.");

		// 2. DebugManager
		if (DebugManager.Instance != null)
		{
			DebugManager.Instance.Initialize();
			Debug.Log("[CoreManager.Initialize] 2. DebugManager Initialized.");
		}
		else
			Debug.LogWarning("[CoreManager.Initialize] 2. DebugManager is NULL.");

		// 3. SaveDataManager
		if (SaveDataManager.Instance != null)
		{
			SaveDataManager.Instance.Initialize();
			Debug.Log("[CoreManager.Initialize] 3. SaveDataManager Initialized.");

		}
		else
			Debug.LogWarning("[CoreManager.Initialize] 3. SaveDataManager is NULL.");

		// 4. SettingsManager
		if (SettingsManager.Instance != null)
		{
			SettingsManager.Instance.Initialize();
			Debug.Log("[CoreManager.Initialize] 4. SettingsManager Initialized.");
		}
		else
			Debug.LogWarning("[CoreManager.Initialize] 4. SettingsManager is NULL.");

		// 5. DataManager
		if (DataManager.Instance != null)
		{
			DataManager.Instance.Initialize();
			Debug.Log("[CoreManager.Initialize] 5. DataManager Initialized.");
		}
		else
			Debug.LogWarning("[CoreManager.Initialize] 5. DataManager is NULL.");

		// 6. PopupManager
		if (PopupManager.Instance != null)
		{
			if (globalUICanvasInstance != null)
			{
				PopupManager.Instance.Initialize(globalUICanvasInstance.transform);
				Debug.Log("[CoreManager.Initialize] 6. PopupManager Initialized with Global UI Canvas.");
			}
			else
			{
				PopupManager.Instance.Initialize(null); // Global UI Canvas가 없으면 null로 초기화
				Debug.LogWarning("[CoreManager.Initialize] 6. PopupManager Initialized without Global UI Canvas (NULL).");
			}
		}
		else
			Debug.LogWarning("[CoreManager.Initialize] 6. PopupManager is NULL.");

		// 7. ToastManager
		if (ToastManager.Instance != null)
		{
			ToastManager.Instance.Initialize();
			Debug.Log("[CoreManager.Initialize] 7. ToastManager Initialized.");
		}
		else
			Debug.LogWarning("[CoreManager.Initialize] 7. ToastManager is NULL.");

		// 8. TooltipManager
		if (TooltipManager.Instance != null && globalUICanvasInstance != null)
		{
			TooltipManager.Instance.Initialize(globalUICanvasInstance.GetComponent<RectTransform>());
			Debug.Log("[CoreManager.Initialize] 8. TooltipManager Initialized with Global UI Canvas.");
		}
		else
			Debug.LogWarning("[CoreManager.Initialize] 8. TooltipManager is NULL or Global UI Canvas is NULL.");

		// 9. SoundManager
		if (SoundManager.Instance != null)
		{
			SoundManager.Instance.Initialize();
			Debug.Log("[CoreManager.Initialize] 9. SoundManager Initialized.");
		}
		else
			Debug.LogWarning("[CoreManager.Initialize] 9. SoundManager is NULL.");

		// 10. InputManager
		if (InputManager.Instance != null)
		{
			InputManager.Instance.Initialize();
			Debug.Log("[CoreManager.Initialize] 10. InputManager Initialized.");
		}
		else
			Debug.LogWarning("[CoreManager.Initialize] 10. InputManager is NULL.");

		// 11. LocalizationManager
		if (LocalizationManager.Instance != null)
		{
			LocalizationManager.Instance.Initialize();
			Debug.Log("[CoreManager.Initialize] 11. LocalizationManager Initialized.");
		}
		else
			Debug.LogWarning("[CoreManager.Initialize] 11. LocalizationManager is NULL.");

		// 12. ThemeManager
		if (ThemeManager.Instance != null)
		{
			ThemeManager.Instance.Initialize();
			Debug.Log("[CoreManager.Initialize] 12. ThemeManager Initialized.");
		}
		else
			Debug.LogWarning("[CoreManager.Initialize] 12. ThemeManager is NULL.");

		if (AchievementManager.Instance != null)
		{
			Debug.Log("[CoreManager.Initialize] 13. AchievementManager Initialized.");
		}
		else
			Debug.LogWarning("[CoreManager.Initialize] 13. AchievementManager is NULL.");

		// Global UI Canvas 관련 추가 설정
		if (globalUICanvasInstance != null)
		{
			if (ToastManager.Instance != null)
			{
				ToastManager.Instance.SetToastParent(globalUICanvasInstance.transform);
				Debug.Log("[CoreManager.Initialize] ToastManager parent set to Global UI Canvas.");
			}
			if (TooltipManager.Instance != null)
			{
				TooltipManager.Instance.Initialize(globalUICanvasInstance.GetComponent<RectTransform>()); // TooltipManager는 이미 위에서 초기화되었으므로, 이 부분은 중복될 수 있습니다.
				Debug.Log("[CoreManager.Initialize] TooltipManager re-initialized with Global UI Canvas (if needed).");
			}
		}
		Debug.Log("[CoreManager.Initialize] CoreManager initialization completed.");

		_isInitialized = true;
	}
}