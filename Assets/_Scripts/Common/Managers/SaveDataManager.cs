using UnityEngine;
using System.IO;
using Newtonsoft.Json;
using System;
using System.Linq;

public class SaveDataManager : Singleton<SaveDataManager>
{
	private string SAVE_FOLDER;
	private JsonSerializerSettings _jsonSerializerSettings;

	private SaveData _currentSaveData;
	public SaveData CurrentSaveData => _currentSaveData;

	private int _currentSlotIndex = 0;

	public void SetCurrentSlot(int slotIndex)
	{
		_currentSlotIndex = slotIndex;
	}

	public SaveData LoadCurrentGame()
	{
		_currentSaveData = LoadGame(_currentSlotIndex);
		if (_currentSaveData == null)
		{
			// If no data exists (e.g. standalone test), create a temporary default data
			// But do NOT save it to disk automatically to avoid overwriting slots accidentally
			Debug.LogWarning($"[SaveDataManager] No data found for slot {_currentSlotIndex}. Creating temporary default data.");
			_currentSaveData = new SaveData();
		}
		return _currentSaveData;
	}

	public void SaveCurrentGame()
	{
		if (_currentSaveData != null)
		{
			SaveGame(_currentSlotIndex, _currentSaveData);
		}
	}

	public void CreateNewGameData()
	{
		_currentSaveData = new SaveData();
		SaveGame(_currentSlotIndex, _currentSaveData);
	}

	public event Action<ItemType, int> OnResourceChanged;

	public void AddResource(ItemType type, int amount)
	{
		if (_currentSaveData == null || amount <= 0) return;

		if (!_currentSaveData.PlayerResources.ContainsKey(type))
			_currentSaveData.PlayerResources[type] = 0;

		_currentSaveData.PlayerResources[type] += amount;
		SaveCurrentGame();
		OnResourceChanged?.Invoke(type, _currentSaveData.PlayerResources[type]);
	}

	public void SetResource(ItemType type, int amount)
	{
		if (_currentSaveData == null) return;

		_currentSaveData.PlayerResources[type] = amount;
		SaveCurrentGame();
		OnResourceChanged?.Invoke(type, _currentSaveData.PlayerResources[type]);
	}

	public bool HasEnoughResource(ItemType type, int amount)
	{
		if (_currentSaveData == null) return false;
		return _currentSaveData.PlayerResources.TryGetValue(type, out int current) && current >= amount;
	}

	public bool SpendResource(ItemType type, int amount)
	{
		if (!HasEnoughResource(type, amount)) return false;

		_currentSaveData.PlayerResources[type] -= amount;
		SaveCurrentGame();
		OnResourceChanged?.Invoke(type, _currentSaveData.PlayerResources[type]);
		return true;
	}

	public int GetResource(ItemType type)
	{
		if (_currentSaveData == null) return 0;
		return _currentSaveData.PlayerResources.TryGetValue(type, out int current) ? current : 0;
	}

	public void Initialize()
	{
		SAVE_FOLDER = Application.persistentDataPath + "/SaveData/";
		if (!Directory.Exists(SAVE_FOLDER))
		{
			Directory.CreateDirectory(SAVE_FOLDER);
		}

		_jsonSerializerSettings = new JsonSerializerSettings
		{
			ReferenceLoopHandling = ReferenceLoopHandling.Ignore,
			Formatting = Formatting.Indented,
			ObjectCreationHandling = ObjectCreationHandling.Replace // Replace existing lists instead of appending
		};
	}

	private string GetSavePath(int slotIndex)
	{
		return $"{SAVE_FOLDER}savegame_{slotIndex}.json";
	}

	private void SaveGame(int slotIndex, SaveData data)
	{
		data.LastPlayedTime = DateTime.Now;
		_currentSaveData = data;
		string path = GetSavePath(slotIndex);
		try
		{
			string json = JsonConvert.SerializeObject(data, _jsonSerializerSettings);
			File.WriteAllText(path, json);
		}
		catch (Exception e)
		{
			Debug.LogError($"Failed to save game to slot {slotIndex}: {e.Message}");
		}
	}

	private SaveData LoadGame(int slotIndex)
	{
		string path = GetSavePath(slotIndex);
		if (File.Exists(path))
		{
			try
			{
				string json = File.ReadAllText(path);
				SaveData data = JsonConvert.DeserializeObject<SaveData>(json);
				return data;
			}
			catch (Exception e)
			{
				Debug.LogError($"Failed to load game from slot {slotIndex}: {e.Message}");
				return null;
			}
		}
		return null;
	}

	public void DeleteSave(int slotIndex)
	{
		string path = GetSavePath(slotIndex);
		if (File.Exists(path))
		{
			try
			{
				File.Delete(path);
			}
			catch (Exception e)
			{
				Debug.LogError($"Failed to delete save data for slot {slotIndex}: {e.Message}");
			}
		}
	}

	public void DeleteAllSaves(int maxSlots = 10)
	{
		for (int i = 0; i < maxSlots; i++)
		{
			DeleteSave(i);
		}
		_currentSaveData = null;
		Debug.Log($"[SaveDataManager] All save data deleted ({maxSlots} slots).");
	}

	public SaveData[] GetAllSaveSlotData(int maxSlots)
	{
		SaveData[] slots = new SaveData[maxSlots];
		for (int i = 0; i < maxSlots; i++)
		{
			slots[i] = LoadGame(i);
		}
		return slots;
	}

	public bool DoesSaveExist(int slotIndex)
	{
		return File.Exists(GetSavePath(slotIndex));
	}

	public bool HasSaveData()
	{
		return DoesSaveExist(0);
	}
}
