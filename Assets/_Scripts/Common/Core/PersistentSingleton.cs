using UnityEngine;

// 1. 씬 전역 싱글턴 (DontDestroyOnLoad)
public class PersistentSingleton<T> : MonoBehaviour where T : MonoBehaviour
{
	private static T _instance;
	private static readonly object _lock = new object();
	private static bool _isQuitting = false;

	public static T Instance
	{
		get
		{
			if (_isQuitting)
			{
				// Debug.LogWarning($"[PersistentSingleton] Instance of {typeof(T)} already destroyed. Returning null.");
				return null;
			}

			lock (_lock)
			{
				if (_instance == null)
				{
					_instance = (T)Object.FindAnyObjectByType(typeof(T));

					if (_instance == null)
					{
						GameObject singletonObject = new GameObject($"{typeof(T).Name} (Singleton)");
						_instance = singletonObject.AddComponent<T>();
						DontDestroyOnLoad(singletonObject);
					}
				}
				return _instance;
			}
		}
	}

	protected virtual void Awake()
	{
		if (_instance == null)
		{
			_instance = this as T;
			DontDestroyOnLoad(gameObject);
		}
		else if (_instance != this)
		{
			Destroy(gameObject);
		}
	}

	protected virtual void OnApplicationQuit()
	{
		_isQuitting = true;
	}
}
