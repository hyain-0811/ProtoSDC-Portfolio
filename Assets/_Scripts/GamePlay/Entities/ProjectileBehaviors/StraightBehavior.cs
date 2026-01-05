using UnityEngine;
using Newtonsoft.Json;

public class StraightBehavior : IMovementBehavior
{
	private ProjectileController _controller;
	private Rigidbody _rb;
	private Transform _transform;
	private Params _params;
	private float _currentSpeed;

	private class Params
	{
		public float acceleration = 0f;
		public float gravity = 0f;
		public float initialPitch = 0f;
		public bool pingPong = false;
		public string targetMode = "Fixed";
		public float offsetAngle = 0f;
		public float spreadAngle = 0f;
		public float detectRadius = 15f;
	}

	public void Initialize(ProjectileController controller, string jsonParams)
	{
		_controller = controller;
		_rb = controller.GetComponent<Rigidbody>();
		_transform = controller.transform;
		_currentSpeed = controller.Data.Speed * controller.SpeedMultiplier;

		if (!string.IsNullOrEmpty(jsonParams))
		{
			_params = JsonConvert.DeserializeObject<Params>(jsonParams);
		}
		else
		{
			_params = new Params();
		}

		_rb.useGravity = false;

		ApplyTargetMode();

		if (_params.initialPitch != 0)
		{
			_transform.Rotate(-_params.initialPitch, 0, 0, Space.Self);
		}

		_rb.linearVelocity = _transform.forward * _currentSpeed;
	}

	private void ApplyTargetMode()
	{
		if (_params.targetMode == "NearestEnemy")
		{
			Transform nearestEnemy = FindNearestEnemy();
			if (nearestEnemy != null)
			{
				Vector3 direction = (nearestEnemy.position - _transform.position).normalized;
				_transform.rotation = Quaternion.LookRotation(direction);
			}
		}
		else if (_params.targetMode == "Random")
		{
			float randomAngle = Random.Range(-_params.spreadAngle, _params.spreadAngle);
			_transform.Rotate(0, randomAngle, 0, Space.Self);
		}
		else
		{
			if (_params.offsetAngle != 0)
			{
				_transform.Rotate(0, _params.offsetAngle, 0, Space.Self);
			}
		}
	}

	private Transform FindNearestEnemy()
	{
		Collider[] hits = Physics.OverlapSphere(_transform.position, _params.detectRadius);
		Transform nearest = null;
		float minDist = float.MaxValue;

		foreach (var hit in hits)
		{
			if (hit.CompareTag(_controller.TargetTag))
			{
				float dist = Vector3.Distance(_transform.position, hit.transform.position);
				if (dist < minDist)
				{
					minDist = dist;
					nearest = hit.transform;
				}
			}
		}

		return nearest;
	}

	public void UpdateBehavior()
	{
		float dt = Time.deltaTime;

		if (_params.acceleration != 0)
		{
			_currentSpeed += _params.acceleration * dt;
		}

		if (_params.gravity > 0)
		{
			_rb.linearVelocity += Vector3.down * _params.gravity * dt;
			if (_rb.linearVelocity.sqrMagnitude > 0.1f)
			{
				_transform.rotation = Quaternion.LookRotation(_rb.linearVelocity);
			}
		}
		else
		{
			_rb.linearVelocity = _transform.forward * _currentSpeed;
		}
	}
}

