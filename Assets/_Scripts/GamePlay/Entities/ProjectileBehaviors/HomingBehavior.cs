using UnityEngine;
using Newtonsoft.Json;

public class HomingBehavior : IMovementBehavior
{
	private ProjectileController _controller;
	private Transform _transform;
	private Rigidbody _rb;
	private Params _params;
	private Transform _target;
	private float _startTime;
	private bool _isEjecting;

	private class Params
	{
		public float turnRate = 180f;
		public float detectRadius = 20f;
		public float preDelay = 0f;
		public string launchMode = "Direct"; // "Direct", "Vertical"
		public float ejectHeight = 10f;
	}

	public void Initialize(ProjectileController controller, string jsonParams)
	{
		_controller = controller;
		_transform = controller.transform;
		_rb = controller.GetComponent<Rigidbody>();
		_rb.useGravity = false;
		_startTime = Time.time;

		if (!string.IsNullOrEmpty(jsonParams))
			_params = JsonConvert.DeserializeObject<Params>(jsonParams);
		else
			_params = new Params();

		FindTarget();

		if (_params.launchMode == "Vertical")
		{
			_isEjecting = true;
			_transform.rotation = Quaternion.LookRotation(Vector3.up);
			if (controller.Owner != null)
			{
				Vector3 spawnPos = controller.Owner.position;
				spawnPos.y = 0f;
				_transform.position = spawnPos;
			}
		}
	}

	public void UpdateBehavior()
	{
		float speed = _controller.Data.Speed;

		if (_isEjecting)
		{
			// VLS Logic: Fly Upwards
			_rb.linearVelocity = Vector3.up * speed;

			// Check if reached apex or time passed? Simple height check relative to start?
			// For simplicity, let's use time or just check Y.
			// Let's assume ejectHeight is absolute Y gain.
			// Actually simpler: Fly up for a short duration based on speed/height.
			float ejectDuration = _params.ejectHeight / speed;

			if (Time.time - _startTime > ejectDuration)
			{
				_isEjecting = false;
				FindTarget(); // Re-acquire target
			}
			return;
		}

		if (Time.time - _startTime < _params.preDelay)
		{
			_rb.linearVelocity = _transform.forward * speed;
			return;
		}

		if (_target == null || !_target.gameObject.activeInHierarchy)
		{
			FindTarget();
			if (_target == null)
			{
				_rb.linearVelocity = _transform.forward * speed;
				return;
			}
		}



		// Homing Logic
		Vector3 direction = (_target.position - _transform.position).normalized;
		Quaternion lookRotation = Quaternion.LookRotation(direction);
		_transform.rotation = Quaternion.RotateTowards(_transform.rotation, lookRotation, _params.turnRate * Time.fixedDeltaTime);
		_rb.linearVelocity = _transform.forward * speed;
	}

	private void FindTarget()
	{
		// Tag is stored in ProjectileData.TargetTag ("Enemy" or "Player")
		string targetTag = _controller.TargetTag;
		if (string.IsNullOrEmpty(targetTag)) return;

		Collider[] hits = Physics.OverlapSphere(_transform.position, _params.detectRadius);
		float closestDist = Mathf.Infinity;
		Transform closest = null;

		foreach (var hit in hits)
		{
			if (hit.CompareTag(targetTag))
			{
				Vector3 dirToTarget = (hit.transform.position - _transform.position).normalized;

				bool isVertical = _transform.forward.y > 0.5f;

				if (isVertical || Vector3.Dot(_transform.forward, dirToTarget) > 0)
				{
					float d = Vector3.Distance(_transform.position, hit.transform.position);
					if (d < closestDist)
					{
						closestDist = d;
						closest = hit.transform;
					}
				}
			}
		}
		_target = closest;
	}
}
