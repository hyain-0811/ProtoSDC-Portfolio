using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace ProtoSDC.Editor
{
	public static class SimulatorDataBridge
	{
		private static string CsvPath => Path.Combine(Application.dataPath, "_Project/AddressableAssets/GameData/Csv");
		private static string JsonPath => Path.Combine(Application.dataPath, "_Project/AddressableAssets/GameData/Json");

		public static List<Dictionary<string, string>> LoadCsv(string fileName)
		{
			string fullPath = Path.Combine(CsvPath, fileName);
			var results = new List<Dictionary<string, string>>();

			if (!File.Exists(fullPath))
			{
				Debug.LogError($"[Simulator] File not found: {fullPath}");
				return results;
			}

			string[] lines = File.ReadAllLines(fullPath);
			if (lines.Length < 2) return results;

			string[] headers = SplitCsvLine(lines[0]);
			for (int i = 0; i < headers.Length; i++) headers[i] = headers[i].Trim('\"', ' ');

			for (int i = 1; i < lines.Length; i++)
			{
				if (string.IsNullOrWhiteSpace(lines[i])) continue;

				string[] values = SplitCsvLine(lines[i]);
				var dict = new Dictionary<string, string>();

				for (int j = 0; j < headers.Length; j++)
				{
					if (j < values.Length)
						dict[headers[j]] = values[j].Trim('\"', ' ');
					else
						dict[headers[j]] = "";
				}
				results.Add(dict);
			}

			return results;
		}

		private static string[] SplitCsvLine(string line)
		{
			var parts = new List<string>();
			bool inQuotes = false;
			string current = "";
			for (int i = 0; i < line.Length; i++)
			{
				char c = line[i];
				if (c == '\"') inQuotes = !inQuotes;
				else if (c == ',' && !inQuotes)
				{
					parts.Add(current);
					current = "";
				}
				else current += c;
			}
			parts.Add(current);
			return parts.ToArray();
		}

		public static List<ShipBrief> GetShips()
		{
			var list = new List<ShipBrief>();
			var data = LoadCsv("Ships.csv");
			foreach (var row in data)
			{
				list.Add(new ShipBrief
				{
					ID = row["ID"],
					Name = row["DefaultText"],
					MaxHealth = float.Parse(row["MaxHealth"]),
					Armor = float.Parse(row["Armor"]),
					MainTurretCount = int.Parse(row["MainTurretCount"]),
					SideTurretCount = int.Parse(row["SideTurretCount"]),
					CombatDroneCapacity = int.Parse(row["CombatDroneCapacity"])
				});
			}
			return list;
		}

		public static List<WeaponBrief> GetWeapons()
		{
			var list = new List<WeaponBrief>();
			var data = LoadCsv("Weapons.csv");
			foreach (var row in data)
			{
				list.Add(new WeaponBrief
				{
					ID = row["ID"],
					Name = row["DefaultText"],
					Logic = row["WeaponLogic"],
					BaseDamage = float.Parse(row["Damage"]),
					ReloadTime = float.Parse(row["ReloadTime"]),
					ProjectileID = row.ContainsKey("ProjectileID") ? row["ProjectileID"] : ""
				});
			}
			return list;
		}

		public static List<UpgradeBrief> GetUpgrades()
		{
			var list = new List<UpgradeBrief>();
			string fullPath = Path.Combine(JsonPath, "UpgradeData.json");

			if (!File.Exists(fullPath))
			{
				Debug.LogError($"[Simulator] UpgradeData.json not found: {fullPath}");
				return list;
			}

			try
			{
				string json = File.ReadAllText(fullPath);
				var rawDict = Newtonsoft.Json.JsonConvert.DeserializeObject<Dictionary<string, Newtonsoft.Json.Linq.JArray>>(json);
				if (rawDict == null) return list;

				foreach (var kvp in rawDict)
				{
					string upgradeID = kvp.Key;
					var levels = kvp.Value;
					if (levels.Count == 0) continue;

					var brief = new UpgradeBrief
					{
						ID = upgradeID,
						MaxLevel = levels.Count,
						Levels = new List<UpgradeLevelBrief>()
					};

					for (int i = 0; i < levels.Count; i++)
					{
						var levelObj = levels[i] as Newtonsoft.Json.Linq.JObject;
						if (levelObj == null) continue;

						var lvlBrief = new UpgradeLevelBrief { Stats = new Dictionary<string, string>() };

						foreach (var prop in levelObj.Properties())
						{
							string propName = prop.Name;
							if (propName == "name") lvlBrief.Name = prop.Value.ToString();
							else if (propName == "target") lvlBrief.Target = prop.Value.ToString();
							else if (propName == "id") lvlBrief.WeaponID = prop.Value.ToString();
							else lvlBrief.Stats[propName] = prop.Value.ToString();
						}

						if (i == 0)
						{
							brief.Name = lvlBrief.Name ?? upgradeID;
							brief.TargetType = lvlBrief.Target ?? "PlayerShip";

							if (!string.IsNullOrEmpty(lvlBrief.WeaponID))
							{
								brief.TargetType = "Weapon";
								brief.Attribute = lvlBrief.WeaponID;
							}
							else if (lvlBrief.Stats.ContainsKey("Attribute"))
							{
								brief.Attribute = lvlBrief.Stats["Attribute"];
							}
							else
							{
								foreach (var k in lvlBrief.Stats.Keys)
								{
									brief.Attribute = k;
									break;
								}
							}
						}
						else
						{
							// Lv2+: Target fallback
							if (string.IsNullOrEmpty(lvlBrief.Target) && brief.Levels.Count > 0)
							{
								lvlBrief.Target = brief.Levels[0].Target;
							}
						}
						brief.Levels.Add(lvlBrief);
					}
					list.Add(brief);
				}
			}
			catch (System.Exception e)
			{
				Debug.LogError($"[Simulator] Failed to parse UpgradeData.json: {e.Message}");
			}
			return list;
		}

		public static List<TurretBrief> GetTurrets()
		{
			var list = new List<TurretBrief>();
			var data = LoadCsv("Turrets.csv");
			foreach (var row in data)
			{
				list.Add(new TurretBrief
				{
					ID = row["ID"],
					Name = row["DefaultText"],
					Type = row["TurretType"],
					Damage = float.Parse(row["Damage"]),
					ReloadTime = float.Parse(row["ReloadTime"]),
					ProjectileID = row.ContainsKey("ProjectileID") ? row["ProjectileID"] : ""
				});
			}
			return list;
		}

		public static List<DroneBrief> GetDrones()
		{
			var list = new List<DroneBrief>();
			var data = LoadCsv("CombatDrones.csv");
			foreach (var row in data)
			{
				list.Add(new DroneBrief
				{
					ID = row["ID"],
					Name = row["DefaultText"],
					Damage = float.Parse(row["Damage"]),
					ReloadTime = float.Parse(row["ReloadTime"]),
					ProjectileID = row.ContainsKey("ProjectileID") ? row["ProjectileID"] : ""
				});
			}
			return list;
		}

		public static List<ScenarioBrief> GetScenarios()
		{
			var list = new List<ScenarioBrief>();
			var data = LoadCsv("Scenarios.csv");
			foreach (var row in data)
			{
				list.Add(new ScenarioBrief
				{
					ScenarioID = row["ID"],
					Time = float.Parse(row["Time"]) * 60f, // 분 단위를 초 단위로 변환
					MaxAlive = int.Parse(row["MaxAlive"]),
					SpawnInterval = float.Parse(row["SpawnInterval"]),
					EnemyIndices = row["EnemyIndices"],
					SpawnPattern = row["SpawnPattern"]
				});
			}
			return list;
		}

		public static List<EnemyBrief> GetEnemies()
		{
			var list = new List<EnemyBrief>();
			var data = LoadCsv("Enemies.csv");
			foreach (var row in data)
			{
				list.Add(new EnemyBrief
				{
					ID = row["ID"],
					Name = row["DefaultText"],
					MoveSpeed = float.Parse(row["MoveSpeed"]),
					ReloadTime = float.Parse(row["ReloadTime"])
				});
			}
			return list;
		}

		public static List<StageBrief> GetStages()
		{
			var list = new List<StageBrief>();
			var data = LoadCsv("Stages.csv");
			foreach (var row in data)
			{
				list.Add(new StageBrief
				{
					ID = row["ID"],
					Name = row["DefaultText"],
					EnemyList = row["EnemyList"],
					ScenarioID = row["ScenarioID"]
				});
			}
			return list;
		}

		public static Dictionary<string, ProjectileParamBrief> GetProjectileParams()
		{
			string fullPath = Path.Combine(JsonPath, "ProjectileParams.json");
			if (!File.Exists(fullPath))
			{
				Debug.LogError($"[Simulator] ProjectileParams.json not found: {fullPath}");
				return new Dictionary<string, ProjectileParamBrief>();
			}

			string json = File.ReadAllText(fullPath);
			// Newtonsoft.Json 사용을 위해 내장 라이브러리 활용 여부 확인이 필요하나,
			// 프로젝트 환경상 JObject 파싱이 가능하므로 Dictionary로 직접 변환 시도.
			try
			{
				var dict = Newtonsoft.Json.JsonConvert.DeserializeObject<Dictionary<string, ProjectileParamBrief>>(json);
				return dict ?? new Dictionary<string, ProjectileParamBrief>();
			}
			catch (System.Exception e)
			{
				Debug.LogError($"[Simulator] Failed to parse ProjectileParams.json: {e.Message}");
				return new Dictionary<string, ProjectileParamBrief>();
			}
		}

		/// <summary>
		/// Projectiles.csv 로드: ProjectileID → (MovementParams, SubProjectileID) 매핑
		/// </summary>
		public static Dictionary<string, (string MovementParams, string SubProjectileID)> GetProjectileMovementParams()
		{
			var dict = new Dictionary<string, (string, string)>();
			var data = LoadCsv("Projectiles.csv");
			foreach (var row in data)
			{
				string projectileID = row["ID"];
				string movementParams = row.ContainsKey("MovementParams") ? row["MovementParams"] : "";
				string subProjectileID = row.ContainsKey("SubProjectileID") ? row["SubProjectileID"] : "";
				if (!string.IsNullOrEmpty(projectileID) && !string.IsNullOrEmpty(movementParams))
				{
					dict[projectileID] = (movementParams, subProjectileID);
				}
			}
			return dict;
		}
	}

	public struct StageBrief
	{
		public string ID;
		public string Name;
		public string EnemyList;
		public string ScenarioID;
	}
	public struct ShipBrief
	{
		public string ID;
		public string Name;
		public float MaxHealth;
		public float Armor;
		public int MainTurretCount;
		public int SideTurretCount;
		public int CombatDroneCapacity;
	}

	public struct ScenarioBrief
	{
		public string ScenarioID;
		public float Time;
		public int MaxAlive;
		public float SpawnInterval;
		public string EnemyIndices;
		public string SpawnPattern;
	}

	public struct EnemyBrief
	{
		public string ID;
		public string Name;
		public float MoveSpeed;
		public float ReloadTime;
	}

	public struct TurretBrief
	{
		public string ID;
		public string Name;
		public string Type;
		public float Damage;
		public float ReloadTime;
		public string ProjectileID;
	}

	public struct DroneBrief
	{
		public string ID;
		public string Name;
		public float Damage;
		public float ReloadTime;
		public string ProjectileID;
	}

	public struct WeaponBrief
	{
		public string ID;
		public string Name;
		public string Logic;
		public float BaseDamage;
		public float ReloadTime;
		public string ProjectileID;
	}

	public struct UpgradeLevelBrief
	{
		public string Name;
		public string Target;
		public string WeaponID;
		public Dictionary<string, string> Stats;
	}

	public struct UpgradeBrief
	{
		public string ID;
		public string Name;
		public string TargetType;
		public string Attribute;
		public int MaxLevel;
		public List<UpgradeLevelBrief> Levels;
	}

	public struct ProjectileParamBrief
	{
		public string behaviorType;
		public float radius;
		public float width;
		public float maxDistance;
		public float tickRate;
		public bool singleHit;
	}
}
