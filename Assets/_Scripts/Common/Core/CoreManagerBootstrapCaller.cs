using UnityEngine;

public class CoreManagerBootstrapCaller : MonoBehaviour
{
	private static bool isInitialized = false;

	[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
	static void ResetStatic()
	{
		isInitialized = false;
	}

	[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
	private static void Initialize()
	{
		if (isInitialized)
			return;
		isInitialized = true;

		// Resources 폴더에서 CoreManager 프리팹 로드
		var coreManagerPrefab = Resources.Load<GameObject>("CoreManager");

		if (coreManagerPrefab != null)
		{
			var coreManager = Instantiate(coreManagerPrefab);
			coreManager.name = "CoreManager";
			DontDestroyOnLoad(coreManager);

			Debug.Log("[Bootstrap] CoreManager loaded");
		}
		else
		{
			Debug.LogError("[Bootstrap] CoreManager prefab not found in Resources folder!");
		}
	}
}
