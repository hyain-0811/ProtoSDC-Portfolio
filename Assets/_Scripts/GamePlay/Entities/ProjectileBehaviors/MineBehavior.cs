using UnityEngine;
using Newtonsoft.Json;

public class MineBehavior : IMovementBehavior, IOnProjectileDeath
{
	private ProjectileController _controller;
	private Params _params;
	private float _armTimer;
	private float _fuseTimer;
	private bool _isArmed;
	private bool _isTriggered;
	private bool _hasExploded;

	private class Params
	{
		public float triggerRadius = 3f;
		public float fuseDelay = 0.5f;
		public float armDelay = 0.5f;
	}

	public void Initialize(ProjectileController controller, string jsonParams)
	{
		_controller = controller;
		var rb = controller.GetComponent<Rigidbody>();
		if (rb != null)
		{
			rb.linearVelocity = Vector3.zero;
			rb.isKinematic = true;
		}

		if (!string.IsNullOrEmpty(jsonParams))
			_params = JsonConvert.DeserializeObject<Params>(jsonParams);
		else
			_params = new Params();

		SetSpawnPosition();

		_armTimer = 0f;
		_fuseTimer = 0f;
		_isArmed = false;
		_isTriggered = false;
		_hasExploded = false;
	}

	private void SetSpawnPosition()
	{
		Vector3 spawnPos = Vector3.zero;

		if (_controller.Owner != null)
		{
			var playerController = _controller.Owner.GetComponent<PlayerController>();
			if (playerController != null && playerController.EjectPoint != null)
			{
				spawnPos = playerController.EjectPoint.position;
			}
			else
			{
				spawnPos = _controller.Owner.position;
			}
		}

		spawnPos.y = 0f;
		_controller.transform.position = spawnPos;
	}

	public void UpdateBehavior()
	{
		if (_hasExploded) return;

		if (!_isArmed)
		{
			_armTimer += Time.deltaTime;
			if (_armTimer >= _params.armDelay)
				_isArmed = true;
			return;
		}

		if (_isTriggered)
		{
			_fuseTimer += Time.deltaTime;
			if (_fuseTimer >= _params.fuseDelay)
			{
				Explode();
			}
			return;
		}

		Collider[] hits = Physics.OverlapSphere(_controller.transform.position, _params.triggerRadius);
		foreach (var hit in hits)
		{
			if (hit.CompareTag(_controller.TargetTag))
			{
				_isTriggered = true;
				break;
			}
		}
	}

	public void OnDeath()
	{
		Explode();
	}

	private void Explode()
	{
		if (_hasExploded) return;
		_hasExploded = true;

		string subID = _controller.Data.SubProjectileID;
		if (!string.IsNullOrEmpty(subID))
		{
			ProjectileData subData = DataManager.Instance.GetProjectileData(subID);
			if (subData != null)
			{
				GameObject obj = PoolManager.Instance.GetPooledObject(subData.Asset);
				if (obj != null)
				{
					obj.transform.position = _controller.transform.position;
					obj.transform.rotation = Quaternion.identity;

					if (obj.TryGetComponent<IProjectile>(out var p))
					{
						p.SourceID = _controller.SourceID;
						p.Initialize(new ProjectileInitParams
						{
							Data = subData,
							Damage = _controller.GetDamage(),
							Luck = 0,
							TargetTag = _controller.TargetTag,
							Owner = _controller.Owner,
							Lifetime = subData.Lifetime
						});
					}
				}
			}
		}

		_controller.ReturnToPool();
	}
}


