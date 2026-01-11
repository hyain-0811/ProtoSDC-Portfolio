using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using DG.Tweening;

public class EnemyController : MonoBehaviour, IDamageable
{
	#region Enums
	public enum State
	{
		Spawn,
		Move,
		AttackReady,
		Attack,
		Stun,
		ChargeReady,
		Charge,
		SelfDestructReady,
		Dead
	}
	#endregion

	#region Settings
	[Header("Movement Configuration")]
	public float rotationSpeed = 10f;

	[Header("Rotation Mechanics")]
	public float minContinuousRotationSpeed = 30f;
	public float maxContinuousRotationSpeed = 90f;

	[Header("Combat Configuration")]
	public float knockbackForce = 5f;

	[Header("Feedback Settings")]
	public float shakeDuration = 0.3f;
	public float shakeStrength = 0.5f;
	public int shakeVibrato = 10;

	[Header("Ranged Logic")]
	public Transform firePoint;

	[Header("Attack Timing")]
	[SerializeField] protected float _preFireDelay = 1.0f;
	[SerializeField] protected float _postFireDelay = 0.5f;

	[Header("Behaviors")]
	[SerializeField] protected List<EnemyBehaviorBase> _behaviors = new List<EnemyBehaviorBase>();

	[Header("Physics (Auto-Assigned)")]
	[SerializeField] protected SphereCollider separationCollider;
	#endregion

	#region State & Fields
	protected Action _onUpdate;
	protected Action _onFixedUpdate;
	protected Action _onExit;

	protected State _currentState;
	protected float _stateTimer;
	protected float _stunDuration;
	protected bool _isDead;
	protected bool _isElite;

	protected EnemyData _enemyData;
	protected float _maxHealth;
	protected float _currentHealth;
	protected float _moveSpeed;
	protected float _damage;

	protected int _gradeIndex;

	protected float _fireCooldown;
	protected float _nextFireTime;
	protected float _attackCooldown = 1f;
	protected float _lastContactTime;

	protected Vector3 _driftDirection;
	protected Vector3 _originalScale;
	protected float _currentRotationSpeed;
	protected int _rotationDirection;
	protected Vector3 _rotationAxis;

	protected float _despawnDistance;
	protected float _despawnCheckInterval = 0.5f;
	protected float _despawnCheckTimer;
	#endregion

	#region Components
	protected Rigidbody _rb;
	protected Camera _mainCamera;
	protected Transform _playerTransform;
	protected ScenarioManager _scenarioManager;
	protected List<TrailRenderer> _trailRenderers;
	protected OutlineObject _eliteOutline;
	protected DissolveEffectController _dissolveController;
	#endregion

	#region Properties (Behavior Access)
	public State CurrentState { get { return _currentState; } }
	public float CurrentHealth { get { return _currentHealth; } }
	public float MaxHealth { get { return _maxHealth; } }
	public bool IsEnemy { get { return true; } }
	public bool IsElite { get { return _isElite; } }
	public Rigidbody Rb { get { return _rb; } }
	public Transform PlayerTransform { get { return _playerTransform; } }
	public EnemyData Data { get { return _enemyData; } }
	public float MoveSpeed { get { return _moveSpeed; } }
	public float Damage { get { return _damage; } }
	public Transform FirePoint { get { return firePoint; } }
	public bool IsRangedUnit { get { return CheckIsRangedUnit(); } }
	public bool ShouldFacePlayer { get { return CheckShouldFacePlayer(); } }
	#endregion

	#region Unity Lifecycle
	protected virtual void Awake()
	{
		_originalScale = transform.localScale;
		_rb = GetComponent<Rigidbody>();
		_mainCamera = Camera.main;

		_trailRenderers = new List<TrailRenderer>();
		GetComponentsInChildren(true, _trailRenderers);

		foreach (var trail in _trailRenderers)
		{
			trail.enabled = false;
		}
	}

	protected virtual void OnDisable()
	{
		foreach (var behavior in _behaviors)
		{
			if (behavior != null)
				behavior.CleanupTelegraph();
		}

		if (_eliteOutline != null)
		{
			Destroy(_eliteOutline);
			_eliteOutline = null;
		}
	}

	protected virtual void Update()
	{
		if (_isDead)
			return;

		_onUpdate?.Invoke();

		foreach (var behavior in _behaviors)
		{
			if (behavior != null)
				behavior.OnUpdate(this);
		}

		HandleDespawnLogic();
	}

	protected virtual void FixedUpdate()
	{
		if (_isDead)
			return;

		_onFixedUpdate?.Invoke();

		foreach (var behavior in _behaviors)
		{
			if (behavior != null)
				behavior.OnFixedUpdate(this);
		}
	}

	protected virtual void OnCollisionStay(Collision collision)
	{
		if (_isDead)
			return;
		ProcessContactDamage(collision);
	}
	#endregion

	#region Initialization
	public virtual void Initialize(EnemyData data, Transform playerTransform, ScenarioManager scenarioManager, int overrideGradeIndex = -1)
	{
		ResetInternalState();

		_enemyData = data;
		_playerTransform = playerTransform;
		_scenarioManager = scenarioManager;

		CalculateStats(overrideGradeIndex);
		InitializeRotationLogic();
		InitializeCombatLogic();
		InitializeDespawnSettings();
		InitializeBehaviors();

		if (gameObject.activeInHierarchy)
		{
			StartCoroutine(EnableTrailsRoutine());
		}

		TransitionTo(State.Spawn);
	}

	protected virtual void ResetInternalState()
	{
		_isDead = false;
		_isElite = false;
		transform.localScale = _originalScale;

		if (_eliteOutline != null)
			_eliteOutline.enabled = false;

		if (_rb != null)
		{
			_rb.linearDamping = 0f;
			_rb.linearVelocity = Vector3.zero;
		}
	}



	protected virtual void CalculateStats(int overrideGradeIndex)
	{
		_gradeIndex = overrideGradeIndex;
		var settings = GameManager.Instance.Settings.enemyStatSettings;

		_maxHealth = GameUtils.GetEnemyHealthByGrade(_gradeIndex, 1.0f, settings);
		_currentHealth = _maxHealth;
		_moveSpeed = _enemyData.MoveSpeed;
		_damage = GameUtils.GetEnemyDamageByGrade(_gradeIndex, 1.0f, settings);

		if (separationCollider != null)
		{
			separationCollider.radius = settings.unitPhysicalRadius;
		}
	}

	protected virtual void InitializeRotationLogic()
	{
		_currentRotationSpeed = UnityEngine.Random.Range(minContinuousRotationSpeed, maxContinuousRotationSpeed);
		_rotationDirection = (UnityEngine.Random.value > 0.5f) ? 1 : -1;

		_rotationAxis = new Vector3(
			UnityEngine.Random.Range(-1f, 1f),
			UnityEngine.Random.Range(-1f, 1f),
			0
		).normalized;

		if (_rotationAxis == Vector3.zero)
			_rotationAxis = Vector3.up;
	}

	protected virtual void InitializeCombatLogic()
	{
		_fireCooldown = _enemyData.ReloadTime;
		_nextFireTime = 0f;
		_lastContactTime = -_attackCooldown;
	}

	protected virtual void InitializeDespawnSettings()
	{
		_despawnDistance = (_scenarioManager != null) ? _scenarioManager.MaxSpawnDistance + 5f : 60f;
		_despawnCheckTimer = 0f;
	}

	protected virtual void InitializeBehaviors()
	{
		_behaviors.Clear();

		if (string.IsNullOrEmpty(_enemyData.Behaviors))
			return;

		string[] behaviorNames = _enemyData.Behaviors.Split(',');
		foreach (string behaviorName in behaviorNames)
		{
			string trimmed = behaviorName.Trim();
			if (string.IsNullOrEmpty(trimmed))
				continue;

			EnemyBehaviorBase behavior = GetOrAddBehavior(trimmed);
			if (behavior != null)
				_behaviors.Add(behavior);
		}
	}

	protected EnemyBehaviorBase GetOrAddBehavior(string behaviorName)
	{
		switch (behaviorName)
		{
			case "Chase":
				var chase = GetComponent<ChaseBehavior>();
				if (chase == null)
					chase = gameObject.AddComponent<ChaseBehavior>();
				return chase;
			case "Static":
				var staticB = GetComponent<StaticBehavior>();
				if (staticB == null)
					staticB = gameObject.AddComponent<StaticBehavior>();
				return staticB;
			case "Drift":
				var drift = GetComponent<DriftBehavior>();
				if (drift == null)
					drift = gameObject.AddComponent<DriftBehavior>();
				drift.SetDriftDirection(_driftDirection);
				return drift;
			case "Charge":
				var charge = GetComponent<ChargeBehavior>();
				if (charge == null)
					charge = gameObject.AddComponent<ChargeBehavior>();
				return charge;
			case "SelfDestruct":
				var selfDestruct = GetComponent<SelfDestructBehavior>();
				if (selfDestruct == null)
					selfDestruct = gameObject.AddComponent<SelfDestructBehavior>();
				return selfDestruct;
			case "Ranged":
				var ranged = GetComponent<RangedAttackBehavior>();
				if (ranged == null)
					ranged = gameObject.AddComponent<RangedAttackBehavior>();
				ranged.SetFireDelays(_preFireDelay, _postFireDelay);
				return ranged;
			case "CircularBombardment":
				var bombardment = GetComponent<CircularBombardmentBehavior>();
				if (bombardment == null)
					bombardment = gameObject.AddComponent<CircularBombardmentBehavior>();
				return bombardment;
			case "MultiLaser":
				var laser = GetComponent<MultiLaserBehavior>();
				if (laser == null)
					laser = gameObject.AddComponent<MultiLaserBehavior>();
				return laser;
			default:
				return null;
		}
	}

	public void InitializeElite()
	{
		GameSettingsManager.EnemyStatSettings settings = GameManager.Instance.Settings.enemyStatSettings;
		_isElite = true;

		float originalHp = _maxHealth;
		_maxHealth = originalHp * settings.eliteHealthMultiplier;
		_currentHealth = _maxHealth;

		SetupEliteOutline(settings.eliteOutlineColor);
		transform.localScale *= 1.2f;
	}

	protected virtual void SetupEliteOutline(Color color)
	{
		if (_eliteOutline == null)
		{
			_eliteOutline = GetComponent<OutlineObject>();
			if (_eliteOutline == null)
				_eliteOutline = gameObject.AddComponent<OutlineObject>();
		}

		if (_eliteOutline != null)
		{
			_eliteOutline.enabled = true;
			_eliteOutline.SetColor(color);
		}
	}
	#endregion

	#region State Machine
	public void ConfigureTelegraphs(TelegraphVisual chargePrefab, TelegraphVisual minerPrefab)
	{
		foreach (var behavior in _behaviors)
		{
			if (behavior == null)
				continue;

			if (behavior is ChargeBehavior)
				behavior.ConfigureTelegraph(chargePrefab, transform);
			else if (behavior is SelfDestructBehavior)
				behavior.ConfigureTelegraph(minerPrefab, transform);
		}
	}

	protected virtual void TransitionTo(State newState)
	{
		if (_isDead && newState != State.Spawn)
			return;

		_onExit?.Invoke();
		foreach (var behavior in _behaviors)
		{
			if (behavior != null)
				behavior.OnExit(this);
		}

		_currentState = newState;
		_stateTimer = 0f;

		switch (newState)
		{
			case State.Spawn:
				_onUpdate = State_Spawn_Update;
				_onFixedUpdate = State_Spawn_FixedUpdate;
				_onExit = null;
				State_Spawn_Enter();
				break;

			case State.Move:
				_onUpdate = State_Move_Update;
				_onFixedUpdate = State_Move_FixedUpdate;
				_onExit = null;
				break;

			case State.AttackReady:
				_onUpdate = null;
				_onFixedUpdate = null;
				_onExit = null;
				break;

			case State.Attack:
				_onUpdate = null;
				_onFixedUpdate = null;
				_onExit = null;
				break;

			case State.ChargeReady:
				_onUpdate = null;
				_onFixedUpdate = null;
				_onExit = null;
				break;

			case State.Charge:
				_onUpdate = null;
				_onFixedUpdate = null;
				_onExit = null;
				break;

			case State.SelfDestructReady:
				_onUpdate = null;
				_onFixedUpdate = null;
				_onExit = null;
				break;

			case State.Stun:
				_onUpdate = State_Stun_Update;
				_onFixedUpdate = State_Stun_FixedUpdate;
				_onExit = State_Stun_Exit;
				State_Stun_Enter();
				break;

			case State.Dead:
				_onUpdate = null;
				_onFixedUpdate = State_Dead_FixedUpdate;
				_onExit = null;
				State_Dead_Enter();
				break;
		}

		foreach (var behavior in _behaviors)
		{
			if (behavior != null)
				behavior.OnEnter(this);
		}
	}

	public void TransitionToMove() { TransitionTo(State.Move); }
	public void TransitionToAttack() { TransitionTo(State.AttackReady); }
	public void TransitionToChargeReady() { TransitionTo(State.ChargeReady); }
	public void TransitionToSelfDestructReady() { TransitionTo(State.SelfDestructReady); }
	public void TransitionToDead() { TransitionTo(State.Dead); }

	public void SetStateWithoutCallbacks(State newState)
	{
		_currentState = newState;
	}

	protected virtual void State_Spawn_Enter() { TransitionTo(State.Move); }
	protected virtual void State_Spawn_Update() { }
	protected virtual void State_Spawn_FixedUpdate() { _rb.linearVelocity = Vector3.zero; }

	protected virtual void State_Move_Update()
	{
	}

	protected virtual void State_Move_FixedUpdate()
	{
	}



	protected virtual void State_Stun_Enter()
	{
		_rb.linearDamping = 5f;
		_rb.linearVelocity = Vector3.zero;
	}

	protected virtual void State_Stun_Exit() { _rb.linearDamping = 0f; }

	protected virtual void State_Stun_Update()
	{
		_stateTimer += Time.deltaTime;
		if (_stateTimer >= _stunDuration)
		{
			TransitionTo(State.Move);
		}
	}

	protected virtual void State_Stun_FixedUpdate() { }

	protected virtual void State_Dead_Enter()
	{
		_isDead = true;
		_rb.linearVelocity = Vector3.zero;
		ProcessDeath();
	}

	protected virtual void State_Dead_FixedUpdate() { _rb.linearVelocity = Vector3.zero; }


	#endregion

	#region Helper Methods

	protected virtual IEnumerator EnableTrailsRoutine()
	{
		foreach (var tr in _trailRenderers)
			tr.Clear();

		yield return null;

		foreach (var tr in _trailRenderers)
			tr.enabled = true;
	}

	protected virtual bool CheckIsRangedUnit()
	{
		foreach (var behavior in _behaviors)
		{
			if (behavior is RangedAttackBehavior)
				return true;
		}
		return false;
	}

	protected virtual bool CheckShouldFacePlayer()
	{
		foreach (var behavior in _behaviors)
		{
			if (behavior is ChaseBehavior || behavior is ChargeBehavior || behavior is SelfDestructBehavior || behavior is RangedAttackBehavior)
				return true;
		}
		return false;
	}

	public virtual void RotateTowards(Vector3 direction)
	{
		if (direction == Vector3.zero)
			return;

		float targetAngle = Mathf.Atan2(direction.x, direction.z) * Mathf.Rad2Deg;
		Vector3 euler = transform.localEulerAngles;
		euler.y = Mathf.LerpAngle(euler.y, targetAngle, rotationSpeed * Time.fixedDeltaTime);
		transform.localEulerAngles = new Vector3(0, euler.y, 0);
	}

	public virtual void RotateContinuously()
	{
		Vector3 euler = transform.localEulerAngles;
		euler.y += _rotationAxis.x * _currentRotationSpeed * _rotationDirection * Time.fixedDeltaTime;
		transform.localEulerAngles = new Vector3(0, euler.y, 0);
	}

	protected virtual void ProcessContactDamage(Collision collision)
	{
		if (Time.time <= _lastContactTime + _attackCooldown)
			return;

		GameObject target = collision.gameObject;
		bool didHit = false;

		if (target.CompareTag("Player"))
		{
			target.GetComponent<PlayerController>()?.TakeDamage(_damage, Vector3.zero, false);
			didHit = true;

			foreach (var behavior in _behaviors)
			{
				if (behavior is ChargeBehavior chargeBehavior)
					chargeBehavior.OnPlayerCollision(this);
			}
		}
		else if (target.CompareTag("Drone"))
		{
			target.GetComponent<CombatDroneController>()?.TakeDamage(_damage, Vector3.zero, false);
			target.GetComponent<ItemDroneController>()?.TakeDamage(_damage, Vector3.zero, false);
			didHit = true;
		}

		if (didHit)
		{
			_lastContactTime = Time.time;
		}
	}

	protected virtual void ProcessDeath()
	{
		EventBus.Publish(new Vfx.Play { VfxType = Vfx.Type.Explosion, Position = transform.position });

		GameManager.Instance.itemDropManager.ProcessDropByGrade(
			transform.position,
			_gradeIndex,
			_isElite
		);
		GameManager.Instance.IncrementEnemiesKilled(_enemyData.ID);

 EventBus.Publish(new Enemy.Death { EnemyInstance = this.gameObject, Experience = 0, DeathSound = _enemyData?.DeathSound });

		ReturnToPool();
		_scenarioManager?.RemoveEnemy(this, false);
	}

	protected virtual void ReturnToPool()
	{
		foreach (var behavior in _behaviors)
		{
			if (behavior != null)
				behavior.CleanupTelegraph();
		}

		foreach (var tr in _trailRenderers)
		{
			if (tr == null)
				continue;
			tr.Clear();
			tr.enabled = false;
		}

		if (TryGetComponent(out PoolableObject poolable))
		{
			poolable.ReturnToPool();
		}
		else
		{
			Destroy(gameObject);
		}
	}

	protected virtual void HandleDespawnLogic()
	{
		_despawnCheckTimer += Time.deltaTime;
		if (_despawnCheckTimer < _despawnCheckInterval)
			return;
		_despawnCheckTimer = 0f;

		if (ShouldDespawn())
		{
			ReturnToPool();
			_scenarioManager?.RemoveEnemy(this, true);
		}
	}

	protected virtual bool ShouldDespawn()
	{
		if (_mainCamera != null)
		{
			Vector3 vpPos = _mainCamera.WorldToViewportPoint(transform.position);
			float margin = (_scenarioManager != null) ? _scenarioManager.DespawnMargin : 1.3f;
			float offset = margin - 1.0f;

			return (vpPos.x < -offset || vpPos.x > margin || vpPos.y < -offset || vpPos.y > margin);
		}
		else if (_playerTransform != null)
		{
			float distSq = Vector3.SqrMagnitude(transform.position - _playerTransform.position);
			return distSq > _despawnDistance * _despawnDistance;
		}
		return false;
	}



	#endregion

	#region Public API
	public void TakeDamage(float damage)
	{
		TakeDamage(damage, Vector3.zero, false);
	}

	public void TakeDamage(float damage, Vector3 hitDirection, bool isCriticalHit)
	{
		if (damage <= 0 || _isDead)
			return;

		// [BALANCE] 통합 데미지 로드 (v1.8)
		// Debug.Log($"[BALANCE] Time: {Time.time:F2}, [DMG] Dmg: {damage:F1}, Enemy: {_enemyData.ID}, HP: {(_currentHealth - damage):F1}");

		_currentHealth -= damage;

		EventBus.Publish(new Vfx.Play
		{
			VfxType = Vfx.Type.DamageText,
			Position = transform.position,
			DamageAmount = damage,
			IsCritical = isCriticalHit
		});

		if (hitDirection != Vector3.zero && _rb != null)
		{
			_rb.AddForce(hitDirection * knockbackForce, ForceMode.Impulse);
		}

		transform.DOShakePosition(shakeDuration, shakeStrength, shakeVibrato);

		if (_currentHealth <= 0)
		{
			_currentHealth = 0;
			TransitionTo(State.Dead);
		}
	}

	public void ApplyKnockback(Vector3 force, float stunDuration)
	{
		if (_isDead)
			return;

		_stunDuration = stunDuration;
		TransitionTo(State.Stun);
		_rb.linearVelocity = Vector3.zero;
		_rb.AddForce(force, ForceMode.VelocityChange);
	}

	public void SetMovementStateTemporarilyDisabled(float duration)
	{
		ApplyKnockback(Vector3.zero, duration);
	}

	public void EnableMovement()
	{
		if (_currentState == State.Stun)
			TransitionTo(State.Move);
	}

	public void ConfigureMovement(float? speed = null, Vector3? direction = null)
	{
		if (speed.HasValue)
			_moveSpeed = speed.Value;
		if (direction.HasValue)
			_driftDirection = direction.Value.normalized;

		InitializeBehaviors();
	}

	public void ConfigureSpawnEffect(Material dissolveMaterial)
	{
		if (_dissolveController == null)
		{
			_dissolveController = GetComponent<DissolveEffectController>();
			if (_dissolveController == null)
				_dissolveController = gameObject.AddComponent<DissolveEffectController>();
		}
		_dissolveController.Initialize(dissolveMaterial);
	}

	public void PlaySpawnEffect()
	{
		if (_dissolveController == null)
			_dissolveController = GetComponent<DissolveEffectController>();
		_dissolveController?.PlaySpawnEffect();
	}
	#endregion
}
