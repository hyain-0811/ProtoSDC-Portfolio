using UnityEngine;
using System.Collections.Generic;

// ===== Player Events =====
public static class Player
{
	public struct StatsChanged
	{
		public float CurrentHealth;
		public float MaxHealth;
		public int Level;
		public int Experience;
		public Dictionary<ItemType, int> CollectedResources;
	}
}

// ===== Weapon Events =====
public static class Weapon
{
	public struct Equipped
	{
		public string WeaponID;
		public string WeaponName;
		public IWeapon WeaponInstance;
	}

	public struct LevelChanged
	{
		public string WeaponID;
		public int Level;
	}

	public struct Fired
	{
		public string WeaponID;
		public float ReloadTime;
	}
}

// ===== Enemy Events =====
public static class Enemy
{
	public struct Death
	{
		public EnemyController EnemyInstance;
		public int Experience;
	}
}

// ===== Boss Events =====
public static class Boss
{
	public struct BattleStart
	{
		public BossController BossInstance;
	}

	public struct BattleEnd { }
}

// ===== Turret Events =====
public static class Turret
{
	public struct Fired
	{
		public string TurretID;
		public float ReloadTime;
	}

	public struct LevelChanged
	{
		public string TurretID;
		public int Level;
	}
}

// ===== Drone Events =====
public static class Drone
{
	public struct LevelChanged
	{
		public DroneType Type;
		public int Level;
	}

	public struct StateChanged
	{
		public DroneType Type;
		public int Index;
		public DroneState Status;
		public float Progress;
	}

	public struct ActionInfo
	{
		public DroneType Type;
		public int Index;
		public float Duration;
	}
}

// ===== Game Events =====
public static class Game
{
	public struct StateChanged
	{
		public GameState NewState;
	}
}

// ===== Input Events =====
public static class Input
{
	public struct Move { public UnityEngine.Vector2 Direction; }
	public struct Look { public UnityEngine.Vector2 Delta; }
	public struct Attack { }
	public struct Interact { }
	public struct Crouch { }
	public struct Dash { }
	public struct Previous { }
	public struct Next { }
	public struct Sprint { }
	public struct Pause { }
	public struct ToggleRange { }
}

// ===== Item Events =====
public static class Item
{
	public struct Dropped
	{
		public Transform Target;
		public ItemController ItemController;
		public Color Color;
	}

	public struct Collected
	{
		public Transform Target;
	}
}

public static class Vfx
{
	public enum Type
	{
		Hit,
		Explosion,
		DamageText,
		AttrExplosion

	}

	public struct Play
	{
		public Type VfxType;
		public Vector3 Position;
		public Quaternion Rotation;
		public float DamageAmount;
		public float Scale;
		public bool IsCritical;
		public bool IsPlayerDamage; // Added field for player damage color
	}
}

public static class Quest
{
	public struct Started
	{
		public string QuestID;
		public string QuestType;
	}

	public struct Completed
	{
		public string QuestID;
		public bool IsSuccess;
		public int GoldReward;
		public int ExpReward;
	}

	public struct ProgressUpdated
	{
		public string QuestID;
		public float Progress;
		public string Description;
	}

	public struct ZoneSpawned
	{
		public Transform Target;
		public Color Color;
	}

	public struct ZoneHidden
	{
		public Transform Target;
	}
}

public static class Sound
{
	public struct Play
	{
		public string SoundID;
		public float Volume;
		public bool Loop;
	}

	public struct Stop
	{
		public string SoundID;
	}
}
