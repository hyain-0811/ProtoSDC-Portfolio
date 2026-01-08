using System.Collections.Generic;
using UnityEngine;
using DG.Tweening;

public class ProjectileController : MonoBehaviour, IProjectile
{
	private float _damage;
	private Rigidbody _rb;

	public ProjectileData Data
	{
		get; private set;
	}
	private Tween _returnToPoolTween;
	public string SourceID
	{
		get; set;
	}
	private bool _isCriticalHit;
	private float _playerLuck;
	private Collider _collider;

	private List<ModuleData> _attributes;
	private int _penetrationCount_Removed = 0; // Removed duplicate
	private ModuleData _explosionAttribute = null;
	public float SpeedMultiplier { get; private set; }

	private IMovementBehavior _movementBehavior;
	private IImpactBehavior _impactBehavior;

	private void Awake()
	{
		_rb = GetComponent<Rigidbody>();
		_collider = GetComponent<Collider>();
	}

	public string TargetTag
	{
		get; private set;
	}

	private int _penetrationCount;
	public int PenetrationCount
	{
		get { return _penetrationCount; }
		set { _penetrationCount = value; }
	}

	private Transform _owner;
	public Transform Owner
	{
		get { return _owner; }
	}

	public void Initialize(ProjectileInitParams initParams)
	{
		_owner = initParams.Owner;
		this.enabled = true;

		if (_rb == null)
		{
			_rb = gameObject.AddComponent<Rigidbody>();
			_rb.useGravity = false;
		}

		var meshRenderer = GetComponentInChildren<MeshRenderer>();
		if (meshRenderer != null) meshRenderer.enabled = true;

		var trail = GetComponentInChildren<TrailRenderer>();
		if (trail != null) trail.Clear();

		var particle = GetComponentInChildren<ParticleSystem>();
		if (particle != null)
		{
			particle.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
			particle.Play(true);
		}

		if (_collider == null)
		{
			_collider = gameObject.AddComponent<SphereCollider>();
			_collider.isTrigger = true;
		}

		if (initParams.Data == null)
		{
			Debug.LogError($"Projectile: Initialize called with null ProjectileData for {gameObject.name}. Returning to pool.");
			ReturnToPool();
			return;
		}

		Data = initParams.Data;
		_damage = initParams.Damage;
		_playerLuck = initParams.Luck;
		TargetTag = initParams.TargetTag;
		_isCriticalHit = false;

		_rb.isKinematic = false;
		_rb.linearVelocity = Vector3.zero;
		_rb.angularVelocity = Vector3.zero;

		_penetrationCount = 0;
		_explosionAttribute = null;
		SpeedMultiplier = initParams.SpeedMultiplier > 0 ? initParams.SpeedMultiplier : 1f;

		if (_attributes != null)
		{
			foreach (var attr in _attributes)
			{
				if (attr.AttributeType == "Penetrate")
					_penetrationCount += (int)attr.AttributeValue;
				else if (attr.AttributeType == "Explode")
					_explosionAttribute = attr;
			}
		}

		if (!string.IsNullOrEmpty(TargetTag))
		{
			int layer = (TargetTag == "Enemy") ? LayerMask.NameToLayer("PlayerProjectile") : LayerMask.NameToLayer("EnemyProjectile");
			if (layer != -1) gameObject.layer = layer;
		}

		string moveParamsJson = DataManager.Instance.GetProjectileParam(Data.MovementParams);
		string impactParamsJson = DataManager.Instance.GetProjectileParam(Data.ImpactParams);

		string behaviorType = ExtractBehaviorType(moveParamsJson);
		_movementBehavior = ProjectileBehaviorFactory.CreateMovement(behaviorType);
		_impactBehavior = ProjectileBehaviorFactory.CreateImpact(Data.ImpactType);


		if (_movementBehavior != null)
			_movementBehavior.Initialize(this, moveParamsJson);
		else
		{

			_movementBehavior = new StraightBehavior();
			_movementBehavior.Initialize(this, null);
		}

		if (_impactBehavior != null)
			_impactBehavior.Initialize(this, impactParamsJson);


		bool useCustomCollision = (behaviorType == "Beam" || behaviorType == "Area" || behaviorType == "Instant");
		if (useCustomCollision)
		{
			if (_collider != null) _collider.enabled = false;
			_rb.isKinematic = true;
		}
		else
		{
			if (_collider != null) _collider.enabled = true;
			_rb.isKinematic = false;
		}

		float finalLifetime = (initParams.Lifetime > 0) ? initParams.Lifetime : Data.Lifetime;
		_returnToPoolTween = DOVirtual.DelayedCall(finalLifetime, ReturnToPool);
	}

	private void Update()
	{
		if (_movementBehavior != null)
			_movementBehavior.UpdateBehavior();
	}

	private void FixedUpdate()
	{

	}

	public void SetAttributes(List<ModuleData> attributes)
	{
		_attributes = attributes;
	}

	private void OnDisable()
	{
	}

	private void OnTriggerEnter(Collider hitInfo)
	{
		if (Data == null)
		{
			Debug.LogError($"Projectile: Data is null in OnTriggerEnter for {gameObject.name}.");
			ReturnToPool();
			return;
		}


		IDamageable damageable = hitInfo.GetComponent<IDamageable>();
		if (damageable != null)
		{
			HandleHit(damageable, hitInfo.ClosestPoint(transform.position));
		}
	}

	public void HandleHit(IDamageable damageable, Vector3 hitPoint)
	{
		bool targetsEnemy = (TargetTag == "Enemy");
		bool isTargetHostile = damageable.IsEnemy;

		if (targetsEnemy == isTargetHostile)
		{
			EventBus.Publish(new Vfx.Play
			{
				VfxType = Vfx.Type.Hit,
				Position = hitPoint,
				Rotation = Quaternion.identity
			});

			float finalDamage = _damage;

			if (targetsEnemy && GameManager.Instance != null)
			{
				var luckSettings = GameManager.Instance.Settings.luckSettings;
				float finalCriticalChance = GameUtils.GetFinalCriticalChance(luckSettings.baseCriticalChance, luckSettings.currentLuck, luckSettings.criticalBonusPerLuck, luckSettings.maxCriticalChance);

				if (UnityEngine.Random.value < finalCriticalChance)
				{
					finalDamage *= luckSettings.criticalDamageMultiplier;
					_isCriticalHit = true;
				}
			}

			damageable.TakeDamage(finalDamage, transform.forward, _isCriticalHit);
			GameManager.Instance.AddDamageDealt(SourceID, finalDamage);

			if (_impactBehavior != null)
				_impactBehavior.OnHit(damageable, hitPoint);

			if (_impactBehavior is ChainImpact chain)
				chain.SpawnChain(this, hitPoint, Vector3.up);

			if (_explosionAttribute != null)
			{
				float radius = _explosionAttribute.AttributeValue;
				Collider[] hitColliders = Physics.OverlapSphere(transform.position, radius);
				foreach (var nearbyHit in hitColliders)
				{
					var nearbyDamageable = nearbyHit.GetComponent<IDamageable>();
					if (nearbyDamageable != null && nearbyDamageable != damageable && nearbyDamageable.IsEnemy == isTargetHostile)
					{
						nearbyDamageable.TakeDamage(finalDamage * 0.5f, (nearbyHit.transform.position - transform.position).normalized, false);
					}
				}

				EventBus.Publish(new Vfx.Play
				{
					VfxType = Vfx.Type.AttrExplosion,
					Position = transform.position,
					Rotation = Quaternion.identity,
					Scale = radius * 2
				});
			}
			if (_penetrationCount > 0)
			{
				_penetrationCount--;
			}
			else if (_penetrationCount == 0)
			{
				ReturnToPool();
			}
			// If _penetrationCount < 0 (e.g. -1), it's infinite, so do nothing (keep alive)
		}
	}

	public float GetDamage()
	{
		return _damage;
	}

	public void ReturnToPool()
	{
		if (_movementBehavior is IOnProjectileDeath onDeathBehavior)
		{
			onDeathBehavior.OnDeath();
		}

		if (_collider != null) _collider.enabled = false;
		_returnToPoolTween?.Kill();

		float delay = 0f;

		var trail = GetComponentInChildren<TrailRenderer>();
		if (trail != null)
		{
			delay = Mathf.Max(delay, trail.time);
		}

		var particle = GetComponentInChildren<ParticleSystem>();
		if (particle != null)
		{
			particle.Stop(true, ParticleSystemStopBehavior.StopEmitting);
			delay = Mathf.Max(delay, 2.0f);
		}

		var meshRenderer = GetComponentInChildren<MeshRenderer>();
		if (meshRenderer != null) meshRenderer.enabled = false;

		if (_rb != null)
		{
			_rb.isKinematic = false;
			_rb.linearVelocity = Vector3.zero;
			_rb.angularVelocity = Vector3.zero;
			_rb.isKinematic = true;
		}

		this.enabled = false;

		if (delay > 0)
		{
			DOVirtual.DelayedCall(delay, RealReturnToPool);
		}
		else
		{
			RealReturnToPool();
		}
	}

	private void RealReturnToPool()
	{
		GetComponent<PoolableObject>()?.ReturnToPool();
	}

	private string ExtractBehaviorType(string jsonParams)
	{
		if (string.IsNullOrEmpty(jsonParams))
			return "Straight";

		try
		{
			var parsed = Newtonsoft.Json.Linq.JObject.Parse(jsonParams);
			var typeToken = parsed["behaviorType"];
			if (typeToken != null)
				return typeToken.ToString();
		}
		catch
		{
		}

		return "Straight";
	}
}

