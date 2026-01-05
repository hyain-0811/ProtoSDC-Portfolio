using UnityEngine;
using UnityEditor;
using System.Collections.Generic;
using System.Linq;
using ProtoSDC.Editor;

public class BalanceSimulatorWindow : EditorWindow
{
	[MenuItem("Tools/SDC/Balance Simulator (v5.5 - Horde Engine)")]
	public static void ShowWindow() => GetWindow<BalanceSimulatorWindow>("Balance Simulator");

	// --- Data Sources ---
	private List<ShipBrief> _ships;
	private List<TurretBrief> _fixedWeapons; // Main/Side slot data
	private List<WeaponBrief> _additionalWeapons; // All specialized weapons
	private List<UpgradeBrief> _upgrades;
	private List<ScenarioBrief> _scenarios;
	private List<DroneBrief> _drones;
	private Dictionary<string, ProjectileParamBrief> _projectileParams;
	private Dictionary<string, (string MovementParams, string SubProjectileID)> _projectileMovementParams;

	// --- Balancing Settings ---
	private float _testDuration = 1200f;

	// --- Selections ---
	private int _selectedScenarioIndex = 0;
	private int _selectedShipIndex = 0;
	private int _selectedMainTurretIndex = 0;
	private int _selectedSideTurretIndex = 0;
	private int _selectedDroneIndex = 0;

	// --- Dynamic Upgrades ---
	private Dictionary<string, int> _upgradeLevels = new Dictionary<string, int>();
	private List<string> _scenarioIDs;

	// --- Interactive UI State ---
	private bool _showHP = true;
	private bool _showPower = true;
	private bool _showHorde = true;
	private bool _showLimit = true;
	private bool _showLevel = true;
	private bool _showKills = true;
	private float _inspectTime = 0f;

	// --- Economy & Scaling States ---
	private int _difficultyIndex = 1;
	private float _currentLuck = 1f;

	// --- Foundational Constants (EXCLUSIVELY Synced from GameSettings) ---
	private float _baseExp = 1.0f;
	private float _expMultiplier = 1.0f;
	private float _baseDropRate = 0.3f;
	private float _dropRateMultiplier = 0.1f;
	private float _dropBonusPerLuck = 0.01f;
	private float _rarityGradeBonus = 0.1f;
	private float _rarityLuckBonus = 0.05f;

	private float _baseHealth = 10f;
	private float _healthMultiplier = 1.0f;
	private float _eliteHpMultiplier = 10.0f;
	private float _eliteExpMultiplier = 5.0f;

	private float _easyDropMult = 0.8f;
	private float _normalDropMult = 1.0f;
	private float _hardDropMult = 1.2f;

	// --- Critical Hit Settings (EV Calculation) ---
	private float _criticalBonusPerLuck = 0.005f;
	private float _baseCriticalChance = 0.05f;
	private float _maxCriticalChance = 0.5f;
	private float _criticalDamageMultiplier = 1.5f;

	// --- Advanced Growth Strategy ---
	private enum GrowthStrategy { Optimal, Lucky }
	private GrowthStrategy _currentStrategy = GrowthStrategy.Optimal;
	private List<int> _extraWeaponIndices = new List<int>();
	private const int MAX_EXTRA_SLOTS = 4;
	private int _maxOptimalWeapons = 4;

	private List<string> _upgradeHistory = new List<string>();
	private List<float> _upgradeTimes = new List<float>();

	// --- Simulation Cache ---
	private float[] _simEnemyHPs;
	private float[] _simDensities;
	private float[] _simMaxAlives;
	private float[] _simLevels;
	private float[] _simTotalKills;
	private float[] _simPlayerPowers; // Actual (Discrete) DPS
	private float[] _simExpectedPowers; // Potential (Theory) DPS
	private float _simMaxVal;
	private float _simMaxLevel;
	private float _simMaxKills;
	private int _simSeed = 42;
	private bool _isDirty = true;
	private const int SIM_STEPS = 150;
	private float _unitPhysicalRadius = 0.8f;
	private float _playAreaSize = 30f; // 플레이 영역 한 변 크기 (UI에서 조정 가능)

	private Vector2 _scrollPos;
	private Dictionary<string, int> _inspectUps = new Dictionary<string, int>();
	private List<int> _inspectExtraWeapons = new List<int>();
	private List<UpgradeBrief> _inspectPool = new List<UpgradeBrief>();
	private Vector2 _priorityScrollPos;
	private Vector2 _breakdownScrollPos;
	private List<UpgradeBrief> _filteredUpgrades = new List<UpgradeBrief>();

	private void OnEnable() => ReloadData();

	private void ReloadData()
	{
		_ships = SimulatorDataBridge.GetShips();
		_fixedWeapons = SimulatorDataBridge.GetTurrets();
		_additionalWeapons = SimulatorDataBridge.GetWeapons();
		_upgrades = SimulatorDataBridge.GetUpgrades();
		_scenarios = SimulatorDataBridge.GetScenarios();
		_drones = SimulatorDataBridge.GetDrones();
		_projectileParams = SimulatorDataBridge.GetProjectileParams();
		_projectileMovementParams = SimulatorDataBridge.GetProjectileMovementParams();

		_scenarioIDs = _scenarios.Select(s => s.ScenarioID).Distinct().ToList();

		RefreshFilteredUpgrades();
		_isDirty = true;
		Debug.Log("[Simulator] Data Reloaded - Stable Horde Core Active.");
	}

	private void RefreshFilteredUpgrades()
	{
		if (_upgrades == null) return;

		_filteredUpgrades = _upgrades.Where(u =>
			u.Attribute.Contains("Damage") ||
			u.Attribute.Contains("ReloadTime") ||
			u.Attribute.Contains("Amount") ||
			u.Attribute.Contains("Area") ||
			u.Attribute.Contains("Range") ||
			u.Attribute.Contains("Passive_") ||
			u.TargetType == "Weapon" ||
			u.TargetType == "PlayerShip"
		).ToList();

		foreach (var up in _filteredUpgrades)
			if (!_upgradeLevels.ContainsKey(up.ID)) _upgradeLevels[up.ID] = 0;
	}

	private void SyncFromGameSettings()
	{
		var settingsManager = Object.FindAnyObjectByType<GameSettingsManager>();

		if (settingsManager == null)
		{
			Debug.LogWarning("[Simulator] GameSettingsManager not found in scene. Attempting fallback to Prefab...");
			string prefabPath = "Assets/_Project/StaticAssets/Prefabs/Scenes/Game/GameManager.prefab";
			GameObject gmPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
			if (gmPrefab != null)
			{
				settingsManager = gmPrefab.GetComponentInChildren<GameSettingsManager>();
			}
		}

		if (settingsManager != null)
		{
			SerializedObject so = new SerializedObject(settingsManager);

			_baseDropRate = so.FindProperty("luckSettings.baseDropRate").floatValue;
			_dropBonusPerLuck = so.FindProperty("luckSettings.dropBonusPerLuck").floatValue;
			_currentLuck = so.FindProperty("luckSettings.currentLuck").floatValue;

			_baseExp = so.FindProperty("gradeDropSettings.baseExp").floatValue;
			_expMultiplier = so.FindProperty("gradeDropSettings.expMultiplier").floatValue;
			_rarityGradeBonus = so.FindProperty("gradeDropSettings.rarityGradeBonus").floatValue;
			_rarityLuckBonus = so.FindProperty("gradeDropSettings.rarityLuckBonus").floatValue;

			_baseHealth = so.FindProperty("enemyStatSettings.baseHealth").floatValue;
			_healthMultiplier = so.FindProperty("enemyStatSettings.healthMultiplier").floatValue;
			_eliteHpMultiplier = so.FindProperty("enemyStatSettings.eliteHealthMultiplier").floatValue;
			_eliteExpMultiplier = so.FindProperty("enemyStatSettings.eliteExpMultiplier").floatValue;

			_easyDropMult = so.FindProperty("difficultySettings.easyDropMult").floatValue;
			_normalDropMult = so.FindProperty("difficultySettings.normalDropMult").floatValue;
			_hardDropMult = so.FindProperty("difficultySettings.hardDropMult").floatValue;

			_criticalBonusPerLuck = so.FindProperty("luckSettings.criticalBonusPerLuck").floatValue;
			_baseCriticalChance = so.FindProperty("luckSettings.baseCriticalChance").floatValue;
			_maxCriticalChance = so.FindProperty("luckSettings.maxCriticalChance").floatValue;
			_criticalDamageMultiplier = so.FindProperty("luckSettings.criticalDamageMultiplier").floatValue;

			_unitPhysicalRadius = so.FindProperty("enemyStatSettings.unitPhysicalRadius").floatValue;

			_isDirty = true;
			Debug.Log($"[Simulator] Truth Synced from {(settingsManager.gameObject.scene.name == null ? "Prefab" : "Scene Reference")}");
		}
		else
		{
			Debug.LogError("[Simulator] Failed to find GameSettingsManager in Scene or Prefab.");
		}
	}

	private void ApplyToGameSettings()
	{
		var settingsManager = Object.FindAnyObjectByType<GameSettingsManager>();
		if (settingsManager == null)
		{
			string prefabPath = "Assets/_Project/StaticAssets/Prefabs/Scenes/Game/GameManager.prefab";
			GameObject gmPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
			if (gmPrefab != null) settingsManager = gmPrefab.GetComponentInChildren<GameSettingsManager>();
		}

		if (settingsManager != null)
		{
			Undo.RecordObject(settingsManager, "Simulator Balance Change");
			SerializedObject so = new SerializedObject(settingsManager);

			so.FindProperty("luckSettings.baseDropRate").floatValue = _baseDropRate;
			so.FindProperty("luckSettings.currentLuck").floatValue = _currentLuck;

			so.FindProperty("gradeDropSettings.baseExp").floatValue = _baseExp;
			so.FindProperty("gradeDropSettings.expMultiplier").floatValue = _expMultiplier;

			so.FindProperty("enemyStatSettings.baseHealth").floatValue = _baseHealth;
			so.FindProperty("enemyStatSettings.healthMultiplier").floatValue = _healthMultiplier;
			so.FindProperty("enemyStatSettings.eliteHealthMultiplier").floatValue = _eliteHpMultiplier;
			so.FindProperty("enemyStatSettings.eliteExpMultiplier").floatValue = _eliteExpMultiplier;

			so.FindProperty("difficultySettings.easyDropMult").floatValue = _easyDropMult;
			so.FindProperty("difficultySettings.normalDropMult").floatValue = _normalDropMult;
			so.FindProperty("difficultySettings.hardDropMult").floatValue = _hardDropMult;

			so.FindProperty("luckSettings.criticalBonusPerLuck").floatValue = _criticalBonusPerLuck;
			so.FindProperty("luckSettings.baseCriticalChance").floatValue = _baseCriticalChance;
			so.FindProperty("luckSettings.maxCriticalChance").floatValue = _maxCriticalChance;
			so.FindProperty("luckSettings.criticalDamageMultiplier").floatValue = _criticalDamageMultiplier;

			so.FindProperty("enemyStatSettings.unitPhysicalRadius").floatValue = _unitPhysicalRadius;

			so.ApplyModifiedProperties();
			EditorUtility.SetDirty(settingsManager);
			AssetDatabase.SaveAssets();

		}
	}

	private void OnGUI()
	{
		// 테마 배경색 설정
		Rect fullRect = new Rect(0, 0, position.width, position.height);
		EditorGUI.DrawRect(fullRect, new Color(0.12f, 0.12f, 0.12f, 1f));

		float stepTime = _testDuration / SIM_STEPS;
		int stepIdx = Mathf.Clamp(Mathf.RoundToInt(_inspectTime / stepTime), 0, SIM_STEPS);
		UpdateInspectUpgradeSnapshot(stepIdx);

		EditorGUILayout.BeginHorizontal();
		{
			EditorGUI.BeginChangeCheck();
			DrawSidebar();
			if (EditorGUI.EndChangeCheck()) _isDirty = true;

			DrawPriorityList();
			DrawMainView();
		}
		EditorGUILayout.EndHorizontal();

		// 전체 리로드 알림 (Dirty 상태일 때)
		if (_isDirty)
		{
			Rect infoRect = new Rect(position.width - 210, position.height - 30, 200, 25);
			EditorGUI.DrawRect(infoRect, new Color(0.8f, 0.2f, 0.2f, 0.6f));
			GUI.Label(infoRect, "  ⚠️ Data is Dirty. Recalculating...", EditorStyles.miniBoldLabel);
		}
	}

	private void DrawSidebar()
	{
		_scrollPos = EditorGUILayout.BeginScrollView(_scrollPos, GUILayout.Width(350), GUILayout.ExpandHeight(true));
		{
			EditorGUILayout.Space(5);
			_difficultyIndex = EditorGUILayout.Popup("Difficulty", _difficultyIndex, new string[] { "Easy", "Normal", "Hard" });
			_currentLuck = EditorGUILayout.Slider("Base Luck", _currentLuck, 0f, 100f);
			_testDuration = EditorGUILayout.Slider("Sim Duration (s)", _testDuration, 60, 3600);

			EditorGUILayout.Space(5);
			EditorGUILayout.LabelField("Economy Stats (Live Edit)", EditorStyles.miniBoldLabel);
			_baseExp = EditorGUILayout.FloatField("Base EXP", _baseExp);
			_expMultiplier = EditorGUILayout.FloatField("EXP Mult (Grade)", _expMultiplier);
			_hardDropMult = EditorGUILayout.FloatField("Hard Drop Mult", _hardDropMult);

			EditorGUILayout.Space();
			EditorGUILayout.LabelField("Critical (EV Settings)", EditorStyles.boldLabel);
			_criticalBonusPerLuck = EditorGUILayout.FloatField("Crit Bonus / Luck", _criticalBonusPerLuck);
			_baseCriticalChance = EditorGUILayout.Slider("Base Crit Chance", _baseCriticalChance, 0f, 1f);
			_maxCriticalChance = EditorGUILayout.Slider("Max Crit Chance", _maxCriticalChance, 0f, 1f);
			_criticalDamageMultiplier = EditorGUILayout.FloatField("Crit Damage Mult", _criticalDamageMultiplier);

			EditorGUILayout.Space(5);
			EditorGUILayout.LabelField("Drop Rates (Live Edit)", EditorStyles.miniBoldLabel);
			_baseDropRate = EditorGUILayout.FloatField("Base Drop Rate", _baseDropRate);
			_dropRateMultiplier = EditorGUILayout.FloatField("Drop Mult (Grade)", _dropRateMultiplier);
			_dropBonusPerLuck = EditorGUILayout.FloatField("Drop Bonus/Luck", _dropBonusPerLuck);

			EditorGUILayout.BeginHorizontal();
			GUI.backgroundColor = new Color(0.2f, 0.5f, 0.8f, 1f);
			if (GUILayout.Button("📥 SYNC FROM MGR", GUILayout.Height(30)))
			{
				SyncFromGameSettings();
				_isDirty = true;
			}
			GUI.backgroundColor = new Color(0.8f, 0.6f, 0.2f, 1f);
			if (GUILayout.Button("💾 APPLY TO MANAGER", GUILayout.Height(30)))
			{
				ApplyToGameSettings();
			}
			EditorGUILayout.EndHorizontal();
			GUI.backgroundColor = Color.white;

			EditorGUILayout.Space(10);
			EditorGUILayout.LabelField("Enemy Settings (Live Edit)", EditorStyles.boldLabel);
			if (_scenarioIDs != null && _scenarioIDs.Count > 0)
				_selectedScenarioIndex = EditorGUILayout.Popup("Scenario ID", _selectedScenarioIndex, _scenarioIDs.ToArray());

			_baseHealth = EditorGUILayout.FloatField("Base Health", _baseHealth);
			_healthMultiplier = EditorGUILayout.FloatField("Health Multiplier", _healthMultiplier);
			_eliteHpMultiplier = EditorGUILayout.FloatField("Elite HP Mult", _eliteHpMultiplier);
			_eliteExpMultiplier = EditorGUILayout.FloatField("Elite EXP Mult", _eliteExpMultiplier);

			EditorGUILayout.Space(2);
			EditorGUILayout.LabelField("Physics (Live Edit)", EditorStyles.miniBoldLabel);
			_unitPhysicalRadius = EditorGUILayout.FloatField("Unit Physical Radius", _unitPhysicalRadius);
			_playAreaSize = EditorGUILayout.Slider("Play Area Size", _playAreaSize, 10f, 100f);

			EditorGUILayout.Space(10);
			EditorGUILayout.LabelField("Loadout Selection", EditorStyles.boldLabel);
			if (_ships != null)
			{
				int oldIdx = _selectedShipIndex;
				_selectedShipIndex = EditorGUILayout.Popup("Ship", _selectedShipIndex, _ships.Select(s => s.Name).ToArray());
				if (oldIdx != _selectedShipIndex) RefreshFilteredUpgrades();
			}
			if (_fixedWeapons != null)
			{
				_selectedMainTurretIndex = EditorGUILayout.Popup("Main Turret", _selectedMainTurretIndex, _fixedWeapons.Select(t => t.Name).ToArray());
				_selectedSideTurretIndex = EditorGUILayout.Popup("Side Turret", _selectedSideTurretIndex, _fixedWeapons.Select(t => t.Name).ToArray());
			}
			if (_drones != null)
				_selectedDroneIndex = EditorGUILayout.Popup("Drone", _selectedDroneIndex, _drones.Select(d => d.Name).ToArray());

			EditorGUILayout.Space(5);
			string[] weaponOptions = new string[] { "- None -" }.Concat(_additionalWeapons.Select(w => w.Name)).ToArray();
			for (int i = 0; i < MAX_EXTRA_SLOTS; i++)
			{
				if (_extraWeaponIndices.Count <= i) _extraWeaponIndices.Add(0);
				_extraWeaponIndices[i] = EditorGUILayout.Popup($"Extra Slot {i + 1}", _extraWeaponIndices[i], weaponOptions);
			}

			EditorGUILayout.Space(10);
			EditorGUILayout.LabelField("Growth Strategy", EditorStyles.boldLabel);
			_currentStrategy = (GrowthStrategy)EditorGUILayout.EnumPopup("Strategy Mode", _currentStrategy);
			if (_currentStrategy == GrowthStrategy.Optimal)
			{
				_maxOptimalWeapons = EditorGUILayout.IntSlider("Max Weapons (Optimal)", _maxOptimalWeapons, 0, 4);
				GUI.backgroundColor = new Color(0.2f, 0.7f, 1f, 1f);
				if (GUILayout.Button("🎲 다른 경우의 수 시뮬레이션 (Seed 변경)", GUILayout.Height(25)))
				{
					_simSeed = UnityEngine.Random.Range(0, 99999);
					_isDirty = true;
				}
				GUI.backgroundColor = Color.white;
			}

			EditorGUILayout.Space(10);
			EditorGUILayout.LabelField("Database (CSV) Sources", EditorStyles.boldLabel);
			GUI.backgroundColor = new Color(0.3f, 0.8f, 0.3f, 1f);
			if (GUILayout.Button("🔄 RELOAD ALL CSV DATA", GUILayout.Height(30)))
			{
				ReloadData();
				_isDirty = true;
			}
			GUI.backgroundColor = Color.white;

			EditorGUILayout.Space(5);
			string csvPathRoot = "Assets/_Project/AddressableAssets/GameData/Csv/";
			string[] targetCsvs = { "UpgradeData.csv", "Weapons.csv", "Enemies.csv", "Scenarios.csv", "Ships.csv", "Turrets.csv", "CombatDrones.csv" };
			foreach (var csv in targetCsvs)
			{
				if (GUILayout.Button($"📄 {csv}", EditorStyles.linkLabel))
				{
					var asset = AssetDatabase.LoadAssetAtPath<TextAsset>(csvPathRoot + csv);
					if (asset != null) AssetDatabase.OpenAsset(asset);
				}
			}

			EditorGUILayout.Space(5);
			var currentScenario = GetScenarioAtTime(0);
			EditorGUILayout.LabelField($"[Sync] MaxAlive: {currentScenario.MaxAlive}, Spawn: {currentScenario.SpawnInterval}s", EditorStyles.miniLabel);
		}
		EditorGUILayout.EndScrollView();
	}

	private void DrawMainView()
	{
		EditorGUILayout.BeginVertical(GUILayout.ExpandWidth(true), GUILayout.ExpandHeight(true));
		{
			// 1. Graph (Full View Width & Expanded Height)
			Rect graphRect = GUILayoutUtility.GetRect(200, 350, GUILayout.ExpandWidth(true), GUILayout.ExpandHeight(true));
			DrawUnifiedGraph(graphRect);

			EditorGUILayout.Space(5);

			// 2. Series Toggles (Directly below graph)
			EditorGUILayout.BeginHorizontal(EditorStyles.helpBox);
			{
				GUILayout.Label("Series Display:", GUILayout.Width(100));
				_showHP = EditorGUILayout.ToggleLeft("Enemy HP", _showHP, GUILayout.Width(100));
				_showPower = EditorGUILayout.ToggleLeft("Player Power", _showPower, GUILayout.Width(110));
				_showHorde = EditorGUILayout.ToggleLeft("Horde Density", _showHorde, GUILayout.Width(110));
				_showLevel = EditorGUILayout.ToggleLeft("Level Curve", _showLevel, GUILayout.Width(110));
				_showLimit = EditorGUILayout.ToggleLeft("MaxLimit", _showLimit, GUILayout.Width(110));
				_showKills = EditorGUILayout.ToggleLeft("Total Kills", _showKills, GUILayout.Width(110));
			}
			EditorGUILayout.EndHorizontal();

			EditorGUILayout.BeginHorizontal();
			_inspectTime = GUILayout.HorizontalSlider(_inspectTime, 0f, _testDuration, GUILayout.ExpandWidth(true));
			GUILayout.Label($"{(int)(_inspectTime / 60)}m {(_inspectTime % 60):00}s", GUILayout.Width(60));
			EditorGUILayout.EndHorizontal();

			EditorGUILayout.Space(5);
			DrawLoadoutBreakdown(_inspectTime);
		}
		EditorGUILayout.EndVertical();
	}

	private void DrawLoadoutBreakdown(float time)
	{
		if (_ships == null || _ships.Count == 0 || _fixedWeapons == null) return;

		var ups = new Dictionary<string, int>(_inspectUps);
		// Lucky 모드: UI에서 선택한 무기 사용, Optimal 모드: 시뮬레이션 결과 사용
		var extraWeapons = _currentStrategy == GrowthStrategy.Lucky
			? new List<int>(_extraWeaponIndices)
			: new List<int>(_inspectExtraWeapons);
		var inspectRule = GetScenarioAtTime(time);
		float hp = GetEnemyHPAtTime(time);

		float luck = GetFinalValueSim("PlayerShip", "Passive_LuckBonus", _currentLuck, ups);
		float critMul = GetFinalValueSim("PlayerShip", "Passive_CritDamageMult", _criticalDamageMultiplier, ups);
		float finalCritChance = GameUtils.GetFinalCriticalChance(_baseCriticalChance, luck, _criticalBonusPerLuck, _maxCriticalChance);
		float critExpectation = 1f + (finalCritChance * (critMul - 1f));

		// 데이터 수집
		var weaponsData = new List<(string Name, float Exp, float Act, float Ratio, float Amt)>();

		void AddWeaponData(string name, string id, string projectileID, float dmg, float rel, float amt)
		{
			float exp = GetWeaponEfficiency(id, projectileID, dmg, amt, rel, critExpectation, inspectRule.MaxAlive, hp, ups, true);
			float act = GetWeaponEfficiency(id, projectileID, dmg, amt, rel, critExpectation, inspectRule.MaxAlive, hp, ups, false);
			float ratio = (exp > 0) ? (act / exp) * 100f : 0f;
			weaponsData.Add((name, exp, act, ratio, amt));
		}

		// 1. Main Turret
		var ship = _ships[_selectedShipIndex];
		var mainTurret = _fixedWeapons[_selectedMainTurretIndex];
		AddWeaponData($"[Main] {mainTurret.Name}", mainTurret.ID, mainTurret.ProjectileID, GetFinalValueSim("MainTurret", "Damage", mainTurret.Damage, ups), GetFinalValueSim("MainTurret", "ReloadTime", mainTurret.ReloadTime, ups), GetFinalValueSim("MainTurret", "Amount", ship.MainTurretCount, ups));

		// 2. Side Turret
		var sideTurret = _fixedWeapons[_selectedSideTurretIndex];
		AddWeaponData($"[Side] {sideTurret.Name}", sideTurret.ID, sideTurret.ProjectileID, GetFinalValueSim("SideTurret", "Damage", sideTurret.Damage, ups), GetFinalValueSim("SideTurret", "ReloadTime", sideTurret.ReloadTime, ups), GetFinalValueSim("SideTurret", "Amount", ship.SideTurretCount, ups));

		// 3. Drone
		if (_drones != null && _drones.Count > 0)
		{
			var drone = _drones[_selectedDroneIndex];
			AddWeaponData($"[Drone] {drone.Name}", drone.ID, drone.ProjectileID, GetFinalValueSim("CombatDrone", "Damage", drone.Damage, ups), GetFinalValueSim("CombatDrone", "ReloadTime", drone.ReloadTime, ups), GetFinalValueSim("CombatDrone", "Amount", 1f, ups));
		}

		// 4. Extras
		foreach (int idx in extraWeapons)
		{
			if (idx <= 0) continue;
			var data = _additionalWeapons[idx - 1];
			AddWeaponData(data.Name, data.ID, data.ProjectileID, GetFinalValueSim(data.ID, "Damage", data.BaseDamage, ups), GetFinalValueSim(data.ID, "ReloadTime", data.ReloadTime, ups), GetFinalValueSim(data.ID, "Amount", 1f, ups));
		}

		// UI 렌더링 (Transposed Table with Fixed Headers)
		EditorGUILayout.BeginVertical(EditorStyles.helpBox);
		{
			EditorGUILayout.LabelField("⚔ LOADOUT DPS BREAKDOWN (At Selected Time)", EditorStyles.boldLabel);

			float rowH = 22f;
			float labelW = 110f;
			float columnW = 140f;
			var headerStyle = new GUIStyle(EditorStyles.toolbarButton) { alignment = TextAnchor.MiddleLeft, fixedHeight = rowH, fontStyle = FontStyle.Bold };
			var cellStyle = new GUIStyle(EditorStyles.label) { alignment = TextAnchor.MiddleLeft, fixedHeight = rowH, padding = new RectOffset(5, 5, 0, 0) };

			EditorGUILayout.BeginHorizontal();
			{
				// [V1.8] 항목 컬럼 고정 (왼쪽 - 스크롤 외부)
				EditorGUILayout.BeginVertical(GUILayout.Width(labelW));
				{
					EditorGUILayout.LabelField("Metric", headerStyle, GUILayout.Width(labelW));
					EditorGUILayout.LabelField("Amount", cellStyle, GUILayout.Width(labelW));
					EditorGUILayout.LabelField("Expect DPS", cellStyle, GUILayout.Width(labelW));
					EditorGUILayout.LabelField("Actual DPS", cellStyle, GUILayout.Width(labelW));
					EditorGUILayout.LabelField("Efficiency", cellStyle, GUILayout.Width(labelW));
				}
				EditorGUILayout.EndVertical();

				// [V1.8] 값 컬럼 (우측 - 가로 스크롤 영역)
				_breakdownScrollPos = EditorGUILayout.BeginScrollView(_breakdownScrollPos, GUILayout.Height(rowH * 5 + 20)); // 헤더 + 4행 + 여백
				{
					EditorGUILayout.BeginHorizontal();
					foreach (var weapon in weaponsData)
					{
						EditorGUILayout.BeginVertical(GUILayout.Width(columnW));
						{
							// Header (Weapon Name)
							EditorGUILayout.LabelField(weapon.Name, headerStyle, GUILayout.Width(columnW));

							// Value Rows
							GUI.color = Color.white;
							EditorGUILayout.LabelField($"{weapon.Amt:F0}", cellStyle, GUILayout.Width(columnW));

							GUI.color = Color.cyan;
							EditorGUILayout.LabelField($"{weapon.Exp:F1}", cellStyle, GUILayout.Width(columnW));

							GUI.color = new Color(0.4f, 0.7f, 1f); // Sky Blue (Player Theme)
							EditorGUILayout.LabelField($"{weapon.Act:F1}", cellStyle, GUILayout.Width(columnW));

							GUI.color = weapon.Ratio > 99f ? Color.green : (weapon.Ratio > 50f ? Color.yellow : new Color(1f, 0.4f, 0.4f)); // Salmon Red (Enemy/Critical Theme)
							EditorGUILayout.LabelField($"{weapon.Ratio:F0}%", cellStyle, GUILayout.Width(columnW));

							GUI.color = Color.white;
						}
						EditorGUILayout.EndVertical();

						// 수직 구분선 효과
						Rect lineRect = GUILayoutUtility.GetLastRect();
						EditorGUI.DrawRect(new Rect(lineRect.xMax - 1, lineRect.y, 1, lineRect.height), new Color(1, 1, 1, 0.1f));
					}
					EditorGUILayout.EndHorizontal();
				}
				EditorGUILayout.EndScrollView();
			}
			EditorGUILayout.EndHorizontal();
		}
		EditorGUILayout.EndVertical();
	}


	private void DrawUnifiedGraph(Rect totalRect)
	{
		// 배경 및 테두리 (Rich Aesthetics)
		EditorGUI.DrawRect(totalRect, new Color(0.08f, 0.08f, 0.08f, 1f));
		GUI.Box(totalRect, "");
		GUI.Label(new Rect(totalRect.x + 10, totalRect.y + 5, 400, 25), "📊 BALANCE ANALYZER: DIGITAL TWIN ENGINE", EditorStyles.boldLabel);

		Rect rect = new Rect(totalRect.x + 60, totalRect.y + 45, totalRect.width - 150, totalRect.height - 85);

		// [V1.9] 그래프 영역 마우스 상호작용 (커서 이동)
		if (Event.current.type == EventType.MouseDown || Event.current.type == EventType.MouseDrag)
		{
			if (rect.Contains(Event.current.mousePosition))
			{
				float localX = Event.current.mousePosition.x - rect.x;
				_inspectTime = Mathf.Clamp((localX / rect.width) * _testDuration, 0, _testDuration);
				Repaint();
				GUI.changed = true;
			}
		}

		if (Event.current.type != EventType.Repaint) return;

		if (_isDirty || _simEnemyHPs == null || _simEnemyHPs.Length != SIM_STEPS + 1)
		{
			RunSimulationEngine();
			_isDirty = false;
		}

		// 그리드 시스템 배경
		DrawGraphBackground(rect);

		float stepTime = _testDuration / SIM_STEPS;
		DrawGraphBasics(rect, _simMaxVal, _simMaxLevel, _simMaxKills);

		// 범례 (Legend) 상단 배치
		DrawLegend(new Rect(rect.x, totalRect.y + 25, rect.width, 20));

		if (_showHorde)
		{
			// [V1.8] 호드 밀도 (Salmon Red - 적 계통)
			Handles.color = new Color(1f, 0.4f, 0.4f, 0.4f);
			for (int i = 0; i < SIM_STEPS; i++)
			{
				float x1 = rect.x + (rect.width * i / (float)SIM_STEPS);
				float x2 = rect.x + (rect.width * (i + 1) / (float)SIM_STEPS);
				float h1 = rect.yMax - (rect.height * (_simDensities[i] / _simMaxVal));
				float h2 = rect.yMax - (rect.height * (_simDensities[i + 1] / _simMaxVal));
				Handles.DrawAAConvexPolygon(new Vector3[] {
						new Vector3(x1, rect.yMax, 0),
						new Vector3(x1, h1, 0),
						new Vector3(x2, h2, 0),
						new Vector3(x2, rect.yMax, 0)
					});
			}
		}

		if (_showLimit)
		{
			Handles.color = new Color(1f, 0.6f, 0f, 0.8f);
			for (int i = 0; i < SIM_STEPS; i++)
			{
				float x1 = rect.x + (rect.width * i / (float)SIM_STEPS);
				float x2 = rect.x + (rect.width * (i + 1) / (float)SIM_STEPS);
				float y1 = rect.yMax - (rect.height * (_simMaxAlives[i] / _simMaxVal));
				float y2 = rect.yMax - (rect.height * (_simMaxAlives[i + 1] / _simMaxVal));
				Handles.DrawDottedLine(new Vector3(x1, y1, 0), new Vector3(x2, y2, 0), 2f);
			}
		}

		if (_showHP)
		{
			Handles.color = Color.red;
			for (int i = 0; i < SIM_STEPS; i++)
			{
				float x1 = rect.x + (rect.width * i / (float)SIM_STEPS);
				float x2 = rect.x + (rect.width * (i + 1) / (float)SIM_STEPS);
				float y1 = rect.yMax - (rect.height * (_simEnemyHPs[i] / _simMaxVal));
				float y2 = rect.yMax - (rect.height * (_simEnemyHPs[i + 1] / _simMaxVal));
				Handles.DrawLine(new Vector3(x1, y1, 0), new Vector3(x2, y2, 0));
			}
		}

		if (_showPower)
		{
			// [V1.8] 기대 DPS (Cyan - 플레이어 계통)
			Handles.color = Color.cyan;
			for (int i = 0; i < SIM_STEPS; i++)
			{
				float x1 = rect.x + (rect.width * i / (float)SIM_STEPS);
				float x2 = rect.x + (rect.width * (i + 1) / (float)SIM_STEPS);
				float y1 = rect.yMax - (rect.height * (_simExpectedPowers[i] / _simMaxVal));
				float y2 = rect.yMax - (rect.height * (_simExpectedPowers[i + 1] / _simMaxVal));
				Handles.DrawLine(new Vector3(x1, y1, 0), new Vector3(x2, y2, 0));
			}

			// [V1.8] 실질 DPS (Sky Blue - 플레이어 계통)
			Handles.color = new Color(0.4f, 0.7f, 1f, 0.9f);
			for (int i = 0; i < SIM_STEPS; i++)
			{
				float x1 = rect.x + (rect.width * i / (float)SIM_STEPS);
				float x2 = rect.x + (rect.width * (i + 1) / (float)SIM_STEPS);
				float y1 = rect.yMax - (rect.height * (_simPlayerPowers[i] / _simMaxVal));
				float y2 = rect.yMax - (rect.height * (_simPlayerPowers[i + 1] / _simMaxVal));
				Handles.DrawLine(new Vector3(x1, y1, 0), new Vector3(x2, y2, 0));
			}
		}

		if (_showLevel)
		{
			Handles.color = Color.green;
			for (int i = 0; i < SIM_STEPS; i++)
			{
				float x1 = rect.x + (rect.width * i / (float)SIM_STEPS);
				float x2 = rect.x + (rect.width * (i + 1) / (float)SIM_STEPS);
				float y1 = rect.yMax - (rect.height * (_simLevels[i] / _simMaxLevel));
				float y2 = rect.yMax - (rect.height * (_simLevels[i + 1] / _simMaxLevel));
				Handles.DrawLine(new Vector3(x1, y1, 0), new Vector3(x2, y2, 0));
			}
		}

		if (_showKills)
		{
			Handles.color = Color.yellow;
			for (int i = 0; i < SIM_STEPS; i++)
			{
				float x1 = rect.x + (rect.width * i / (float)SIM_STEPS);
				float x2 = rect.x + (rect.width * (i + 1) / (float)SIM_STEPS);
				float y1 = rect.yMax - (rect.height * (_simTotalKills[i] / _simMaxKills));
				float y2 = rect.yMax - (rect.height * (_simTotalKills[i + 1] / _simMaxKills));
				Handles.DrawLine(new Vector3(x1, y1, 0), new Vector3(x2, y2, 0));
			}
		}

		float inspectX = rect.x + (rect.width * (_inspectTime / _testDuration));

		// [Milestone Monitoring] - 업그레이드 발생 시점 추적
		for (int i = 0; i < _upgradeTimes.Count; i++)
		{
			float ut = _upgradeTimes[i];
			float ux = rect.x + (rect.width * (ut / _testDuration));
			Handles.color = new Color(1f, 1f, 1f, 0.15f);
			Handles.DrawLine(new Vector3(ux, rect.y, 0), new Vector3(ux, rect.yMax, 0));

			// 인스펙터 선 근처라면 텍스트 강조 표시
			if (Mathf.Abs(ux - inspectX) < 15f)
			{
				Handles.color = new Color(1f, 0.8f, 0f, 0.6f);
				Handles.DrawLine(new Vector3(ux, rect.y, 0), new Vector3(ux, rect.yMax, 0));
				GUI.color = new Color(1f, 0.8f, 0f, 1f);
				// 하단에서 위로 쌓이도록 위치 조정 (상단 정보창과 겹침 방지)
				float labelY = rect.yMax - 25 - (i % 6) * 16;
				GUI.Label(new Rect(ux + 3, labelY, 300, 20), $"📌 {_upgradeHistory[i]}", EditorStyles.miniLabel);
			}
		}

		Handles.color = Color.white;
		Handles.DrawLine(new Vector3(inspectX, rect.y, 0), new Vector3(inspectX, rect.yMax, 0));

		var inspectRule = GetScenarioAtTime(_inspectTime);
		var insHp = GetEnemyHPAtTime(_inspectTime);
		int stepIdx = Mathf.Clamp(Mathf.RoundToInt(_inspectTime / stepTime), 0, SIM_STEPS);
		var insDensity = _simDensities[stepIdx];
		var insLevel = _simLevels[stepIdx];
		var insKills = _simTotalKills[stepIdx];
		var insPower = _simPlayerPowers[stepIdx];
		var insExpected = _simExpectedPowers[stepIdx];

		// 실시간 정보창 (Tooltip Style)
		Rect boxRect = new Rect(inspectX + 5, rect.y + 10, 200, 160);

		if (inspectX > rect.xMax - 190) boxRect.x = inspectX - 185;

		EditorGUI.DrawRect(boxRect, new Color(0.15f, 0.15f, 0.15f, 0.85f));
		GUI.Box(boxRect, "", (GUIStyle)"helpbox");

		// [V1.8] 수정: GUILayout 대신 Raw GUI 사용으로 레이아웃 불일치 오류 해결
		float py = boxRect.y + 5;
		float lineH = 18f;
		var richStyle = new GUIStyle(EditorStyles.label) { richText = true };

		GUI.Label(new Rect(boxRect.x + 8, py, 180, lineH), $"<b><color=yellow>⏱ Time: {(_inspectTime / 60):F0}m {(_inspectTime % 60):F0}s</color></b>", richStyle); py += 22;
		GUI.Label(new Rect(boxRect.x + 8, py, 180, lineH), $"<color=#FF4444>❤ Enemy HP: {insHp:F1}</color>", richStyle); py += lineH;
		GUI.Label(new Rect(boxRect.x + 8, py, 180, lineH), $"<color=cyan>⚔ Expect DPS: {insExpected:F1}</color>", richStyle); py += lineH;
		GUI.Label(new Rect(boxRect.x + 8, py, 180, lineH), $"<color=#66AAFF>⚔ Actual DPS: {insPower:F1}</color>", richStyle); py += lineH;
		GUI.Label(new Rect(boxRect.x + 8, py, 180, lineH), $"<color=#FF7777>👾 Horde: {insDensity:F1} / {inspectRule.MaxAlive}</color>", richStyle); py += lineH;
		GUI.Label(new Rect(boxRect.x + 8, py, 180, lineH), $"<color=yellow>💀 Total Kills: {insKills:N0}</color>", richStyle); py += lineH;
		GUI.Label(new Rect(boxRect.x + 8, py, 180, lineH), $"<color=green>⭐ Level: Lv.{insLevel:F0}</color>", richStyle);
		GUI.color = Color.white;
	}

	private void DrawGraphBackground(Rect rect)
	{
		// 다크 그래디언트 효과 모방
		for (int i = 0; i < 10; i++)
		{
			float alpha = 0.05f * (1f - i / 10f);
			EditorGUI.DrawRect(new Rect(rect.x, rect.y + (rect.height * i / 10f), rect.width, rect.height / 10f), new Color(1, 1, 1, alpha));
		}
		EditorGUI.DrawRect(rect, new Color(0, 0, 0, 0.2f));
	}

	private void DrawLegend(Rect r)
	{
		float x = r.x;
		DrawLegendItem(ref x, r.y, Color.red, "Enemy HP");
		DrawLegendItem(ref x, r.y, Color.cyan, "Expect DPS");
		DrawLegendItem(ref x, r.y, new Color(0.4f, 0.7f, 1f), "Actual DPS");
		DrawLegendItem(ref x, r.y, new Color(1f, 0.4f, 0.4f), "Horde Density");
		DrawLegendItem(ref x, r.y, Color.yellow, "Total Kills");
	}

	private void DrawLegendItem(ref float x, float y, Color c, string label)
	{
		GUI.color = c;
		GUI.DrawTexture(new Rect(x, y + 6, 10, 10), EditorGUIUtility.whiteTexture);
		GUI.color = Color.white;
		GUI.Label(new Rect(x + 14, y, 100, 20), label, EditorStyles.miniLabel);
		x += 110;
	}

	private void DrawPriorityList()
	{
		float stepTime = _testDuration / SIM_STEPS;
		int stepIdx = Mathf.Clamp(Mathf.RoundToInt(_inspectTime / stepTime), 0, SIM_STEPS);
		float inspectDensity = (_simDensities != null && stepIdx < _simDensities.Length) ? _simDensities[stepIdx] : 0f;
		float inspectHP = (_simEnemyHPs != null && stepIdx < _simEnemyHPs.Length) ? _simEnemyHPs[stepIdx] : 100f;

		EditorGUILayout.BeginVertical(GUILayout.Width(350), GUILayout.ExpandHeight(true));
		{
			EditorGUILayout.LabelField("🔥 LIVE UPGRADE PRIORITY (Full List)", EditorStyles.boldLabel);

			// Header
			EditorGUILayout.BeginHorizontal(EditorStyles.toolbar);
			EditorGUILayout.LabelField("Rank", GUILayout.Width(35));
			EditorGUILayout.LabelField("Upgrade Name", GUILayout.Width(150));
			EditorGUILayout.LabelField("Efficiency", GUILayout.Width(80));
			EditorGUILayout.EndHorizontal();

			_priorityScrollPos = EditorGUILayout.BeginScrollView(_priorityScrollPos, EditorStyles.helpBox);
			{
				if (_upgrades == null || _upgrades.Count == 0)
				{
					EditorGUILayout.LabelField("No upgrade data loaded.");
				}
				else
				{
					// 현재 UI 설정 기반 가상 스탯 구성
					var ups = new Dictionary<string, int>(_inspectUps);
					var extraWeapons = new List<int>(_inspectExtraWeapons);
					var inspectRule = GetScenarioAtTime(_inspectTime);

					// [V1.8] 수정: 우선순위 리스트는 적 처치 상태에 영향을 받지 않도록
					// 이론적 기대 화력(isExpected: true)과 표준 밀도를 기준으로 점수를 매김.
					float baseDPS = GetTotalDPS(ups, extraWeapons, inspectRule.MaxAlive, inspectHP, true);
					float safetyBaseDPS = Mathf.Max(0.001f, baseDPS);

					var scoredList = _upgrades.Select(u =>
					{
						bool isMax = false;
						if (u.TargetType == "Weapon")
						{
							int wIdx = _additionalWeapons.FindIndex(w => w.ID == u.Attribute);
							if (wIdx >= 0 && extraWeapons.Contains(wIdx + 1)) isMax = true;
						}
						else
						{
							if (ups.ContainsKey(u.ID) && ups[u.ID] >= u.MaxLevel) isMax = true;
						}

						if (isMax)
						{
							return new { Upgrade = u, Score = -1.0f, Status = "[MAX]", IsMax = true };
						}

						float score = 1.0f;
						if (u.TargetType == "Weapon")
						{
							int wIdx = _additionalWeapons.FindIndex(w => w.ID == u.Attribute);
							if (wIdx >= 0)
							{
								extraWeapons.Add(wIdx + 1);
								score = GetTotalDPS(ups, extraWeapons, inspectRule.MaxAlive, inspectHP, true) / safetyBaseDPS;
								extraWeapons.RemoveAt(extraWeapons.Count - 1);
							}
						}
						else
						{
							if (!ups.ContainsKey(u.ID)) ups[u.ID] = 0;
							ups[u.ID]++;
							score = GetTotalDPS(ups, extraWeapons, inspectRule.MaxAlive, inspectHP, true) / safetyBaseDPS;
							ups[u.ID]--;
							if (ups.ContainsKey(u.ID) && ups[u.ID] == 0) ups.Remove(u.ID);
						}

						float ratio = score - 1.0f;
						string status = ratio > 0.0001f ? $"+{ratio * 100:F1}%" : "0%";
						return new { Upgrade = u, Score = score, Status = status, IsMax = false };
					})
					.OrderByDescending(x => x.Score)
					.ToList();

					int rank = 1;
					foreach (var entry in scoredList)
					{
						EditorGUILayout.BeginHorizontal();

						// 순위별 색상 및 상태에 따른 색상
						if (entry.IsMax) GUI.color = Color.gray;
						else if (entry.Score > 1.0001f) GUI.color = Color.cyan; // 효율적인 것만 청색 강조
						else GUI.color = Color.gray;

						EditorGUILayout.LabelField(entry.IsMax ? "-" : $"{rank}.", GUILayout.Width(25));
						EditorGUILayout.LabelField($"{entry.Upgrade.Name}", GUILayout.Width(150));
						EditorGUILayout.LabelField(entry.Status, EditorStyles.boldLabel, GUILayout.Width(80));

						EditorGUILayout.EndHorizontal();
						GUI.color = Color.white;
						if (!entry.IsMax) rank++;
					}
				}
			}
			EditorGUILayout.EndScrollView();
		}
		EditorGUILayout.EndVertical();
	}

	private void DrawGraphBasics(Rect rect, float maxVal, float maxLevel, float maxKills)
	{
		Handles.color = new Color(0.3f, 0.3f, 0.3f, 0.5f);
		Handles.DrawLine(new Vector3(rect.x, rect.y, 0), new Vector3(rect.x, rect.yMax, 0));
		Handles.DrawLine(new Vector3(rect.xMax, rect.y, 0), new Vector3(rect.xMax, rect.yMax, 0));
		Handles.DrawLine(new Vector3(rect.x, rect.yMax, 0), new Vector3(rect.xMax, rect.yMax, 0));

		int xDiv = 10;
		for (int i = 0; i <= xDiv; i++)
		{
			float t = (_testDuration / xDiv) * i;
			float x = rect.x + (rect.width * i / xDiv);
			Handles.color = new Color(0.3f, 0.3f, 0.3f, 0.2f);
			Handles.DrawDottedLine(new Vector3(x, rect.y, 0), new Vector3(x, rect.yMax, 0), 2f);
			GUI.color = Color.gray;
			GUI.Label(new Rect(x - 10, rect.yMax + 2, 40, 20), $"{(int)(t / 60)}m", EditorStyles.miniLabel);
		}

		int yDiv = 5;
		for (int i = 0; i <= yDiv; i++)
		{
			float val = (maxVal / yDiv) * i;
			float lvl = (maxLevel / yDiv) * i;
			float kls = (maxKills / yDiv) * i;
			float y = rect.yMax - (rect.height * i / yDiv);
			Handles.color = new Color(0.3f, 0.3f, 0.3f, 0.2f);
			Handles.DrawDottedLine(new Vector3(rect.x, y, 0), new Vector3(rect.xMax, y, 0), 2f);

			// Left Axis: HP, Power, etc.
			GUI.color = Color.gray;
			string s = val >= 1000 ? $"{(val / 1000f):F1}k" : $"{(int)val}";
			GUI.Label(new Rect(rect.x - 45, y - 8, 42, 20), s, EditorStyles.miniLabel);

			// Right Axis 1: Level (Green)
			if (_showLevel)
			{
				GUI.color = Color.green;
				GUI.Label(new Rect(rect.xMax + 5, y - 8, 45, 20), $"Lv.{lvl:F0}", EditorStyles.miniLabel);
			}

			// Right Axis 2: Kills (Yellow) - Offset further right
			if (_showKills)
			{
				GUI.color = Color.yellow;
				string ks = kls >= 1000 ? $"{(kls / 1000f):F1}k" : $"{(int)kls}";
				GUI.Label(new Rect(rect.xMax + 45, y - 8, 45, 20), ks, EditorStyles.miniLabel);
			}
		}
	}

	// TODO: GetTotalDPS 및 GetWeaponEfficiency는 중앙화된 효율 계산을 수행함.
	private float GetWeaponEfficiency(string weaponID, string projectileID, float dmg, float amt, float rel, float critExpectation, float density, float hp, Dictionary<string, int> ups, bool isExpectedOnly = false)
	{
		if (rel <= 0.001f) return 0f;

		// 0. 업그레이드 기반 범위 스케일링
		float areaScale = GetFinalValueSim(weaponID, "Range", 1.0f, ups);
		float penetrateBonus = GetFinalValueSim(weaponID, "attr_penetrate", 0f, ups);

		// 1. Projectile Params 조회: ProjectileID → MovementParams → ProjectileParams
		// Chain이 있으면 SubProjectileID의 파라미터를 우선 사용 (폭발 등)
		ProjectileParamBrief p = default;
		bool found = false;

		// Step 1: ProjectileID → (MovementParams, SubProjectileID)
		if (!string.IsNullOrEmpty(projectileID) && _projectileMovementParams != null && _projectileMovementParams.TryGetValue(projectileID, out var projData))
		{
			// Step 2: SubProjectileID가 있으면 그것의 파라미터 사용 (Chain 처리)
			string targetMovementParams = projData.MovementParams;

			if (!string.IsNullOrEmpty(projData.SubProjectileID) && _projectileMovementParams.TryGetValue(projData.SubProjectileID, out var subProjData))
			{
				// SubProjectile의 MovementParams 사용 (예: VLS → pj_boom_demo → mp_area_explosion)
				targetMovementParams = subProjData.MovementParams;
			}

			// Step 3: MovementParams → ProjectileParams
			if (_projectileParams != null && _projectileParams.TryGetValue(targetMovementParams, out p))
			{
				found = true;
			}
		}

		if (!found)
		{
			p = new ProjectileParamBrief { behaviorType = "Projectile", radius = 0.1f };
		}

		// 2. 물리 데이터 기반 기대 타격수(E) 계산
		float E = 0f;
		float R = _unitPhysicalRadius;
		float viewArea = _playAreaSize * _playAreaSize;

		float curR = p.radius * areaScale;
		float curW = p.width * areaScale;
		float curD = p.maxDistance * areaScale;

		// [V2.0 SYNC] 무기 타입별 실제 인게임 타격 방식 반영
		if (p.behaviorType == "Area")
		{
			// Area: 밀집도의 제곱근 기반 - NxN 그리드에서 반경 내 적 타격
			// 폭발 반경은 areaScale 적용 안함 (이미 고정된 폭발 범위)
			float sqrtDensity = Mathf.Sqrt(density);
			float gridSpacing = _playAreaSize / sqrtDensity; // 적 간 평균 간격
			float radiusCoverage = (p.radius + R) / gridSpacing; // 원래 반경 사용
			float targetsInRadius = Mathf.Clamp(Mathf.PI * radiusCoverage * radiusCoverage, 1f, density);

			if (p.tickRate <= 0)
			{
				E = targetsInRadius;
			}
			else
			{
				float lifetime = 0.5f;
				float totalTicks = Mathf.Floor(lifetime / p.tickRate);
				E = targetsInRadius * Mathf.Max(1f, totalTicks);
			}
		}
		else if (p.behaviorType == "Beam")
		{
			// Beam: 밀집도의 제곱근 기반 - NxN 그리드에서 한 줄 타격
			// 밀집도 100 = 10x10 그리드, 빔은 한 줄(10명)의 약 50% 타격
			float sqrtDensity = Mathf.Sqrt(density);
			float targetsOnLine = Mathf.Max(1f, sqrtDensity * 0.5f);

			if (p.singleHit)
			{
				E = targetsOnLine;
			}
			else
			{
				float lifetime = 0.5f;
				float hitsPerEnemy = (p.tickRate > 0) ? Mathf.Floor(lifetime / p.tickRate) : 1f;
				E = targetsOnLine * hitsPerEnemy;
			}
		}
		else if (p.behaviorType == "Orbit")
		{
			// Orbit: 밀집도의 제곱근 기반 - 궤도 둘레에서 타격
			// 궤도 반경이 그리드에서 커버하는 둘레 비율로 계산
			float sqrtDensity = Mathf.Sqrt(density);
			float orbitCircumference = 2 * Mathf.PI * curR;
			float gridSpacing = _playAreaSize / sqrtDensity;
			E = Mathf.Max(1f, orbitCircumference / gridSpacing);
		}
		else
		{
			// Straight/Projectile: 기본 1명 + 관통 보너스
			E = 1f + penetrateBonus;
		}

		float finalDmg = dmg * critExpectation;
		float physicsMultiplier = Mathf.Max(1.0f, E);

		if (isExpectedOnly)
		{
			// [V2.0 SYNC] 기대 DPS: (데미지 × 타격수 × 발사량) / 쿨타임
			return (finalDmg * physicsMultiplier * amt) / rel;
		}
		else
		{
			// [V2.0 SYNC] 실질 처치효율: HP 기반 이산 처치 계산
			float baseThroughput = 1.0f / Mathf.Max(1.0f, Mathf.Ceil(hp / Mathf.Max(1.0f, finalDmg)));
			return (baseThroughput * physicsMultiplier * amt) / rel;
		}
	}

	private float GetTotalDPS(Dictionary<string, int> ups, List<int> extraWeapons, float density, float hp, bool isExpected = false)
	{
		if (_ships == null || _ships.Count == 0 || _fixedWeapons == null) return 0f;
		var ship = _ships[_selectedShipIndex];

		float luck = GetFinalValueSim("PlayerShip", "Passive_LuckBonus", _currentLuck, ups);
		float critMul = GetFinalValueSim("PlayerShip", "Passive_CritDamageMult", _criticalDamageMultiplier, ups);
		float finalCritChance = GameUtils.GetFinalCriticalChance(_baseCriticalChance, luck, _criticalBonusPerLuck, _maxCriticalChance);
		float critExpectation = 1f + (finalCritChance * (critMul - 1f));

		float totalEff = 0f;

		// Main
		var mainTurret = _fixedWeapons[_selectedMainTurretIndex];
		float mDmg = GetFinalValueSim("MainTurret", "Damage", mainTurret.Damage, ups);
		float mRel = GetFinalValueSim("MainTurret", "ReloadTime", mainTurret.ReloadTime, ups);
		float mAmt = GetFinalValueSim("MainTurret", "Amount", ship.MainTurretCount, ups);
		totalEff += GetWeaponEfficiency(mainTurret.ID, mainTurret.ProjectileID, mDmg, mAmt, mRel, critExpectation, density, hp, ups, isExpected);

		// Side
		var sideTurret = _fixedWeapons[_selectedSideTurretIndex];
		float sDmg = GetFinalValueSim("SideTurret", "Damage", sideTurret.Damage, ups);
		float sRel = GetFinalValueSim("SideTurret", "ReloadTime", sideTurret.ReloadTime, ups);
		float sAmt = GetFinalValueSim("SideTurret", "Amount", ship.SideTurretCount, ups);
		totalEff += GetWeaponEfficiency(sideTurret.ID, sideTurret.ProjectileID, sDmg, sAmt, sRel, critExpectation, density, hp, ups, isExpected);

		// Drone
		if (_drones != null && _drones.Count > 0)
		{
			var drone = _drones[_selectedDroneIndex];
			float dDmg = GetFinalValueSim("CombatDrone", "Damage", drone.Damage, ups);
			float dRel = GetFinalValueSim("CombatDrone", "ReloadTime", drone.ReloadTime, ups);
			float dAmt = GetFinalValueSim("CombatDrone", "Amount", 1f, ups);
			totalEff += GetWeaponEfficiency(drone.ID, drone.ProjectileID, dDmg, dAmt, dRel, critExpectation, density, hp, ups, isExpected);
		}

		// Extras
		foreach (int idx in extraWeapons)
		{
			if (idx <= 0) continue;
			var data = _additionalWeapons[idx - 1];
			float eDmg = GetFinalValueSim(data.ID, "Damage", data.BaseDamage, ups);
			float eRel = GetFinalValueSim(data.ID, "ReloadTime", data.ReloadTime, ups);
			float eAmt = GetFinalValueSim(data.ID, "Amount", 1f, ups);
			totalEff += GetWeaponEfficiency(data.ID, data.ProjectileID, eDmg, eAmt, eRel, critExpectation, density, hp, ups, isExpected);
		}

		return totalEff;
	}

	private float CalculateDiscreteKillRate(float enemyHP)
	{
		if (_ships == null || _ships.Count == 0) return 0f;
		var ship = _ships[_selectedShipIndex];
		float mainDmg = GetFinalValue("MainTurret", "Damage", _fixedWeapons[_selectedMainTurretIndex].Damage);
		float mainReload = GetFinalValue("MainTurret", "ReloadTime", _fixedWeapons[_selectedMainTurretIndex].ReloadTime);
		float mainAmt = GetFinalValue("MainTurret", "Amount", ship.MainTurretCount);

		float sideDmg = GetFinalValue("SideTurret", "Damage", _fixedWeapons[_selectedSideTurretIndex].Damage);
		float sideReload = GetFinalValue("SideTurret", "ReloadTime", _fixedWeapons[_selectedSideTurretIndex].ReloadTime);
		float sideAmt = GetFinalValue("SideTurret", "Amount", ship.SideTurretCount);

		float drDmg = 0f;
		float drReload = 1f;
		float drAmt = 0f;
		if (_drones != null && _drones.Count > 0)
		{
			drDmg = GetFinalValue("CombatDrone", "Damage", _drones[_selectedDroneIndex].Damage);
			drReload = GetFinalValue("CombatDrone", "ReloadTime", _drones[_selectedDroneIndex].ReloadTime);
			drAmt = GetFinalValue("CombatDrone", "Amount", 1f);
		}

		float mK = (1f / Mathf.Max(0.01f, mainReload)) / Mathf.Ceil(enemyHP / Mathf.Max(1f, mainDmg)) * mainAmt;
		float sK = (1f / Mathf.Max(0.01f, sideReload)) / Mathf.Ceil(enemyHP / Mathf.Max(1f, sideDmg)) * sideAmt;
		float dK = (1f / Mathf.Max(0.01f, drReload)) / Mathf.Ceil(enemyHP / Mathf.Max(1f, drDmg)) * drAmt;

		// 추가 무기들 포함 (UI 프리뷰)
		float exK = 0f;
		for (int i = 0; i < _extraWeaponIndices.Count; i++)
		{
			int idx = _extraWeaponIndices[i];
			if (idx <= 0) continue;
			var data = _additionalWeapons[idx - 1];
			float eDmg = GetFinalValue(data.ID, "Damage", data.BaseDamage);
			float eRel = GetFinalValue(data.ID, "ReloadTime", data.ReloadTime);
			float eAmt = GetFinalValue(data.ID, "Amount", 1f);
			exK += (1f / Mathf.Max(0.01f, eRel)) / Mathf.Ceil(enemyHP / Mathf.Max(1f, eDmg)) * eAmt;
		}

		return mK + sK + dK + exK;
	}

	private float GetFinalValue(string type, string attr, float baseVal)
	{
		float f = baseVal;
		foreach (var up in _upgrades)
		{
			if (up.TargetType != type && !up.Attribute.StartsWith("Passive_")) continue;
			if (!up.Attribute.Contains(attr) && !up.Attribute.Contains(attr.Replace("Passive_", ""))) continue;
			if (!_upgradeLevels.ContainsKey(up.ID)) continue;

			int lv = _upgradeLevels[up.ID];
			for (int i = 0; i < lv; i++)
			{
				if (up.IsPercentage) f *= (1f + (up.BaseAmount / 100f));
				else f += up.BaseAmount;
			}
		}
		return f;
	}

	private void RunSimulationEngine()
	{
		UnityEngine.Random.InitState(_simSeed);
		float stepTime = _testDuration / SIM_STEPS;
		_simEnemyHPs = new float[SIM_STEPS + 1];
		_simDensities = new float[SIM_STEPS + 1];
		_simMaxAlives = new float[SIM_STEPS + 1];
		_simLevels = new float[SIM_STEPS + 1];
		_simTotalKills = new float[SIM_STEPS + 1];
		_simPlayerPowers = new float[SIM_STEPS + 1]; // 실질
		_simExpectedPowers = new float[SIM_STEPS + 1]; // 기대

		float simDt = 0.01f;
		float simTime = 0f;
		float accumulatedExp = 0f;
		float accumulatedKills = 0f;
		float currentDensity = 0f;
		float accumulatedDmgSinceSample = 0f;
		float accumulatedKillsSinceSample = 0f;
		int currentLevel = 1;

		ShipBrief? ship = (_ships != null && _ships.Count > 0) ? _ships[_selectedShipIndex] : (ShipBrief?)null;

		ScenarioBrief startingScenario = GetScenarioAtTime(0);
		_simEnemyHPs[0] = GetEnemyHPAtTime(0);
		_simDensities[0] = 0;
		_simMaxAlives[0] = startingScenario.MaxAlive;
		_simLevels[0] = 1;
		_simTotalKills[0] = 0;

		// --- 시뮬레이션 환경 초기화 (Digital Twin) ---
		Dictionary<string, int> activeUpgrades = new Dictionary<string, int>();
		if (_upgrades != null) foreach (var up in _upgrades) activeUpgrades[up.ID] = 0;

		List<int> activeExtraWeapons;
		if (_currentStrategy == GrowthStrategy.Optimal)
		{
			// [V2.2] Optimal 모드는 순수 최적해 탐색을 위해 빈 슬롯으로 시작
			activeExtraWeapons = new List<int>();
		}
		else
		{
			// [Lucky]: 사용자가 지정한 로드아웃을 베이스로 시뮬레이션
			activeExtraWeapons = new List<int>(_extraWeaponIndices.Where(w => w > 0));
		}
		float curMainDmg = 0f, curMainRel = 0f, curMainAmt = 0f;
		float curSideDmg = 0f, curSideRel = 0f, curSideAmt = 0f;
		float curDroneDmg = 0f, curDroneRel = 0f, curDroneAmt = 0f;
		float curExtraDmgSum = 0f;
		List<float> curExtraDmg = new List<float>();
		List<float> curExtraRel = new List<float>();
		List<float> curExtraAmt = new List<float>();
		List<ProjectileParamBrief> curExtraParams = new List<ProjectileParamBrief>();
		ProjectileParamBrief mainParam = default, sideParam = default, droneParam = default;

		void RecalculateAllStats()
		{
			curMainRel = GetFinalValueSim("MainTurret", "ReloadTime", _fixedWeapons[_selectedMainTurretIndex].ReloadTime, activeUpgrades);
			curMainDmg = GetFinalValueSim("MainTurret", "Damage", _fixedWeapons[_selectedMainTurretIndex].Damage, activeUpgrades);
			curMainAmt = GetFinalValueSim("MainTurret", "Amount", ship.HasValue ? ship.Value.MainTurretCount : 1, activeUpgrades);
			string mainProjectileID = _fixedWeapons[_selectedMainTurretIndex].ProjectileID;
			if (!string.IsNullOrEmpty(mainProjectileID)) _projectileParams.TryGetValue(mainProjectileID, out mainParam);

			curSideRel = GetFinalValueSim("SideTurret", "ReloadTime", _fixedWeapons[_selectedSideTurretIndex].ReloadTime, activeUpgrades);
			curSideDmg = GetFinalValueSim("SideTurret", "Damage", _fixedWeapons[_selectedSideTurretIndex].Damage, activeUpgrades);
			curSideAmt = GetFinalValueSim("SideTurret", "Amount", ship.HasValue ? ship.Value.SideTurretCount : 1, activeUpgrades);
			string sideProjectileID = _fixedWeapons[_selectedSideTurretIndex].ProjectileID;
			if (!string.IsNullOrEmpty(sideProjectileID)) _projectileParams.TryGetValue(sideProjectileID, out sideParam);

			if (_drones != null && _drones.Count > 0)
			{
				curDroneRel = GetFinalValueSim("CombatDrone", "ReloadTime", _drones[_selectedDroneIndex].ReloadTime, activeUpgrades);
				curDroneDmg = GetFinalValueSim("CombatDrone", "Damage", _drones[_selectedDroneIndex].Damage, activeUpgrades);
				curDroneAmt = GetFinalValueSim("CombatDrone", "Amount", 1, activeUpgrades);
				_projectileParams.TryGetValue(_drones[_selectedDroneIndex].ID, out droneParam);
			}

			curExtraDmg.Clear();
			curExtraRel.Clear();
			curExtraAmt.Clear();
			curExtraParams.Clear();
			foreach (var wIdx in activeExtraWeapons)
			{
				if (wIdx <= 0) continue;
				var data = _additionalWeapons[wIdx - 1];
				curExtraDmg.Add(GetFinalValueSim(data.ID, "Damage", data.BaseDamage, activeUpgrades));
				curExtraRel.Add(GetFinalValueSim(data.ID, "ReloadTime", data.ReloadTime, activeUpgrades));
				curExtraAmt.Add(GetFinalValueSim(data.ID, "Amount", 1f, activeUpgrades));

				// [V1.7] ProjectileID를 기반으로 파라미터 맵핑
				ProjectileParamBrief p;
				_projectileParams.TryGetValue(data.ID, out p);
				curExtraParams.Add(p);
			}
		}

		// Initial calculation
		RecalculateAllStats();

		float mainTimer = 0f;
		float sideTimer = 0f;
		float droneTimer = 0f;
		float spawnTimer = 0f;
		List<float> extraTimers = new List<float>();

		_simPlayerPowers[0] = GetTotalDPS(activeUpgrades, activeExtraWeapons, 0, _simEnemyHPs[0]);
		_upgradeHistory.Clear();
		_upgradeTimes.Clear();

		// --- 업그레이드 풀 초기화 (V2.1: 전략별 분리) ---
		List<UpgradeBrief> simPool = new List<UpgradeBrief>(_upgrades.Where(u =>
			(u.TargetType == "PlayerShip" ||
			u.TargetType == "MainTurret" ||
			u.TargetType == "SideTurret" ||
			u.TargetType == "CombatDrone") &&
			u.Attribute != "Passive_ExperienceMult"
		));

		if (_currentStrategy == GrowthStrategy.Lucky)
		{
			// [Lucky]: 사용자가 직접 선택한 무기들의 '언락 카드'만 풀에 투입
			foreach (var wIdx in _extraWeaponIndices)
			{
				if (wIdx <= 0) continue;
				string weaponID = _additionalWeapons[wIdx - 1].ID;
				var unlocker = _upgrades.FirstOrDefault(u => u.TargetType == "Weapon" && u.Attribute == weaponID);
				if (!string.IsNullOrEmpty(unlocker.ID)) simPool.Add(unlocker);
			}
		}
		else
		{
			// [Optimal]: 모든 무기 언락 카드를 후보로 등록 (AI가 자유롭게 선택)
			var allUnlockers = _upgrades.Where(u => u.TargetType == "Weapon").ToList();
			simPool.AddRange(allUnlockers);
		}

		float eliteInterval = 30f; // Sync with ScenarioManager.EliteSpawnInterval
		float eliteTimer = 0f;

		// Prepare contexts for GameUtils calls
		var expSettings = new GameSettingsManager.GradeDropSettings
		{
			baseExp = _baseExp,
			expMultiplier = _expMultiplier
		};

		var enemySettings = new GameSettingsManager.EnemyStatSettings
		{
			baseHealth = _baseHealth,
			healthMultiplier = _healthMultiplier,
			eliteHealthMultiplier = _eliteHpMultiplier,
			eliteExpMultiplier = _eliteExpMultiplier
		};

		// [V1.8 SYNC] 현재 업그레이드 스탯 기반 치명타 기댓값 산출
		float currentLuck = GetFinalValueSim("Global", "Passive_Luck", _currentLuck, activeUpgrades);
		float currentCritChance = GameUtils.GetFinalCriticalChance(_baseCriticalChance, currentLuck, _criticalBonusPerLuck, _maxCriticalChance); // [V1.8 SYNC] 하드코딩 제거
		float currentCritMul = GetFinalValueSim("Global", "Passive_CritDamage", 1.5f, activeUpgrades);
		float critExpectation = 1.0f + (currentCritChance * (currentCritMul - 1.0f));

		var dropCtx = new GameUtils.DropContext
		{
			stageIndex = 0,
			baseDropRate = _baseDropRate,
			dropRateMultiplier = _dropRateMultiplier,
			dropRateStageMultiplier = 0.1f,
			currentLuck = _currentLuck,
			dropBonusPerLuck = _dropBonusPerLuck,
			difficultyMult = (_difficultyIndex == 0 ? _easyDropMult : (_difficultyIndex == 1 ? _normalDropMult : _hardDropMult))
		};

		int sampleIdx = 1;
		while (simTime < _testDuration - 0.0001f)
		{
			simTime += simDt;
			int gradeIndex = Mathf.FloorToInt(simTime / 60f); // In-game Grade is purely minute-based
			float hp = GameUtils.GetEnemyHealthByGrade(gradeIndex, 1.0f, enemySettings);
			var hordeRule = GetScenarioAtTime(simTime);

			spawnTimer += simDt;
			float sInterval = Mathf.Max(0.01f, hordeRule.SpawnInterval);
			while (spawnTimer >= sInterval)
			{
				if (currentDensity < hordeRule.MaxAlive) currentDensity += 1f;
				spawnTimer -= sInterval;
			}

			// Elite check (Every 30s)
			eliteTimer += simDt;
			bool isEliteTick = false;
			if (eliteTimer >= eliteInterval)
			{
				isEliteTick = true;
				eliteTimer -= eliteInterval;
			}

			if (currentDensity > 0.1f)
			{
				void ProcessWeaponHits(string wID, string pID, float dmg, float amt, float rel, ref float timer)
				{
					timer += simDt;
					while (timer >= rel && currentDensity > 0.001f)
					{
						bool isEliteTarget = isEliteTick;
						float currentHP = isEliteTarget ? hp * _eliteHpMultiplier : hp;

						// [V3.5] 중앙화된 효율 헬퍼 사용
						// [V1.8 SYNC] 1.0f가 아닌 계산된 critExpectation 주입
						float actualKill = GetWeaponEfficiency(wID, pID, dmg, amt, rel, critExpectation, currentDensity, currentHP, activeUpgrades) * rel;
						actualKill = Mathf.Min(actualKill, currentDensity);

						currentDensity -= actualKill;
						accumulatedKillsSinceSample += actualKill;
						accumulatedDmgSinceSample += actualKill * currentHP;
						accumulatedKills += actualKill;

						// Grade-based rewards
						float finalDropChance = GameUtils.GetDropRateByGrade(gradeIndex, dropCtx);
						float expPerKill = GameUtils.GetExpByGrade(gradeIndex, expSettings);
						if (isEliteTarget) expPerKill *= _eliteExpMultiplier;

						// [V2.0] 인게임 드롭 로직 동기화:
						// 1) 1차 드롭 체크: 확률적 성공/실패 판정 (엘리트는 100% 드롭)
						// 2) 아이템 경쟁: XP가 뽑힐 확률 (it_exp의 weight / 전체 드롭풀)
						float didDrop = isEliteTarget ? 1f : ((UnityEngine.Random.value <= finalDropChance) ? 1f : 0f);
						const float XP_COMPETITION_RATIO = 0.35f;

						// [V1.8 SYNC] 플레이어 패시브 경험치 배율 적용 및 인게임 정수 형변환(Rounding/Cast) 재현
						float expMultBody = GetFinalValueSim("PlayerShip", "Passive_ExperienceMult", 1.0f, activeUpgrades);
						int roundedExpBase = Mathf.RoundToInt(expPerKill);
						int finalIntExp = (int)(roundedExpBase * expMultBody);
						accumulatedExp += actualKill * didDrop * XP_COMPETITION_RATIO * finalIntExp;

						timer -= rel;
						if (isEliteTarget) isEliteTick = false;
					}
				}

				// 1. 기본 터렛
				ProcessWeaponHits(_fixedWeapons[_selectedMainTurretIndex].ID, _fixedWeapons[_selectedMainTurretIndex].ProjectileID, curMainDmg, curMainAmt, curMainRel, ref mainTimer);
				ProcessWeaponHits(_fixedWeapons[_selectedSideTurretIndex].ID, _fixedWeapons[_selectedSideTurretIndex].ProjectileID, curSideDmg, curSideAmt, curSideRel, ref sideTimer);

				if (_drones != null && _drones.Count > 0)
				{
					ProcessWeaponHits(_drones[_selectedDroneIndex].ID, _drones[_selectedDroneIndex].ProjectileID, curDroneDmg, curDroneAmt, curDroneRel, ref droneTimer);
				}

				// 2. 추가 슬롯 무기
				for (int i = 0; i < activeExtraWeapons.Count; i++)
				{
					if (extraTimers.Count <= i) extraTimers.Add(0f);
					float timer = extraTimers[i];
					var data = _additionalWeapons[activeExtraWeapons[i] - 1];
					ProcessWeaponHits(data.ID, data.ProjectileID, curExtraDmg[i], curExtraAmt[i], curExtraRel[i], ref timer);
					extraTimers[i] = timer;
				}
			}

			// [V2.0 SYNC] 인게임 공식 Pow(lv, 2.0) * 5로 기계적 일치
			float xpThreshold = Mathf.Pow(currentLevel, 2.0f) * 5f;
			while (currentLevel < 100 && accumulatedExp >= xpThreshold)
			{
				currentLevel++;
				xpThreshold = Mathf.Pow(currentLevel, 2.0f) * 5f;

				// 전략적 자동 업그레이드 배분 (3-Choice 시스템)
				ApplyAutomaticUpgrade(activeUpgrades, activeExtraWeapons, currentLevel, simPool, simTime, currentDensity, hp);
				RecalculateAllStats();
			}
			if (sampleIdx <= SIM_STEPS && simTime >= sampleIdx * stepTime)
			{
				_simEnemyHPs[sampleIdx] = hp;
				_simDensities[sampleIdx] = currentDensity;
				_simMaxAlives[sampleIdx] = hordeRule.MaxAlive;
				_simLevels[sampleIdx] = currentLevel;
				_simTotalKills[sampleIdx] = accumulatedKills;

				// [V1.8] 실질 DPS: 샘플 간 누적 데미지를 샘플 시간으로 나눈 '평균' DPS
				_simPlayerPowers[sampleIdx] = accumulatedDmgSinceSample / stepTime;
				// [V1.8] 기대 DPS (이론적/부드러움)
				_simExpectedPowers[sampleIdx] = GetTotalDPS(activeUpgrades, activeExtraWeapons, hordeRule.MaxAlive, hp, true);

				accumulatedDmgSinceSample = 0f;
				accumulatedKillsSinceSample = 0f;
				sampleIdx++;
			}
		}

		_simMaxVal = 0f;
		if (_showHP) _simMaxVal = Mathf.Max(_simMaxVal, _simEnemyHPs.Max());
		if (_showPower)
		{
			_simMaxVal = Mathf.Max(_simMaxVal, _simPlayerPowers.Max());
			_simMaxVal = Mathf.Max(_simMaxVal, _simExpectedPowers.Max());
		}
		if (_showHorde) _simMaxVal = Mathf.Max(_simMaxVal, _simDensities.Max());
		if (_showLimit) _simMaxVal = Mathf.Max(_simMaxVal, _simMaxAlives.Max());
		if (_simMaxVal <= 0) _simMaxVal = 100f;
		_simMaxVal *= 1.1f;

		_simMaxKills = Mathf.Max(100f, _simTotalKills.Max() * 1.1f);
		_simMaxLevel = Mathf.Max(20f, Mathf.Ceil(_simLevels.Max() / 10f) * 10f);

		// [V2.1 UI 동기화]: 옵티멀 모드 종료 후 AI가 선택한 무기를 UI에 반영
		if (_currentStrategy == GrowthStrategy.Optimal)
		{
			for (int i = 0; i < _extraWeaponIndices.Count; i++) _extraWeaponIndices[i] = 0;
			for (int i = 0; i < activeExtraWeapons.Count && i < _extraWeaponIndices.Count; i++)
			{
				_extraWeaponIndices[i] = activeExtraWeapons[i];
			}
		}
	}

	private void UpdateInspectUpgradeSnapshot(int stepIdx)
	{
		_inspectUps.Clear();
		_inspectExtraWeapons.Clear();
		_inspectPool = new List<UpgradeBrief>(_upgrades.Where(u => u.TargetType == "Ship" || u.TargetType == "Global"));

		int level = (int)_simLevels[stepIdx];
		float simTime = stepIdx * (_testDuration / SIM_STEPS);

		for (int i = 0; i < _upgradeTimes.Count; i++)
		{
			if (_upgradeTimes[i] > simTime) break;

			string historyEntry = _upgradeHistory[i];
			int firstSpace = historyEntry.IndexOf(' ');
			int secondSpace = historyEntry.IndexOf(' ', firstSpace + 1);
			string upgradeID = historyEntry.Substring(firstSpace + 1, secondSpace - firstSpace - 1);

			var upgrade = _upgrades.FirstOrDefault(u => u.ID == upgradeID);
			if (!string.IsNullOrEmpty(upgrade.ID))
			{
				if (!_inspectUps.ContainsKey(upgrade.ID)) _inspectUps[upgrade.ID] = 0;
				_inspectUps[upgrade.ID]++;

				if (upgrade.TargetType == "Weapon")
				{
					string weaponID = upgrade.Attribute;
					int wIdx = _additionalWeapons.FindIndex(w => w.ID == weaponID);
					if (wIdx >= 0)
					{
						_inspectExtraWeapons.Add(wIdx + 1);
						var newUps = _upgrades.Where(u => u.TargetType == weaponID).ToList();
						_inspectPool.AddRange(newUps);
					}
				}
			}
		}
	}

	private ScenarioBrief GetScenarioAtTime(float t)
	{
		if (_scenarioIDs == null || _scenarioIDs.Count == 0) return new ScenarioBrief();
		string id = _scenarioIDs[_selectedScenarioIndex];
		var rows = _scenarios.Where(s => s.ScenarioID == id).OrderBy(s => s.Time).ToList();
		ScenarioBrief m = rows[0];
		foreach (var r in rows) { if (r.Time <= t) m = r; else break; }
		return m;
	}

	private float GetEnemyHPAtTime(float t)
	{
		int gradeIndex = Mathf.FloorToInt(t / 60f);
		var settings = new GameSettingsManager.EnemyStatSettings
		{
			baseHealth = _baseHealth,
			healthMultiplier = _healthMultiplier
		};
		return GameUtils.GetEnemyHealthByGrade(gradeIndex, 1.0f, settings);
	}

	private void ApplyAutomaticUpgrade(Dictionary<string, int> ups, List<int> extraWeapons, int level, List<UpgradeBrief> pool, float simTime, float density, float hp)
	{
		if (pool.Count == 0) return;

		List<UpgradeBrief> candidates;
		if (_currentStrategy == GrowthStrategy.Lucky)
		{
			// [Lucky]: '이론적 한계치' -> 풀 전체에서 가장 화력 기여도가 높은 최상의 카드 선점
			candidates = pool;
		}
		else
		{
			// [Optimal]: '표준 밸런스 척도' -> 실제 게임 제약(3장) 속에서 지능적으로 최선 선택
			candidates = new List<UpgradeBrief>();
			// [V2.3] 무기 제한 도달 시 Weapon 카드를 후보에서 완전히 제외
			List<UpgradeBrief> tempPool = new List<UpgradeBrief>(pool);
			if (extraWeapons.Count >= _maxOptimalWeapons)
			{
				tempPool.RemoveAll(u => u.TargetType == "Weapon");
			}
			for (int i = 0; i < 3; i++)
			{
				if (tempPool.Count == 0) break;
				int rndIdx = UnityEngine.Random.Range(0, tempPool.Count);
				candidates.Add(tempPool[rndIdx]);
				tempPool.RemoveAt(rndIdx);
			}
		}

		if (candidates.Count == 0) return;

		// --- 순수 데이터 기반 스코어링 엔진 (Pure Data-Driven Engine) ---
		UpgradeBrief selected = default;
		float bestScore = -1f;
		float currentDPS = GetTotalDPS(ups, extraWeapons, density, hp);
		float safetyCurrentDPS = Mathf.Max(0.001f, currentDPS);

		foreach (var c in candidates)
		{
			float score = 1.0f; // 기본 점수 (변화 없음)

			if (c.TargetType == "Weapon")
			{
				// [V2.2] 새 무기 슬롯 제한 (Optimal 모드: 사용자 설정값 적용)
				if (extraWeapons.Count >= _maxOptimalWeapons)
				{
					score = 0f;
				}
				else
				{
					string weaponID = c.Attribute;
					int wIdx = _additionalWeapons.FindIndex(w => w.ID == weaponID);
					if (wIdx >= 0)
					{
						extraWeapons.Add(wIdx + 1);
						float testDPS = GetTotalDPS(ups, extraWeapons, density, hp);
						extraWeapons.RemoveAt(extraWeapons.Count - 1);
						score = testDPS / safetyCurrentDPS;
					}
				}
			}
			else
			{
				if (!ups.ContainsKey(c.ID)) ups[c.ID] = 0;
				ups[c.ID]++;
				float testDPS = GetTotalDPS(ups, extraWeapons, density, hp);
				ups[c.ID]--;
				if (ups[c.ID] == 0) ups.Remove(c.ID);

				score = testDPS / safetyCurrentDPS;
			}

			// [V1.9] 현재 시점의 효율을 기반으로 최선해 선택
			if (score > bestScore + 0.0001f)
			{
				bestScore = score;
				selected = c;
			}
			else if (Mathf.Approximately(score, bestScore) && UnityEngine.Random.value > 0.5)
			{
				selected = c;
			}
		}

		// 최적(Optimal) 모드: 3장 중 최선의 효율을 선택하되, 꽝(score 1.0)만 있다면 그 중 무작위로 하나 강제 습득
		if (string.IsNullOrEmpty(selected.ID)) return;
		if (bestScore <= 1.0001f && _currentStrategy == GrowthStrategy.Optimal)
		{
			selected = candidates[UnityEngine.Random.Range(0, candidates.Count)];
		}
		else if (bestScore <= 1.0001f && _currentStrategy == GrowthStrategy.Lucky)
		{
			// 럭키 모드여도 뽑을 화력 카드가 아예 없다면 무조건 하나는 순서대로 소진해야 함
			selected = candidates[0];
		}

		// [추적 기록]
		_upgradeHistory.Add($"Lv.{level} {selected.ID} ({selected.Attribute})");
		_upgradeTimes.Add(simTime);

		// 3. 업그레이드 적용 및 풀 관리
		if (!ups.ContainsKey(selected.ID)) ups[selected.ID] = 0;
		ups[selected.ID]++;

		// 만렙 제거
		if (ups[selected.ID] >= selected.MaxLevel)
		{
			pool.RemoveAll(u => u.ID == selected.ID);
		}

		// 무기 습득 시 언락
		if (selected.TargetType == "Weapon")
		{
			string weaponID = selected.Attribute;
			int wIdxInBrief = _additionalWeapons.FindIndex(w => w.ID == weaponID);
			if (wIdxInBrief >= 0)
			{
				extraWeapons.Add(wIdxInBrief + 1);
				var newUps = _upgrades.Where(u => u.TargetType == weaponID).ToList();
				pool.AddRange(newUps);
			}
		}

		// 배타적 그룹 처리
		if (!string.IsNullOrEmpty(selected.GroupID))
		{
			pool.RemoveAll(u => u.GroupID == selected.GroupID && u.ID != selected.ID);
		}
	}

	private float GetFinalValueSim(string type, string attr, float baseVal, Dictionary<string, int> ups)
	{
		float totalHaste = 0f;
		float totalPositiveMod = 0f;
		float directAdd = 0f;

		foreach (var up in _upgrades)
		{
			if (!ups.ContainsKey(up.ID)) continue;
			int lv = ups[up.ID];

			bool isGlobalPassive = up.Attribute.StartsWith("Passive_");
			if (up.TargetType != type && !isGlobalPassive) continue;

			bool isMatch = false;
			if (attr == "ReloadTime") isMatch = (up.Attribute == "ReloadTime" || up.Attribute == "Passive_ReloadMult");
			else if (attr == "DashCooldown") isMatch = (up.Attribute == "Passive_DashCooldown");
			else if (attr == "Damage") isMatch = (up.Attribute == "Damage" || up.Attribute == "Passive_DamageMult");
			else if (attr == "Amount") isMatch = (up.Attribute == "Amount" || up.Attribute == "Passive_AmountBonus");
			else if (attr == "Range") isMatch = (up.Attribute == "Range" || up.Attribute == "Passive_AreaMult");
			else if (attr == "Passive_ExperienceMult") isMatch = (up.Attribute == "Passive_ExperienceMult");
			else isMatch = (up.Attribute == attr);

			if (!isMatch) continue;

			if (up.IsPercentage)
			{
				if (up.BaseAmount < 0)
				{
					totalHaste += (Mathf.Abs(up.BaseAmount) / 100f) * lv;
				}
				else
				{
					totalPositiveMod += (up.BaseAmount / 100f) * lv;
				}
			}
			else
			{
				directAdd += up.BaseAmount * lv;
			}
		}

		float finalValue = (baseVal * (1.0f + totalPositiveMod)) / (1.0f + totalHaste);
		return finalValue + directAdd;
	}

}
