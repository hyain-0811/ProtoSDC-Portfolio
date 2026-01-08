using CsvHelper;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.AddressableAssets;
using UnityEngine.ResourceManagement.AsyncOperations;
using System.Reflection;
using UnityEngine.U2D;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

using CsvHelper.Configuration;
using CsvHelper.TypeConversion;

public class CustomBooleanConverter : BooleanConverter
{
	public override object ConvertFromString(string text, CsvHelper.IReaderRow row, MemberMapData memberMapData)
	{
		if (string.IsNullOrEmpty(text))
		{
			return false;
		}
		return base.ConvertFromString(text, row, memberMapData);
	}
}

[System.Serializable]
public struct PrefabEntry
{
	public string Key;
	public AssetReferenceGameObject PrefabReference;
}

[System.Serializable]
public struct CsvAssetInfo
{
	public string BasePath;
	public string CsvName;
}

public class DataManager : Singleton<DataManager>
{
	public Task InitializationTask { get; private set; }

	#region CSV Asset Info (Inspector)
	[Header("CSV Asset Info")]
	[SerializeField] private CsvAssetInfo _playerShipInfo = new CsvAssetInfo { BasePath = "Ships", CsvName = "Csv/Ships.csv" };
	[SerializeField] private CsvAssetInfo _combatDroneInfo = new CsvAssetInfo { BasePath = "CombatDrones", CsvName = "Csv/CombatDrones.csv" };
	[SerializeField] private CsvAssetInfo _itemDroneInfo = new CsvAssetInfo { BasePath = "ItemDrones", CsvName = "Csv/Itemdrones.csv" };
	[SerializeField] private CsvAssetInfo _turretInfo = new CsvAssetInfo { BasePath = "Turrets", CsvName = "Csv/Turrets.csv" };
	[SerializeField] private CsvAssetInfo _itemInfo = new CsvAssetInfo { BasePath = "Items", CsvName = "Csv/Items.csv" };
	[SerializeField] private CsvAssetInfo _enemyInfo = new CsvAssetInfo { BasePath = "Enemies", CsvName = "Csv/Enemies.csv" };
	[SerializeField] private CsvAssetInfo _itemGradeDropChancesInfo = new CsvAssetInfo { BasePath = "ItemGradeDropChances", CsvName = "Csv/ItemGradeDropChances.csv" };
	[SerializeField] private CsvAssetInfo _projectileInfo = new CsvAssetInfo { BasePath = "Projectiles", CsvName = "Csv/Projectiles.csv" };
	[SerializeField] private CsvAssetInfo _stageInfo = new CsvAssetInfo { BasePath = "Stages", CsvName = "Csv/Stages.csv" };
	[SerializeField] private CsvAssetInfo _scenarioInfo = new CsvAssetInfo { BasePath = "Scenarios", CsvName = "Csv/Scenarios.csv" };
	[SerializeField] private CsvAssetInfo _upgradeDataInfo = new CsvAssetInfo { BasePath = "UpgradeData", CsvName = "Csv/UpgradeData.csv" };
	[SerializeField] private CsvAssetInfo _sideTurretTraitInfo = new CsvAssetInfo { BasePath = "SideTurretTrait", CsvName = "Csv/SideTurretTrait.csv" };
	[SerializeField] private CsvAssetInfo _shipTraitInfo = new CsvAssetInfo { BasePath = "ShipTrait", CsvName = "Csv/ShipTrait.csv" };
	[SerializeField] private CsvAssetInfo _mainTurretTraitInfo = new CsvAssetInfo { BasePath = "MainTurretTrait", CsvName = "Csv/MainTurretTrait.csv" };
	[SerializeField] private CsvAssetInfo _combatDroneTraitInfo = new CsvAssetInfo { BasePath = "CombatDroneTrait", CsvName = "Csv/CombatDroneTrait.csv" };
	[SerializeField] private CsvAssetInfo _itemDroneTraitInfo = new CsvAssetInfo { BasePath = "ItemDroneTrait", CsvName = "Csv/ItemDroneTrait.csv" };
	[SerializeField] private CsvAssetInfo _moduleInfo = new CsvAssetInfo { BasePath = "Modules", CsvName = "Csv/Modules.csv" };
	[SerializeField] private CsvAssetInfo _weaponInfo = new CsvAssetInfo { BasePath = "Weapons", CsvName = "Csv/Weapons.csv" };
	[SerializeField] private CsvAssetInfo _achievementInfo = new CsvAssetInfo { BasePath = "Achievements", CsvName = "Csv/Achievements.csv" };
	[SerializeField] private CsvAssetInfo _patternInfo = new CsvAssetInfo { BasePath = "BossPatterns", CsvName = "Csv/BossPatterns.csv" };
	[SerializeField] private CsvAssetInfo _questInfo = new CsvAssetInfo { BasePath = "Quests", CsvName = "Csv/Quests.csv" };
	[SerializeField] private CsvAssetInfo _audioLibraryInfo = new CsvAssetInfo { BasePath = "Audio", CsvName = "Csv/AudioLibrary.csv" };

	[Header("Other Asset Paths")]
	[SerializeField] private string _iconAtlasAddress;
	#endregion

	#region Generic Data Cache
	// 제네릭 캐시: Type을 키로 사용하여 모든 데이터 타입의 Dictionary를 저장
	private readonly Dictionary<Type, IDictionary> _dataCache = new Dictionary<Type, IDictionary>();

	// List 기반 데이터용 캐시
	private List<ScenarioData> _scenarioDataList = new List<ScenarioData>();
	private List<UpgradeData> _upgradeDataList = new List<UpgradeData>();

	private SpriteAtlas _loadedIconAtlas;
	private Dictionary<string, GameObject> _prefabCache = new Dictionary<string, GameObject>();
	private Dictionary<string, AudioClip> _audioCache = new Dictionary<string, AudioClip>();

	// JSON 텍스트 캐시
	private string _upgradeJsonText;
	[SerializeField] private string _upgradeJsonAddress = "Json/UpgradeData.json";
	#endregion

	#region Generic Cache Methods
	private Dictionary<string, T> GetOrCreateCache<T>() where T : class
	{
		var type = typeof(T);
		if (!_dataCache.TryGetValue(type, out var cache))
		{
			cache = new Dictionary<string, T>();
			_dataCache[type] = cache;
		}
		return cache as Dictionary<string, T>;
	}

	private void SetCache<T>(Dictionary<string, T> dict) where T : class
	{
		_dataCache[typeof(T)] = dict;
	}

	private T GetFromCache<T>(string id, bool logError = true) where T : class
	{
		var cache = GetOrCreateCache<T>();
		if (cache.TryGetValue(id, out var data))
			return data;
		if (logError)
			Debug.LogError($"DataManager: {typeof(T).Name} for ID '{id}' not found!");
		return null;
	}

	private IEnumerable<T> GetAllFromCache<T>() where T : class
	{
		return GetOrCreateCache<T>().Values;
	}
	#endregion

	#region Initialization
	public void Initialize()
	{
		if (InitializationTask == null || InitializationTask.IsCompleted)
		{
			InitializationTask = LoadAllDataAsync();
		}
	}

	public async Task LoadAllDataAsync()
	{
		await LoadDataAsync<PlayerShipData>(_playerShipInfo, PostProcessPlayerShip);
		await LoadDataAsync<CombatDroneData>(_combatDroneInfo, PostProcessCombatDrone);
		await LoadDataAsync<ItemDroneData>(_itemDroneInfo, PostProcessItemDrone);
		await LoadDataAsync<TurretData>(_turretInfo, PostProcessTurret);
		await LoadDataAsync<ItemData>(_itemInfo, PostProcessItem);
		await LoadDataAsync<EnemyData>(_enemyInfo);
		await LoadDataAsync<ItemGradeData>(_itemGradeDropChancesInfo, keySelector: d => d.Grade.ToString());
		await LoadDataAsync<ProjectileData>(_projectileInfo, PostProcessProjectile);
		await LoadDataAsync<StageData>(_stageInfo);
		_scenarioDataList = await LoadListDataAsync<ScenarioData>(_scenarioInfo);

		await LoadDataAsync<AudioLibraryData>(_audioLibraryInfo);

		await LoadTraitDataAsync(_sideTurretTraitInfo, "SideTurret");
		await LoadTraitDataAsync(_shipTraitInfo, "Ship");
		await LoadTraitDataAsync(_mainTurretTraitInfo, "MainTurret");
		await LoadTraitDataAsync(_combatDroneTraitInfo, "CombatDrone");
		await LoadTraitDataAsync(_itemDroneTraitInfo, "ItemDrone");
		await LoadDataAsync<ModuleData>(_moduleInfo);
		await LoadDataAsync<WeaponData>(_weaponInfo);
		await LoadDataAsync<PatternData>(_patternInfo);
		await LoadDataAsync<QuestData>(_questInfo);
		await LoadAchievementDataAsync();

		await LoadProjectileParamsAsync(); // New Load Call
		if (!string.IsNullOrEmpty(_upgradeJsonAddress))
			_upgradeJsonText = await LoadJsonTextAsync(_upgradeJsonAddress); // 심플하게 한줄로 처리

		await LoadIconSpritesAsync();
		await PreloadAllAssetsAsync();
	}
	#endregion

	#region Data Loading
	private async Task LoadDataAsync<T>(CsvAssetInfo info, Action<T> postProcess = null, Func<T, string> keySelector = null) where T : class
	{
		var data = await LoadCsvDataAsync<T>(info.CsvName);
		ProcessRecordDefaults(data, info.BasePath);
		if (postProcess != null)
		{
			foreach (var record in data)
				postProcess(record);
		}

		var idProp = typeof(T).GetProperty("ID");
		if (idProp != null || keySelector != null)
		{
			var dict = new Dictionary<string, T>();
			foreach (var record in data)
			{
				string key = keySelector != null ? keySelector(record) : idProp.GetValue(record) as string;
				if (!string.IsNullOrEmpty(key))
					dict[key] = record;
			}
			SetCache(dict);
		}
	}

	private async Task<List<T>> LoadListDataAsync<T>(CsvAssetInfo info) where T : class
	{
		var data = await LoadCsvDataAsync<T>(info.CsvName);
		ProcessRecordDefaults(data, info.BasePath);
		return data;
	}

	// TraitData는 카테고리별로 별도 관리 (기존 호환성 유지)
	private Dictionary<string, Dictionary<string, TraitData>> _traitDataByCategory = new Dictionary<string, Dictionary<string, TraitData>>();

	private async Task LoadTraitDataAsync(CsvAssetInfo info, string category)
	{
		var data = await LoadCsvDataAsync<TraitData>(info.CsvName);
		ProcessRecordDefaults(data, info.BasePath);
		_traitDataByCategory[category] = data.ToDictionary(d => d.ID);
	}

	private async Task LoadAchievementDataAsync()
	{
		var rawData = await LoadCsvDataAsync<AchievementData>(_achievementInfo.CsvName);
		var groupedData = rawData.GroupBy(d => d.ID);
		var dict = new Dictionary<string, AchievementData>();

		foreach (var group in groupedData)
		{
			var mainEntry = group.First();
			mainEntry.Rewards = new List<RewardData>();
			foreach (var row in group)
			{
				if (!string.IsNullOrEmpty(row.RewardType))
					mainEntry.AddReward(row.RewardType, row.RewardID, row.RewardValue);
			}
			dict[mainEntry.ID] = mainEntry;
		}
		SetCache(dict);
	}

	private async Task<List<T>> LoadCsvDataAsync<T>(string address) where T : class
	{
		if (string.IsNullOrEmpty(address))
		{
			Debug.LogError($"DataManager: Address is null or empty for type {typeof(T).Name}.");
			return new List<T>();
		}

		AsyncOperationHandle<TextAsset> handle = Addressables.LoadAssetAsync<TextAsset>(address);
		await handle.Task;

		if (handle.Status != AsyncOperationStatus.Succeeded)
		{
			Debug.LogError($"DataManager: Failed to load CSV: {address}. Error: {handle.OperationException?.Message}");
			Addressables.Release(handle);
			return new List<T>();
		}

		TextAsset csvAsset = handle.Result;
		List<T> records = new List<T>();

		try
		{
			using (var reader = new StringReader(csvAsset.text))
			using (var csv = new CsvReader(reader, new CsvConfiguration(CultureInfo.InvariantCulture)
			{
				HeaderValidated = null,
				MissingFieldFound = null
			}))
			{
				csv.Context.TypeConverterCache.AddConverter<bool>(new CustomBooleanConverter());
				records = csv.GetRecords<T>().ToList();
			}
		}
		catch (Exception e)
		{
			Debug.LogError($"DataManager: Error parsing CSV: {address}. Error: {e.Message}");
		}
		finally
		{
			Addressables.Release(handle);
		}
		return records;
	}
	#endregion

	#region Post-Processing
	private void PostProcessPlayerShip(PlayerShipData d) { d.ParseAssetReferences(); d.InitializeStats(); }
	private void PostProcessCombatDrone(CombatDroneData d) { d.ParseAssetReferences(); d.InitializeStats(); }
	private void PostProcessItemDrone(ItemDroneData d) { d.ParseAssetReferences(); d.InitializeStats(); }
	private void PostProcessTurret(TurretData d) { d.InitializeStats(); }
	private void PostProcessItem(ItemData d) { d.ParseAssetReferences(); }
	private void PostProcessProjectile(ProjectileData d) { d.ParseAssetReferences(); }
	#endregion

	#region Public API (기존 API 100% 호환)
	// Get single data
	public PlayerShipData GetPlayerShipData(string id) => GetFromCache<PlayerShipData>(id)?.Clone() as PlayerShipData;
	public CombatDroneData GetCombatDroneData(string id) => GetFromCache<CombatDroneData>(id)?.Clone() as CombatDroneData;
	public ItemDroneData GetItemDroneData(string id) => GetFromCache<ItemDroneData>(id)?.Clone() as ItemDroneData;
	public EnemyData GetEnemyData(string id)
	{
		return GetFromCache<EnemyData>(id);
	}

	public int GetStageIndex(string stageId)
	{
		var cache = GetOrCreateCache<StageData>();
		int index = 0;
		foreach (var key in cache.Keys)
		{
			if (key == stageId)
				return index;
			index++;
		}
		Debug.LogWarning($"DataManager: StageData for ID '{stageId}' not found. Returning index 0.");
		return 0;
	}
	public ProjectileData GetProjectileData(string id) => GetFromCache<ProjectileData>(id);
	public StageData GetStageData(string id) => GetFromCache<StageData>(id);
	public TurretData GetTurretData(string id) => GetFromCache<TurretData>(id)?.Clone() as TurretData;
	public ItemData GetItemData(string id) => GetFromCache<ItemData>(id);
	public AchievementData GetAchievementData(string id) => GetFromCache<AchievementData>(id);

	// Silent versions (no error log)
	public PlayerShipData TryGetPlayerShipData(string id) => GetFromCache<PlayerShipData>(id, false)?.Clone() as PlayerShipData;
	public CombatDroneData TryGetCombatDroneData(string id) => GetFromCache<CombatDroneData>(id, false)?.Clone() as CombatDroneData;
	public ItemDroneData TryGetItemDroneData(string id) => GetFromCache<ItemDroneData>(id, false)?.Clone() as ItemDroneData;
	public TurretData TryGetTurretData(string id) => GetFromCache<TurretData>(id, false)?.Clone() as TurretData;
	public ItemData TryGetItemData(string id) => GetFromCache<ItemData>(id, false);

	// Trait data (카테고리별)
	public TraitData GetSideTurretTraitData(string id) => GetTraitData("SideTurret", id);
	public TraitData GetShipTraitData(string id) => GetTraitData("Ship", id);
	public TraitData GetMainTurretTraitData(string id) => GetTraitData("MainTurret", id);
	public TraitData GetCombatDroneTraitData(string id) => GetTraitData("CombatDrone", id);
	public TraitData GetItemDroneTraitData(string id) => GetTraitData("ItemDrone", id);

	private TraitData GetTraitData(string category, string id)
	{
		if (_traitDataByCategory.TryGetValue(category, out var dict) && dict.TryGetValue(id, out var data))
			return data;
		Debug.LogError($"DataManager: TraitData for category '{category}', ID '{id}' not found!");
		return null;
	}

	// Get all data
	public IEnumerable<PlayerShipData> GetAllPlayerShipData() => GetAllFromCache<PlayerShipData>();
	public IEnumerable<CombatDroneData> GetAllCombatDroneData() => GetAllFromCache<CombatDroneData>();
	public IEnumerable<ItemDroneData> GetAllItemDroneData() => GetAllFromCache<ItemDroneData>();
	public IEnumerable<TurretData> GetAllTurretData() => GetAllFromCache<TurretData>();
	public IEnumerable<ItemData> GetAllItemData() => GetAllFromCache<ItemData>();
	public IEnumerable<AchievementData> GetAllAchievementData() => GetAllFromCache<AchievementData>();
	public IEnumerable<StageData> GetAllStageData() => GetAllFromCache<StageData>();

	// List-based data
	public List<ScenarioData> GetScenarioRules(string scenarioId) => _scenarioDataList.FindAll(rule => rule.ID == scenarioId);
	public List<UpgradeData> GetAllUpgradeData() => _upgradeDataList;
	// Module Data
	public IEnumerable<ModuleData> GetAllModuleData() => GetAllFromCache<ModuleData>();
	public ModuleData GetModuleData(string id, bool logError = true) => GetFromCache<ModuleData>(id, logError);
	// Weapon Data
	public IEnumerable<WeaponData> GetAllWeaponData() => GetAllFromCache<WeaponData>();
	public WeaponData GetWeaponData(string upgradeID, bool logError = true) => GetFromCache<WeaponData>(upgradeID, logError);
	public UpgradeData GetUpgradeData(string upgradeID) => _upgradeDataList.Find(data => data.ID == upgradeID);
	public IEnumerable<ItemGradeData> GetAllItemGradeDropChances() => GetAllFromCache<ItemGradeData>();
	public PatternData GetPatternData(string id, bool logError = true) => GetFromCache<PatternData>(id, logError);
	public IEnumerable<PatternData> GetAllPatternData() => GetAllFromCache<PatternData>();

	public QuestData GetQuestData(string id, bool logError = true) => GetFromCache<QuestData>(id, logError);
	public AudioLibraryData GetAudioLibraryData(string id, bool logError = true) => GetFromCache<AudioLibraryData>(id, logError);
	public IEnumerable<AudioLibraryData> GetAllAudioLibraryData() => GetAllFromCache<AudioLibraryData>();

	public ItemGradeData GetItemGradeStat(ItemController.ItemGrade grade)
	{
		var data = GetFromCache<ItemGradeData>(grade.ToString(), false);
		if (data == null)
			Debug.LogError($"DataManager: ItemGradeStat for Grade '{grade}' not found!");
		return data;
	}
	#endregion

	#region Prefab Management
	public void RegisterPooledAsset(string key, GameObject prefab)
	{
		if (!_prefabCache.ContainsKey(key))
			_prefabCache[key] = prefab;
		else
		{
			Debug.LogWarning($"DataManager: Prefab '{key}' already registered. Overwriting.");
			_prefabCache[key] = prefab;
		}
	}

	public void RegisterPooledAsset(GameObject prefab)
	{
		if (prefab == null)
		{
			Debug.LogWarning("DataManager: Attempted to register a null prefab.");
			return;
		}
		lock (_prefabCache)
		{
			if (_prefabCache.ContainsKey(prefab.name))
			{
				Debug.LogWarning($"DataManager: Prefab '{prefab.name}' already registered. Skipping.");
				return;
			}
			_prefabCache[prefab.name] = prefab;
		}
	}

	public Dictionary<string, GameObject> GetAllPrefabs() => _prefabCache;

	public GameObject InstantiatePrefab(string assetKey)
	{
		if (string.IsNullOrEmpty(assetKey))
		{
			Debug.LogError("DataManager: InstantiatePrefab called with empty assetKey.");
			return null;
		}
		if (_prefabCache.TryGetValue(assetKey, out GameObject prefab))
			return Instantiate(prefab);
		Debug.LogError($"DataManager: Prefab '{assetKey}' not found in cache.");
		return null;
	}

	public AudioClip GetAudioClip(string key)
	{
		if (string.IsNullOrEmpty(key)) return null;
		if (_audioCache.TryGetValue(key, out AudioClip clip)) return clip;

		// Fallback: If not in cache, try to load it on demand (not recommended for gameplay)
		Debug.LogWarning($"DataManager: AudioClip '{key}' not found in cache. This might cause a hiccup.");
		return null;
	}

	private async Task PreloadAllAssetsAsync() // Renamed from PreloadAllPrefabsAsync
	{
		var prefabTasks = new List<Task>();
		var audioTasks = new List<Task>();
		var prefabKeys = new HashSet<string>();
		var audioKeys = new HashSet<string>();

		void CollectAssets<T>() where T : class
		{
			foreach (var data in GetAllFromCache<T>())
			{
				var type = typeof(T);

				// Collect Prefabs
				var assetProp = type.GetProperty("Asset");
				if (assetProp != null)
				{
					var asset = assetProp.GetValue(data) as string;
					if (!string.IsNullOrEmpty(asset)) prefabKeys.Add(asset);
				}

				// Collect AudioClips
				PropertyInfo[] props = type.GetProperties();
				foreach (var prop in props)
				{
					if (prop.PropertyType == typeof(string) && prop.Name.Contains("Sound"))
					{
						var sound = prop.GetValue(data) as string;
						if (!string.IsNullOrEmpty(sound)) audioKeys.Add(sound);
					}
				}
			}
		}

		CollectAssets<PlayerShipData>();
		CollectAssets<CombatDroneData>();
		CollectAssets<ItemDroneData>();
		CollectAssets<EnemyData>();
		CollectAssets<ProjectileData>();
		CollectAssets<ItemData>();
		CollectAssets<PatternData>();
		CollectAssets<WeaponData>();
		CollectAssets<TurretData>();
		CollectAssets<AudioLibraryData>();
		CollectAssets<EnemyData>();

		foreach (var key in prefabKeys)
		{
			if (!_prefabCache.ContainsKey(key))
				prefabTasks.Add(LoadAndCachePrefabAsync(key));
		}

		foreach (var key in audioKeys)
		{
			if (!_audioCache.ContainsKey(key))
				audioTasks.Add(LoadAndCacheAudioClipAsync(key));
		}

		await Task.WhenAll(prefabTasks);
		await Task.WhenAll(audioTasks);

		Debug.Log($"DataManager: Preloaded {_prefabCache.Count} prefabs and {_audioCache.Count} audio clips.");
	}

	private async Task LoadAndCacheAudioClipAsync(string key)
	{
		AsyncOperationHandle<AudioClip> handle = Addressables.LoadAssetAsync<AudioClip>(key);
		await handle.Task;
		if (handle.Status == AsyncOperationStatus.Succeeded)
		{
			lock (_audioCache)
			{
				if (!_audioCache.ContainsKey(key))
					_audioCache[key] = handle.Result;
			}
		}
		else
		{
			Debug.LogError($"DataManager: Failed to load AudioClip '{key}'. Error: {handle.OperationException?.Message}");
		}
	}

	private async Task LoadAndCachePrefabAsync(string key)
	{
		AsyncOperationHandle<GameObject> handle = Addressables.LoadAssetAsync<GameObject>(key);
		await handle.Task;
		if (handle.Status == AsyncOperationStatus.Succeeded)
		{
			lock (_prefabCache)
			{
				if (!_prefabCache.ContainsKey(key))
					_prefabCache[key] = handle.Result;
			}
		}
		else
		{
			Debug.LogError($"DataManager: Failed to load prefab '{key}'. Error: {handle.OperationException?.Message}");
		}
	}
	#endregion

	#region Icon Loading
	public Sprite GetIconSprite(string iconName)
	{
		if (_loadedIconAtlas == null)
		{
			Debug.LogWarning("DataManager: Icon Atlas is not loaded.");
			return null;
		}
		Sprite sprite = _loadedIconAtlas.GetSprite(iconName);
		if (sprite == null)
			Debug.LogWarning($"DataManager: Icon sprite '{iconName}' not found.");
		return sprite;
	}

	private async Task LoadIconSpritesAsync()
	{
		if (string.IsNullOrEmpty(_iconAtlasAddress))
		{
			Debug.LogError("DataManager: Icon Atlas Address is not assigned.");
			return;
		}

		AsyncOperationHandle<SpriteAtlas> handle = Addressables.LoadAssetAsync<SpriteAtlas>(_iconAtlasAddress);
		await handle.Task;

		if (handle.Status == AsyncOperationStatus.Succeeded)
		{
			_loadedIconAtlas = handle.Result;
			Debug.Log($"DataManager: Loaded icon atlas. Sprite Count: {_loadedIconAtlas.spriteCount}");
		}
		else
		{
			Debug.LogError($"DataManager: Failed to load icon atlas. Error: {handle.OperationException?.Message}");
		}
	}
	#endregion

	#region Utility
	private void ProcessRecordDefaults<T>(IEnumerable<T> records, string basePath)
	{
		foreach (var record in records)
		{
			var type = typeof(T);
			var idProperty = type.GetProperty("ID");
			if (idProperty == null) continue;

			var idValue = idProperty.GetValue(record) as string;
			if (string.IsNullOrEmpty(idValue)) continue;

			var assetProperty = type.GetProperty("Asset");
			if (assetProperty != null && assetProperty.PropertyType == typeof(string))
			{
				var assetValue = assetProperty.GetValue(record) as string;
				if (string.IsNullOrEmpty(assetValue))
					assetValue = idValue;

				if (!string.IsNullOrEmpty(basePath))
				{
					string fullPath = $"{basePath}/{assetValue}";
					if (!Path.HasExtension(fullPath))
						fullPath += ".prefab";
					assetProperty.SetValue(record, fullPath);
				}
			}

			var iconProperty = type.GetProperty("Icon");
			if (iconProperty != null && iconProperty.PropertyType == typeof(string))
			{
				if (string.IsNullOrEmpty(iconProperty.GetValue(record) as string))
					iconProperty.SetValue(record, idValue);
			}

			// 3. Process Sound Properties
			PropertyInfo[] props = type.GetProperties();
			foreach (var prop in props)
			{
				if (prop.PropertyType == typeof(string) && (prop.Name.Contains("Sound") || prop.Name.Contains("ClipPath")))
				{
					var soundValue = prop.GetValue(record) as string;
					if (string.IsNullOrEmpty(soundValue)) continue;

					// If soundValue starts with "snd_", it's an ID to be resolved via AudioLibrary.
					if (soundValue.StartsWith("snd_") || soundValue.StartsWith("id_")) continue;

					// If soundValue already contains a '/', we trust it's a relative path from "Audio/"
					// We just need to ensure the final path is correct relative to the base "Audio"
					string fullPath = $"Audio/{soundValue}";
					if (!Path.HasExtension(fullPath)) fullPath += ".ogg";
					prop.SetValue(record, fullPath);
				}
			}
		}
	}
	#endregion

	#region Projectile Params Loading
	[SerializeField] private string _projectileParamsAddress = "Json/ProjectileParams.json";
	private Dictionary<string, string> _projectileParamCache = new Dictionary<string, string>();

	private async Task LoadProjectileParamsAsync()
	{
		AsyncOperationHandle<TextAsset> handle = Addressables.LoadAssetAsync<TextAsset>(_projectileParamsAddress);
		await handle.Task;

		if (handle.Status == AsyncOperationStatus.Succeeded)
		{
			try
			{
				var json = handle.Result.text;
				var dict = JsonConvert.DeserializeObject<Dictionary<string, JObject>>(json);
				if (dict != null)
				{
					foreach (var kvp in dict)
					{
						_projectileParamCache[kvp.Key] = kvp.Value.ToString(Formatting.None);
					}
				}
				Debug.Log($"DataManager: Loaded {_projectileParamCache.Count} projectile param presets.");
			}
			catch (Exception e)
			{
				Debug.LogError($"DataManager: Failed to parse ProjectileParams.json. Error: {e.Message}");
			}
			Addressables.Release(handle);
		}
		else
		{
			Debug.LogWarning($"DataManager: ProjectileParams.json not found at '{_projectileParamsAddress}'. Skipping.");
			// Not critical if missing, strictly speaking, but good to warn.
		}
	}

	public string GetProjectileParam(string key)
	{
		if (string.IsNullOrEmpty(key)) return null;
		if (_projectileParamCache.TryGetValue(key, out var json))
		{
			return json;
		}
		// Fallback: If not a key, maybe it's raw JSON?
		// Or just return the string as is (Behaviors will try to parse it).
		return key;
	}
	#endregion

	#region JSON Text Loading
	/// <summary>
	/// 캐싱된 Upgrade JSON 텍스트를 반환합니다.
	/// </summary>
	public string GetUpgradeJsonText() => _upgradeJsonText;

	/// <summary>
	/// Addressable 주소로 JSON 텍스트를 로드합니다.
	/// </summary>
	private async Task<string> LoadJsonTextAsync(string address)
	{
		if (string.IsNullOrEmpty(address)) return null;

		var handle = Addressables.LoadAssetAsync<TextAsset>(address);
		await handle.Task;

		if (handle.Status != AsyncOperationStatus.Succeeded)
		{
			Debug.LogWarning($"DataManager: JSON file not found at '{address}'.");
			return null;
		}

		string text = handle.Result.text;
		Addressables.Release(handle);
		return text;
	}
	#endregion
}
