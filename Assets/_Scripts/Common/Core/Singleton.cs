using UnityEngine;

public abstract class Singleton<T> : MonoBehaviour where T : MonoBehaviour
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
				//				Debug.LogWarning($"[Singleton] Instance of {typeof(T)} already destroyed. Returning null.");
				return null;
			}

			lock (_lock)
			{
				if (_instance == null)
				{
					_instance = (T)Object.FindAnyObjectByType(typeof(T));

					if (_instance == null)
					{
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
		}
		else if (_instance != this)
		{
			Destroy(gameObject);
		}
	}

	protected virtual void OnDestroy()
	{
		if (_instance == this)
		{
			_instance = null;
		}
	}

	protected virtual void OnApplicationQuit()
	{
		_isQuitting = true;
	}

}
