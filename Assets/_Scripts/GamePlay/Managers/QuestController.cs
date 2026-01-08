using UnityEngine;
using System.Collections.Generic;

public class QuestController : MonoBehaviour
{
	private const float ZoneRadius = 5f;

	public enum State { Inactive, Active, Completed, Failed }

	[Header("공용")]
	[SerializeField] private GameObject _zonePrefab;

	[Header("Delivery")]
	[SerializeField] private GameObject _deliveryPickupPrefab;
	[SerializeField] private GameObject _deliveryTargetPrefab;

	[Header("Repair")]
	[SerializeField] private GameObject _repairTargetPrefab;
	[SerializeField] private GameObject[] _repairPartPrefabs;

	[Header("Escort")]
	[SerializeField] private GameObject _escortTargetPrefab;
	[SerializeField] private GameObject _escortDestinationPrefab;

	[Header("Capture")]
	[SerializeField] private GameObject _captureZonePrefab;

	private QuestData _data;
	private State _state = State.Inactive;
	private float _elapsedTime;
	private Transform _playerTransform;
	private ScenarioManager _scenarioManager;

	private List<GameObject> _spawnedZones = new List<GameObject>();
	private List<QuestZone> _spawnedQuestZones = new List<QuestZone>();
	private List<GameObject> _spawnedVisuals = new List<GameObject>();

	private int _collectedParts;
	private int _killCount;
	private bool _hasPickedUp;
	private float _currentProgress;
	private GameObject _escortTarget;
	private Vector3 _escortDestination;
	private float _escortSpeed;

	public bool IsActive
	{
		get { return _state == State.Active; }
	}

	private void Awake()
	{
		_scenarioManager = GetComponent<ScenarioManager>();
	}

	public void Initialize(Transform playerTransform)
	{
		_playerTransform = playerTransform;
	}

	public void StartQuest(QuestData data)
	{
		if (_state == State.Active)
			return;

		_data = data;
		_state = State.Active;
		_elapsedTime = 0f;
		ResetQuestState();
		SpawnQuestElements();

		if (_data.Type == "Capture")
			EventBus.Subscribe<Enemy.Death>(OnEnemyDeath);

		EventBus.Publish(new Quest.Started { QuestID = _data.ID, QuestType = _data.Type });
	}

	private void Update()
	{
		if (_state != State.Active)
			return;
		if (_playerTransform == null)
			return;
		if (!_scenarioManager.IsTimerRunning)
			return;

		_elapsedTime += Time.deltaTime;

		if (_data.TimeLimit > 0 && _elapsedTime >= _data.TimeLimit)
		{
			EndQuest(false);
			return;
		}

		switch (_data.Type)
		{
			case "Delivery":
				UpdateDelivery();
				break;
			case "Repair":
				UpdateRepair();
				break;
			case "Escort":
				UpdateEscort();
				break;
			case "Capture":
				UpdateCapture();
				break;
		}
	}

	private float GetRadius()
	{
		if (_data.Type == "Capture")
			return ZoneRadius * 1.5f;
		return ZoneRadius;
	}

	private bool IsPlayerInZone(Vector3 zonePosition)
	{
		return Vector3.Distance(_playerTransform.position, zonePosition) <= GetRadius();
	}

	private void UpdateDelivery()
	{
		if (_spawnedZones.Count < 2)
			return;

		if (!_hasPickedUp)
		{
			if (IsPlayerInZone(_spawnedZones[0].transform.position))
			{
				_currentProgress += Time.deltaTime / _data.PickupDuration;
				PublishProgress($"픽업 중... {Mathf.RoundToInt(_currentProgress * 100)}%");

				if (_currentProgress >= 1f)
				{
					_hasPickedUp = true;
					HideZone(0);
					if (_spawnedVisuals.Count > 0 && _spawnedVisuals[0] != null)
						_spawnedVisuals[0].SetActive(false);
					ShowZone(1);
					if (_spawnedVisuals.Count > 1 && _spawnedVisuals[1] != null)
						_spawnedVisuals[1].SetActive(true);
					_currentProgress = 0f;
					PublishProgress("배달 지점으로 이동");
				}
				else
				{
					UpdateZoneFill(0, _currentProgress);
				}
			}
		}
		else
		{
			if (IsPlayerInZone(_spawnedZones[1].transform.position))
				EndQuest(true);
		}
	}

	private void UpdateRepair()
	{
		if (_spawnedZones.Count == 0)
			return;

		for (int i = 1; i < _spawnedZones.Count; i++)
		{
			if (_spawnedZones[i].activeSelf && IsPlayerInZone(_spawnedZones[i].transform.position))
			{
				HideZone(i);
				if (i < _spawnedVisuals.Count && _spawnedVisuals[i] != null)
					_spawnedVisuals[i].SetActive(false);
				_collectedParts++;
				PublishProgress($"부품 수집 {_collectedParts}/{_data.PartCount}");
			}
		}

		if (_collectedParts >= _data.PartCount)
		{
			if (IsPlayerInZone(_spawnedZones[0].transform.position))
			{
				_currentProgress += Time.deltaTime / _data.PickupDuration;
				PublishProgress($"수리 중... {Mathf.RoundToInt(_currentProgress * 100)}%");
				UpdateZoneFill(0, _currentProgress);

				if (_currentProgress >= 1f)
					EndQuest(true);
			}
		}
	}

	private void UpdateEscort()
	{
		if (_escortTarget == null)
			return;

		float distToPlayer = Vector3.Distance(_escortTarget.transform.position, _playerTransform.position);

		if (distToPlayer <= ZoneRadius)
		{
			Vector3 dir = (_escortDestination - _escortTarget.transform.position).normalized;
			_escortTarget.transform.position += dir * _escortSpeed * Time.deltaTime;

			if (dir != Vector3.zero)
				_escortTarget.transform.rotation = Quaternion.LookRotation(dir);

			float distToDest = Vector3.Distance(_escortTarget.transform.position, _escortDestination);
			float totalDist = _data.SpawnDistance * 2f;
			float progress = 1f - (distToDest / totalDist);
			PublishProgress($"호위 중... {Mathf.RoundToInt(progress * 100)}%");

			if (distToDest < 1f)
				EndQuest(true);
		}
		else
		{
			PublishProgress("호위 대상 범위 밖!");
		}
	}

	private void UpdateCapture()
	{
		PublishProgress($"점령 중... {_killCount}/{_data.KillCount}");

		if (_killCount >= _data.KillCount)
			EndQuest(true);
	}

	private void OnEnemyDeath(Enemy.Death e)
	{
		if (_state != State.Active)
			return;
		if (_data.Type != "Capture")
			return;
		if (e.EnemyInstance == null)
			return;

		foreach (var zone in _spawnedZones)
		{
			if (zone == null)
				continue;

			float dist = Vector3.Distance(e.EnemyInstance.transform.position, zone.transform.position);
			if (dist <= GetRadius())
			{
				_killCount++;
				break;
			}
		}
	}

	public void EndQuest(bool success)
	{
		_state = success ? State.Completed : State.Failed;

		if (_data.Type == "Capture")
			EventBus.Unsubscribe<Enemy.Death>(OnEnemyDeath);

		int gold = 0;
		int exp = 0;

		if (success)
		{
			float mult = 1f; // Future: add multipliers if needed
			gold = Mathf.RoundToInt(_data.BaseGold * mult);
			exp = Mathf.RoundToInt(_data.BaseExp * mult);
			// GiveReward(gold, exp); // Removed immediate payment
		}

		CleanupElements();

		EventBus.Publish(new Quest.Completed
		{
			QuestID = _data.ID,
			IsSuccess = success,
			GoldReward = gold,
			ExpReward = exp
		});
	}

	private void GiveReward(int gold, int exp)
	{
		var player = GameManager.Instance.PlayerControllerInstance;
		if (player == null)
			return;

		if (gold > 0) player.AddResource(ItemType.Gold, gold);
		if (exp > 0) player.AddResource(ItemType.Experience, exp);
	}

	private void PublishProgress(string description)
	{
		float progress = 0f;

		switch (_data.Type)
		{
			case "Delivery":
				progress = _hasPickedUp ? 0.5f + (_currentProgress * 0.5f) : _currentProgress * 0.5f;
				break;
			case "Repair":
				float collectProgress = (float)_collectedParts / _data.PartCount;
				progress = _collectedParts >= _data.PartCount ? 0.5f + (_currentProgress * 0.5f) : collectProgress * 0.5f;
				break;
			case "Capture":
				progress = (float)_killCount / _data.KillCount;
				break;
		}

		EventBus.Publish(new Quest.ProgressUpdated
		{
			QuestID = _data.ID,
			Progress = progress,
			Description = description
		});
	}

	private void SpawnQuestElements()
	{
		switch (_data.Type)
		{
			case "Delivery":
				SpawnDeliveryElements();
				break;
			case "Repair":
				SpawnRepairElements();
				break;
			case "Escort":
				SpawnEscortElements();
				break;
			case "Capture":
				SpawnCaptureElements();
				break;
		}
	}

	private Vector3 GetRandomPosition()
	{
		Vector2 dir = Random.insideUnitCircle.normalized;
		return _playerTransform.position + new Vector3(dir.x, 0, dir.y) * _data.SpawnDistance;
	}

	private void SpawnDeliveryElements()
	{
		Vector3 pickupPos = GetRandomPosition();
		Vector3 deliveryPos = GetRandomPosition();

		int safetyCounter = 0;
		while (Vector3.Distance(pickupPos, deliveryPos) < _data.SpawnDistance * 0.5f && safetyCounter < 10)
		{
			deliveryPos = GetRandomPosition();
			safetyCounter++;
		}

		SpawnZone(pickupPos, true);
		SpawnVisual(_deliveryPickupPrefab, pickupPos, true);

		SpawnZone(deliveryPos, false);
		SpawnVisual(_deliveryTargetPrefab, deliveryPos, false);

		PublishProgress("픽업 지점으로 이동");
	}

	private void SpawnRepairElements()
	{
		Vector3 repairPos = GetRandomPosition();
		SpawnZone(repairPos, true);
		SpawnVisual(_repairTargetPrefab, repairPos, true);

		for (int i = 0; i < _data.PartCount; i++)
		{
			Vector3 partPos = GetRandomPosition();
			SpawnZone(partPos, true);

			GameObject partPrefab = null;
			if (_repairPartPrefabs != null && _repairPartPrefabs.Length > 0)
				partPrefab = _repairPartPrefabs[i % _repairPartPrefabs.Length];
			SpawnVisual(partPrefab, partPos, true);
		}

		PublishProgress($"부품 수집 0/{_data.PartCount}");
	}

	private void SpawnEscortElements()
	{
		Vector3 startPos = GetRandomPosition();
		_escortDestination = GetRandomPosition();

		int safetyCounter = 0;
		while (Vector3.Distance(startPos, _escortDestination) < _data.SpawnDistance && safetyCounter < 10)
		{
			_escortDestination = GetRandomPosition();
			safetyCounter++;
		}

		float distance = Vector3.Distance(startPos, _escortDestination);
		_escortSpeed = distance / (_data.TimeLimit * 0.7f);

		_escortTarget = SpawnVisual(_escortTargetPrefab, startPos, true);
		SpawnZone(_escortDestination, true);
		SpawnVisual(_escortDestinationPrefab, _escortDestination, true);

		PublishProgress("호위 대상에게 접근");
	}

	private void SpawnCaptureElements()
	{
		int zoneCount = Mathf.Max(1, _data.PartCount);

		for (int i = 0; i < zoneCount; i++)
		{
			Vector3 capturePos = GetRandomPosition();
			SpawnZone(capturePos, true);
			SpawnVisual(_captureZonePrefab, capturePos, true);
		}

		PublishProgress($"점령 구역 내 적 처치 0/{_data.KillCount}");
	}

	private void SpawnZone(Vector3 pos, bool active)
	{
		if (_zonePrefab == null)
			return;

		GameObject zone = Instantiate(_zonePrefab, pos, _zonePrefab.transform.rotation);

		float radius = GetRadius();
		zone.transform.localScale = new Vector3(radius * 2f, radius * 2f, 1f);

		_spawnedZones.Add(zone);

		QuestZone questZone = zone.GetComponent<QuestZone>();
		if (questZone != null)
			questZone.SetFillAmount(0f);
		_spawnedQuestZones.Add(questZone);

		if (active)
			ShowZone(_spawnedZones.Count - 1);
		else
			zone.SetActive(false);
	}

	private void ShowZone(int index)
	{
		if (index < 0 || index >= _spawnedZones.Count)
			return;

		GameObject zone = _spawnedZones[index];
		if (zone == null)
			return;

		zone.SetActive(true);

		SpriteRenderer sr = zone.GetComponentInChildren<SpriteRenderer>();
		Color color = sr != null ? sr.color : Color.white;
		EventBus.Publish(new Quest.ZoneSpawned { Target = zone.transform, Color = color });
	}

	private void HideZone(int index)
	{
		if (index < 0 || index >= _spawnedZones.Count)
			return;

		GameObject zone = _spawnedZones[index];
		if (zone == null)
			return;

		zone.SetActive(false);
		EventBus.Publish(new Quest.ZoneHidden { Target = zone.transform });
	}

	private void UpdateZoneFill(int index, float fill)
	{
		if (index < 0 || index >= _spawnedQuestZones.Count)
			return;

		QuestZone zone = _spawnedQuestZones[index];
		if (zone != null)
			zone.SetFillAmount(fill);
	}

	private GameObject SpawnVisual(GameObject prefab, Vector3 pos, bool active)
	{
		if (prefab == null)
		{
			_spawnedVisuals.Add(null);
			return null;
		}

		GameObject visual = Instantiate(prefab, pos, Quaternion.identity);
		visual.SetActive(active);
		_spawnedVisuals.Add(visual);
		return visual;
	}

	private void CleanupElements()
	{
		foreach (var zone in _spawnedZones)
		{
			if (zone != null)
			{
				EventBus.Publish(new Quest.ZoneHidden { Target = zone.transform });
				Destroy(zone);
			}
		}
		_spawnedZones.Clear();
		_spawnedQuestZones.Clear();

		foreach (var visual in _spawnedVisuals)
		{
			if (visual != null)
				Destroy(visual);
		}
		_spawnedVisuals.Clear();

		_escortTarget = null;
	}

	private void ResetQuestState()
	{
		_collectedParts = 0;
		_killCount = 0;
		_hasPickedUp = false;
		_currentProgress = 0f;
	}
}
