using System.Collections.Generic;
using UnityEngine;
using System.Linq;
using System;

public struct RewardDisplayInfo
{
	public string ID;
	public string NameKey;
	public Sprite Icon;
	public string Quantity;
	public string Type;
}

public class GameEndAchievementResult
{
	public List<AchievementData> UnlockedAchievements = new List<AchievementData>();

	// UI Section Mapping
	public List<RewardDisplayInfo> UnlockedRewards = new List<RewardDisplayInfo>(); // Unlock Section (Ships, Drones, Turrets)
	public List<RewardDisplayInfo> ResourceRewards = new List<RewardDisplayInfo>(); // Resource Section (Currency, Stackable Items)
	public List<RewardDisplayInfo> AcquiredItemRewards = new List<RewardDisplayInfo>(); // Acquire Section (Unique Items)
}

public static class RewardType
{
	public const string UnlockEquip = "UnlockEquip";
	public const string Item = "Item";

}

public class AchievementManager : Singleton<AchievementManager>
{
	// Check achievements at the end of the game and return the result with processed rewards
	public GameEndAchievementResult CheckGameEndAchievements(GameResultStats stats)
	{
		GameEndAchievementResult result = new GameEndAchievementResult();
		var allAchievements = DataManager.Instance.GetAllAchievementData();
		var saveData = SaveDataManager.Instance.CurrentSaveData;

		foreach (var achievement in allAchievements)
		{
			// Skip if already completed
			if (saveData.CompletedAchievementIds.Contains(achievement.ID))
				continue;

			bool isUnlocked = false;

			// Check based on Type
			switch (achievement.Type)
			{
				// --- Group A: Game End Check ---
				case "Kill":
					int killCount = 0;
					if (achievement.TargetID == "Any")
					{
						killCount = stats.EnemiesKilled;
					}
					else if (stats.EnemyKillCounts != null && stats.EnemyKillCounts.ContainsKey(achievement.TargetID))
					{
						killCount = stats.EnemyKillCounts[achievement.TargetID];
					}
					isUnlocked = CheckAccumulatedProgress(achievement, killCount, saveData);
					break;
				case "KillSession":
					isUnlocked = stats.EnemiesKilled >= achievement.GoalValue;
					break;
				case "Collect":
					// Future implementation for accumulated resource collection
					break;
				case "CollectSession":
					// Future implementation for session resource collection
					break;
				case "DamageDealt":
					float totalDamageDealt = 0f;
					foreach (var ws in stats.WeaponStatsList) totalDamageDealt += ws.TotalDamage;
					isUnlocked = CheckAccumulatedProgress(achievement, (int)totalDamageDealt, saveData);
					break;
				case "TotalDamage":
					float totalDamage = 0f;
					foreach (var ws in stats.WeaponStatsList) totalDamage += ws.TotalDamage;
					if (totalDamage >= achievement.GoalValue) isUnlocked = true;
					break;
				case "SurvivalTime":
					if (stats.SurvivalTime >= achievement.GoalValue) isUnlocked = true;
					break;
				case "KillCount":
					if (stats.EnemiesKilled >= achievement.GoalValue) isUnlocked = true;
					break;
				case "ReachedLevel":
					if (stats.ReachedLevel >= achievement.GoalValue) isUnlocked = true;
					break;
				case "ClearGame":
					if (stats.IsCleared) isUnlocked = true;
					break;
			}

			if (isUnlocked)
			{
				UnlockReward(achievement, saveData, result);
			}
		}

		// Check for Meta Achievements (AchievementCount) triggered by these unlocks
		CheckImmediateAchievements("AchievementCount", "Any", 0, result);

		// Save progress and unlocked achievements
		SaveDataManager.Instance.SaveCurrentGame();

		return result;
	}

	private bool CheckAccumulatedProgress(AchievementData achievement, int currentValue, SaveData saveData)
	{
		if (currentValue <= 0) return false;

		string progressKey = $"{achievement.Type}_{achievement.TargetID}";

		if (!saveData.AchievementProgress.ContainsKey(progressKey))
		{
			saveData.AchievementProgress[progressKey] = 0;
		}

		saveData.AchievementProgress[progressKey] += currentValue;

		return saveData.AchievementProgress[progressKey] >= achievement.GoalValue;
	}

	private void UnlockReward(AchievementData achievement, SaveData saveData, GameEndAchievementResult result)
	{
		if (saveData.CompletedAchievementIds.Contains(achievement.ID)) return;

		saveData.CompletedAchievementIds.Add(achievement.ID);
		result.UnlockedAchievements.Add(achievement);
		Debug.Log($"[Achievement] Unlocked: {achievement.ID}");

		// Grant Rewards and Populate Result
		foreach (var reward in achievement.Rewards)
		{
			switch (reward.Type)
			{
				case RewardType.UnlockEquip:
					UnlockEquipReward(reward, saveData, result);
					break;
				case RewardType.Item:
					AcquireItemReward(reward, saveData, result);
					break;
			}
		}

		// Steam Integration (Placeholder)
		if (!string.IsNullOrEmpty(achievement.SteamID))
		{
			Debug.Log($"[Steam] Unlock Achievement: {achievement.SteamID}");
		}
	}

	private void UnlockEquipReward(RewardData reward, SaveData saveData, GameEndAchievementResult result)
	{
		// RewardID는 곧 장비 ID이며, Icon도 대부분 ID와 동일
		Sprite icon = DataManager.Instance.GetIconSprite(reward.ID);

		// Check Ship
		if (!saveData.OwnedShipId.Contains(reward.ID))
		{
			var shipData = DataManager.Instance.TryGetPlayerShipData(reward.ID);
			if (shipData != null)
			{
				saveData.OwnedShipId.Add(reward.ID);
				result.UnlockedRewards.Add(CreateRewardInfo(reward, icon, RewardType.UnlockEquip));
				return;
			}
		}

		// Check Combat Drone
		if (!saveData.OwnedCombatDroneId.Contains(reward.ID))
		{
			var combatData = DataManager.Instance.TryGetCombatDroneData(reward.ID);
			if (combatData != null)
			{
				saveData.OwnedCombatDroneId.Add(reward.ID);
				result.UnlockedRewards.Add(CreateRewardInfo(reward, icon, RewardType.UnlockEquip));
				return;
			}
		}

		// Check Item Drone
		if (!saveData.OwnedItemDroneId.Contains(reward.ID))
		{
			var itemData = DataManager.Instance.TryGetItemDroneData(reward.ID);
			if (itemData != null)
			{
				saveData.OwnedItemDroneId.Add(reward.ID);
				result.UnlockedRewards.Add(CreateRewardInfo(reward, icon, RewardType.UnlockEquip));
				return;
			}
		}

		// Check Turret
		var turretData = DataManager.Instance.TryGetTurretData(reward.ID);
		if (turretData != null)
		{
			if (turretData.TurretType == "MainTurret")
			{
				if (!saveData.OwnedMainTurretId.Contains(reward.ID))
				{
					saveData.OwnedMainTurretId.Add(reward.ID);
					result.UnlockedRewards.Add(CreateRewardInfo(reward, icon, RewardType.UnlockEquip));
				}
			}
			else if (turretData.TurretType == "SideTurret")
			{
				if (!saveData.OwnedSideTurretId.Contains(reward.ID))
				{
					saveData.OwnedSideTurretId.Add(reward.ID);
					result.UnlockedRewards.Add(CreateRewardInfo(reward, icon, RewardType.UnlockEquip));
				}
			}
			return;
		}

		// All searches failed
		Debug.LogError($"AchievementManager: Equipment ID '{reward.ID}' not found in any data (Ship/CombatDrone/ItemDrone/Turret).");
	}

	private void AcquireItemReward(RewardData reward, SaveData saveData, GameEndAchievementResult result)
	{
		// 1. Try as Resource Item (Gold, Ore, etc.)
		var genericItemData = DataManager.Instance.TryGetItemData(reward.ID);
		if (genericItemData != null)
		{
			// Grant Resource
			if (saveData.PlayerResources.ContainsKey(genericItemData.ItemType))
				saveData.PlayerResources[genericItemData.ItemType] += (int)reward.Value;
			else
				saveData.PlayerResources[genericItemData.ItemType] = (int)reward.Value;

			Sprite icon = GameUtils.GetIcon(genericItemData.ItemType);
			result.ResourceRewards.Add(CreateRewardInfo(reward, icon, RewardType.Item));
			return;
		}

		// 2. If not a resource, try as Equipment (Fallback for 'Item' type used for equipment)
		// This handles cases where CSV uses 'Item' type for equipment rewards
		UnlockEquipReward(reward, saveData, result);
	}



	private RewardDisplayInfo CreateRewardInfo(RewardData reward, string iconName, string type)
	{
		return new RewardDisplayInfo
		{
			ID = reward.ID,
			Quantity = $"x {reward.Value}",
			NameKey = reward.ID,
			Type = type,
			Icon = DataManager.Instance.GetIconSprite(iconName)
		};
	}

	private RewardDisplayInfo CreateRewardInfo(RewardData reward, Sprite icon, string type)
	{
		return new RewardDisplayInfo
		{
			ID = reward.ID,
			Quantity = $"x {reward.Value}",
			NameKey = reward.ID,
			Type = type,
			Icon = icon
		};
	}

	// --- Group B: Immediate Check ---
	public void CheckImmediateAchievements(string type, string targetID, float value = 0, GameEndAchievementResult result = null)
	{
		var allAchievements = DataManager.Instance.GetAllAchievementData();
		var saveData = SaveDataManager.Instance.CurrentSaveData;

		foreach (var achievement in allAchievements)
		{
			if (saveData.CompletedAchievementIds.Contains(achievement.ID)) continue;
			if (achievement.Type != type) continue;

			bool isUnlocked = false;

			switch (type)
			{
				case "Unlock":
					if (achievement.TargetID == "Any" || achievement.TargetID == targetID ||
						(achievement.TargetID.Contains("|") && achievement.TargetID.Split('|').Contains(targetID)))
					{
						isUnlocked = true;
					}
					break;

				case "Upgrade":
					if (achievement.TargetID == targetID)
					{
						isUnlocked = value >= achievement.GoalValue;
					}
					break;

				case "AchievementCount":
					int count = 0;
					if (achievement.TargetID == "Any")
					{
						count = saveData.CompletedAchievementIds.Count;
					}
					else if (achievement.TargetID.Contains("|"))
					{
						var targets = achievement.TargetID.Split('|');
						count = saveData.CompletedAchievementIds.Count(id => targets.Contains(id));
					}
					else
					{
						count = saveData.CompletedAchievementIds.Count(id => id.StartsWith(achievement.TargetID));
					}

					isUnlocked = count >= achievement.GoalValue;
					break;
			}

			if (isUnlocked)
			{
				GameEndAchievementResult currentResult = result ?? new GameEndAchievementResult();
				UnlockReward(achievement, saveData, currentResult);

				CheckImmediateAchievements("AchievementCount", "Any", 0, currentResult);

				if (result == null)
				{
					// Toast notification logic will be implemented here later
				}
			}
		}

		// 저장은 호출자가 책임 (CheckGameEndAchievements에서 이미 저장)
	}
}
