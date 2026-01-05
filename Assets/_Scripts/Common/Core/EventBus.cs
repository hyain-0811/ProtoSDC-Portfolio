using System;
using System.Collections.Generic;
using UnityEngine;

public static class EventBus
{
	private static readonly Dictionary<Type, Delegate> _events = new Dictionary<Type, Delegate>();

	public static void Subscribe<T>(Action<T> listener) where T : struct
	{
		var type = typeof(T);
		if (!_events.ContainsKey(type))
		{
			_events[type] = null;
		}
		_events[type] = (Action<T>)_events[type] + listener;
	}

	public static void Unsubscribe<T>(Action<T> listener) where T : struct
	{
		var type = typeof(T);
		if (_events.ContainsKey(type))
		{
			_events[type] = (Action<T>)_events[type] - listener;
			if (_events[type] == null)
			{
				_events.Remove(type);
			}
		}
	}

	public static void Publish<T>(T eventMessage) where T : struct
	{
		var type = typeof(T);
		if (_events.TryGetValue(type, out var listener))
		{
			if (listener == null) return;

			// Safe invocation: Iterate manually to isolate exceptions
			Delegate[] invocationList = listener.GetInvocationList();
			foreach (var handler in invocationList)
			{
				try
				{
					(handler as Action<T>)?.Invoke(eventMessage);
				}
				catch (Exception ex)
				{
					Debug.LogError($"EventBus Error processing event {type.Name}: {ex}");
				}
			}
		}
	}

	public static void Clear()
	{
		_events.Clear();
	}

	[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
	static void Init()
	{
		_events.Clear();
	}
}
