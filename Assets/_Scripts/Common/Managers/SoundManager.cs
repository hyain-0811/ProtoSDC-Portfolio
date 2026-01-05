using UnityEngine;
using System.Collections.Generic;

public class SoundManager : Singleton<SoundManager>
{


	[SerializeField] private GameObject bgmAudioSourcePrefab;
	[SerializeField] private GameObject sfxAudioSourcePrefab;
	[SerializeField] private int sfxPoolSize = 10;

	private AudioSource bgmPlayer;
	private AudioSource sfxPlayerPrefab;
	private List<AudioSource> sfxPlayers;
	private int currentSfxPoolIndex = 0;

	[SerializeField] private float _minSoundInterval = 0.05f;
	private Dictionary<string, float> _lastPlayTimes = new Dictionary<string, float>();

	private Dictionary<string, AudioSource> _activeLoopSounds = new Dictionary<string, AudioSource>();

	private float GetMinInterval()
	{
		return _minSoundInterval;
	}



	public void Initialize()
	{
		if (bgmAudioSourcePrefab != null)
		{
			GameObject bgmGO = Instantiate(bgmAudioSourcePrefab);
			DontDestroyOnLoad(bgmGO);
			bgmPlayer = bgmGO.GetComponent<AudioSource>();
		}

		if (sfxAudioSourcePrefab != null)
		{
			sfxPlayerPrefab = sfxAudioSourcePrefab.GetComponent<AudioSource>();
			sfxPlayers = new List<AudioSource>();
			for (int i = 0; i < sfxPoolSize; i++)
			{
				AudioSource sfxPlayer = Instantiate(sfxPlayerPrefab);
				sfxPlayer.transform.SetParent(transform);
				sfxPlayer.gameObject.SetActive(false);
				sfxPlayers.Add(sfxPlayer);
			}
		}

		EventBus.Subscribe<Sound.Play>(OnPlaySound);
		EventBus.Subscribe<Sound.Stop>(OnStopSound);
		EventBus.Subscribe<Weapon.Fired>(OnWeaponFired);
		EventBus.Subscribe<Turret.Fired>(OnTurretFired);
		EventBus.Subscribe<Enemy.Death>(OnEnemyDeath);
		EventBus.Subscribe<Player.StatsChanged>(OnPlayerStatsChanged);
	}

	protected override void OnDestroy()
	{
		base.OnDestroy();
		EventBus.Unsubscribe<Sound.Play>(OnPlaySound);
		EventBus.Unsubscribe<Sound.Stop>(OnStopSound);
		EventBus.Unsubscribe<Weapon.Fired>(OnWeaponFired);
		EventBus.Unsubscribe<Turret.Fired>(OnTurretFired);
		EventBus.Unsubscribe<Enemy.Death>(OnEnemyDeath);
		EventBus.Unsubscribe<Player.StatsChanged>(OnPlayerStatsChanged);
	}

	private void OnPlaySound(Sound.Play evt)
	{
		if (evt.Loop)
		{
			PlayLoopSFX(evt.SoundID, evt.Volume);
		}
		else
		{
			PlayFromLibrary(evt.SoundID, evt.Volume);
		}
	}

	private void OnStopSound(Sound.Stop evt)
	{
		StopLoopSFX(evt.SoundID);
	}

	private void OnWeaponFired(Weapon.Fired evt)
	{
		var data = DataManager.Instance.GetWeaponData(evt.WeaponID);
		if (data != null)
		{
			if (!string.IsNullOrEmpty(data.FireSound)) PlaySFX(data.FireSound);
			if (!string.IsNullOrEmpty(data.LoopSound)) PlayLoopSFX(data.LoopSound);
		}
	}

	private void OnTurretFired(Turret.Fired evt)
	{
		var data = DataManager.Instance.GetTurretData(evt.TurretID);
		if (data != null && !string.IsNullOrEmpty(data.FireSound))
		{
			PlaySFX(data.FireSound);
		}
	}

	private void OnEnemyDeath(Enemy.Death evt)
	{
		if (evt.EnemyInstance == null || evt.EnemyInstance.Data == null) return;

		if (!string.IsNullOrEmpty(evt.EnemyInstance.Data.DeathSound))
		{
			PlaySFX(evt.EnemyInstance.Data.DeathSound);
		}
	}

	private int _lastLevel = 1;
	private void OnPlayerStatsChanged(Player.StatsChanged evt)
	{
		if (evt.Level > _lastLevel)
		{
			_lastLevel = evt.Level;
			PlayFromLibrary("snd_ui_level_up");
		}
	}

	private AudioSource GetAvailableSfxSource()
	{
		if (sfxPlayers == null || sfxPlayers.Count == 0)
			return null;

		for (int i = 0; i < sfxPlayers.Count; i++)
		{
			int index = (currentSfxPoolIndex + i) % sfxPlayers.Count;
			if (!sfxPlayers[index].isPlaying)
			{
				currentSfxPoolIndex = (index + 1) % sfxPlayers.Count;
				return sfxPlayers[index];
			}
		}

		AudioSource newSfxSource = Instantiate(sfxPlayerPrefab, transform);
		newSfxSource.gameObject.SetActive(false);
		sfxPlayers.Add(newSfxSource);
		return newSfxSource;
	}

	public void PlayBGM(AudioClip clip, bool loop = true)
	{
		if (bgmPlayer == null)
			return;
		bgmPlayer.clip = clip;
		bgmPlayer.loop = loop;
		bgmPlayer.Play();
	}

	public void StopBGM()
	{
		if (bgmPlayer == null)
			return;
		bgmPlayer.Stop();
	}

	public void PauseBGM()
	{
		if (bgmPlayer == null)
			return;
		bgmPlayer.Pause();
	}

	public void UnpauseBGM()
	{
		if (bgmPlayer == null)
			return;
		bgmPlayer.UnPause();
	}

	public void SetBGMVolume(float volume)
	{
		if (bgmPlayer == null)
			return;
		bgmPlayer.volume = volume;
	}

	public void PlayFromLibrary(string libraryID, float volume = 1.0f)
	{
		var data = DataManager.Instance.GetAudioLibraryData(libraryID);
		if (data != null)
		{
			PlaySFX(data.ClipPath, volume);
		}
		else
		{
			PlaySFX(libraryID, volume);
		}
	}

	public void PlaySFX(string soundID, float volume = 1.0f)
	{
		if (string.IsNullOrEmpty(soundID)) return;

		// 1. Throttling (Cooldown)
		if (_lastPlayTimes.TryGetValue(soundID, out float lastTime))
		{
			if (Time.time - lastTime < GetMinInterval()) return;
		}
		_lastPlayTimes[soundID] = Time.time;

		// 2. Get AudioClip from DataManager
		AudioClip clip = DataManager.Instance.GetAudioClip(soundID);
		if (clip == null) return;

		PlaySFX(clip, volume);
	}

	public void PlaySFX(AudioClip clip, float volume = 1.0f)
	{
		AudioSource sfxSource = GetAvailableSfxSource();
		if (sfxSource != null)
		{
			sfxSource.clip = clip;
			sfxSource.volume = volume;
			sfxSource.loop = false;
			sfxSource.gameObject.SetActive(true);
			sfxSource.Play();
		}
	}

	public void PlayLoopSFX(string soundID, float volume = 1.0f)
	{
		if (string.IsNullOrEmpty(soundID)) return;
		if (_activeLoopSounds.ContainsKey(soundID)) return;

		AudioClip clip = DataManager.Instance.GetAudioClip(soundID);
		if (clip == null) return;

		AudioSource sfxSource = GetAvailableSfxSource();
		if (sfxSource != null)
		{
			sfxSource.clip = clip;
			sfxSource.volume = volume;
			sfxSource.loop = true;
			sfxSource.gameObject.SetActive(true);
			sfxSource.Play();
			_activeLoopSounds[soundID] = sfxSource;
		}
	}

	public void StopLoopSFX(string soundID)
	{
		if (string.IsNullOrEmpty(soundID)) return;
		if (_activeLoopSounds.TryGetValue(soundID, out AudioSource source))
		{
			source.Stop();
			source.gameObject.SetActive(false);
			_activeLoopSounds.Remove(soundID);
		}
	}

	public void ApplySoundSettings(float masterVolume, float bgmVolume, float sfxVolume)
	{
		AudioListener.volume = masterVolume;
		SetBGMVolume(bgmVolume);

		// Update all active SFX players volumes if needed
		// Here we just apply to the listener which is usually enough for master/sfx split
	}
}
