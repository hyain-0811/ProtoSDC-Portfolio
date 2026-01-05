using UnityEngine;
using UnityEngine.InputSystem;
using System;
using System.Collections.Generic;

public class InputManager : Singleton<InputManager>
{


	private InputSystem_Actions inputActions;

	// Events are now handled via EventBus
	// public event Action<Vector2> OnMove;
	// ... (removed old events)

	private const string BINDING_OVERRIDES_KEY = "InputBindingOverrides";

	private InputActionMap _currentActiveMap;

	public void Initialize()
	{
		inputActions = new InputSystem_Actions();
		RegisterInputCallbacks();
		LoadBindingOverrides();

		_currentActiveMap = inputActions.Player;
		EnablePlayerInput();
		inputActions.UI.Enable();

		OnExitGame += HandleExitGameInput;
	}

	private void HandleExitGameInput()
	{
		// Priority 1: Close active popup
		if (PopupManager.Instance != null && PopupManager.Instance.IsPopupShowing)
		{
			PopupManager.Instance.TriggerCancelAction();
		}
		// Priority 2: Close settings window
		else if (SettingsManager.Instance != null && SettingsManager.Instance.IsOpen)
		{
			SettingsManager.Instance.CloseSettings();
		}
		// Priority 3: Toggle Pause Menu (Pause and Unpause)
		else if (GameManager.Instance != null && (GameManager.Instance.CurrentState == GameState.Playing || GameManager.Instance.CurrentState == GameState.Paused))
		{
			EventBus.Publish(new Input.Pause());
		}
		// Priority 4: Not in game (e.g., main menu), show exit confirmation
		else
		{
			ShowExitConfirmationPopup();
		}
	}

	private void OnEnable()
	{
		// Logic moved to subscribers (DebugManager, GameManager)
	}

	private void OnDisable()
	{
		// Logic moved to subscribers
	}

	public event Action OnToggleDebugUI;
	public event Action OnExitGame;

	private void RegisterInputCallbacks()
	{
		inputActions.Player.Move.performed += ctx => EventBus.Publish(new Input.Move { Direction = ctx.ReadValue<Vector2>() });
		inputActions.Player.Move.canceled += ctx => EventBus.Publish(new Input.Move { Direction = Vector2.zero });

		inputActions.Player.Look.performed += ctx => EventBus.Publish(new Input.Look { Delta = ctx.ReadValue<Vector2>() });
		inputActions.Player.Look.canceled += ctx => EventBus.Publish(new Input.Look { Delta = Vector2.zero });

		inputActions.Player.Attack.performed += ctx => EventBus.Publish(new Input.Attack());
		inputActions.Player.Interact.performed += ctx => EventBus.Publish(new Input.Interact());
		inputActions.Player.Crouch.performed += ctx => EventBus.Publish(new Input.Crouch());
		inputActions.Player.Dash.performed += ctx => EventBus.Publish(new Input.Dash());
		inputActions.Player.Previous.performed += ctx => EventBus.Publish(new Input.Previous());
		inputActions.Player.Next.performed += ctx => EventBus.Publish(new Input.Next());
		inputActions.Player.Sprint.performed += ctx => EventBus.Publish(new Input.Sprint());
		inputActions.Player.ToggleRange.performed += ctx => EventBus.Publish(new Input.ToggleRange());

		inputActions.UI.ToggleDebugUI.performed += ctx => OnToggleDebugUI?.Invoke();
		inputActions.UI.ExitGame.performed += ctx => OnExitGame?.Invoke();
	}

	public void EnablePlayerInput()
	{
		inputActions.Player.Enable();
		inputActions.UI.Disable();
		_currentActiveMap = inputActions.Player;
	}

	public void DisablePlayerInput()
	{
		inputActions.Player.Disable();
	}

	public void EnableUIInput()
	{
		inputActions.UI.Enable();
		inputActions.Player.Disable();
		_currentActiveMap = inputActions.UI;
	}

	public void DisableUIInput()
	{
		inputActions.UI.Disable();
	}

	public void DisableAllInput()
	{
		inputActions.Player.Disable();
		inputActions.UI.Disable();
		_currentActiveMap = null;
	}

	public InputActionMap GetCurrentActiveInputMap()
	{
		return _currentActiveMap;
	}

	public void EnableInputMap(InputActionMap map)
	{
		DisableAllInput();
		if (map != null)
		{
			map.Enable();
			_currentActiveMap = map;
		}
	}

	public void RemapBinding(InputAction action, int bindingIndex, string newBindingPath)
	{
		if (action == null || bindingIndex < 0 || bindingIndex >= action.bindings.Count)
		{
			Debug.LogError("Invalid action or binding index for remapping.");
			return;
		}

		action.RemoveBindingOverride(bindingIndex);
		action.ApplyBindingOverride(bindingIndex, newBindingPath);

		SaveBindingOverrides();
	}

	public void SaveBindingOverrides()
	{
		string overrides = inputActions.SaveBindingOverridesAsJson();
		PlayerPrefs.SetString(BINDING_OVERRIDES_KEY, overrides);
		PlayerPrefs.Save();
	}

	public void LoadBindingOverrides()
	{
		if (PlayerPrefs.HasKey(BINDING_OVERRIDES_KEY))
		{
			string overrides = PlayerPrefs.GetString(BINDING_OVERRIDES_KEY);
			inputActions.LoadBindingOverridesFromJson(overrides);
		}
	}

	public void ResetAllBindings()
	{
		inputActions.RemoveAllBindingOverrides();
		PlayerPrefs.DeleteKey(BINDING_OVERRIDES_KEY);
		PlayerPrefs.Save();
	}

	public List<(InputAction action, int bindingIndex, InputBinding binding)> GetRemappableBindings()
	{
		List<(InputAction action, int bindingIndex, InputBinding binding)> remappableBindings = new List<(InputAction, int, InputBinding)>();

		foreach (var actionMap in inputActions.asset.actionMaps)
		{
			if (actionMap.name == "Player")
			{
				foreach (var action in actionMap.actions)
				{
					for (int i = 0; i < action.bindings.Count; i++)
					{
						if (!action.bindings[i].isComposite && !string.IsNullOrEmpty(action.bindings[i].path))
						{
							remappableBindings.Add((action, i, action.bindings[i]));
						}
					}
				}
			}
		}
		return remappableBindings;
	}

	private void ShowExitConfirmationPopup()
	{
		if (PopupManager.Instance != null)
		{
			PopupManager.Instance.ShowPopup(
				"id_popup_exit_title",
				"id_popup_exit_game",
				() =>
				{
#if UNITY_EDITOR
					UnityEditor.EditorApplication.isPlaying = false;
#else
					Application.Quit();
#endif
				},
				() => { }, // No specific action for cancel, just close popup
				"id_confirm",
				"id_cancel"
			);
		}
	}
}
