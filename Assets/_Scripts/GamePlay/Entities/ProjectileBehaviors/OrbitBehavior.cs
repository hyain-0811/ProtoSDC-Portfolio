using UnityEngine;
using Newtonsoft.Json;

public class OrbitBehavior : IMovementBehavior
{
	private ProjectileController _controller;
	private Transform _center;
	private Params _params;
	private float _currentAngle;
	private float _currentRadius;

	private class Params
	{
		public string pattern = "Ring";
		public float radius = 3f;
		public float angularSpeed = 90f;
		public float expandRate = 0f;
		public float novaSpeed = 10f;
		public bool blockProjectiles = false;
		public float knockbackForce = 0f;
	}

	public void Initialize(ProjectileController controller, string jsonParams)
	{
		_controller = controller;
		var rb = controller.GetComponent<Rigidbody>();
		rb.isKinematic = true;

		if (_controller.Owner != null)
		{
			_center = _controller.Owner;
		}
		else
		{
			_center = null;
		}

		if (!string.IsNullOrEmpty(jsonParams))
			_params = JsonConvert.DeserializeObject<Params>(jsonParams);
		else
			_params = new Params();

		_currentRadius = _params.radius;

		_controller.PenetrationCount = -1;

		if (_center != null)
		{
			Vector3 offset = controller.transform.position - _center.position;
			_currentAngle = Mathf.Atan2(offset.z, offset.x) * Mathf.Rad2Deg;
		}
	}

	public void UpdateBehavior()
	{
		if (_center == null) return;

		float finalAngularSpeed = _params.angularSpeed * _controller.SpeedMultiplier;
		_currentAngle += finalAngularSpeed * Time.deltaTime;
		_currentRadius += _params.expandRate * Time.deltaTime;

		Vector3 offset = new Vector3(Mathf.Cos(_currentAngle * Mathf.Deg2Rad), 0, Mathf.Sin(_currentAngle * Mathf.Deg2Rad)) * _currentRadius;
		_controller.transform.position = _center.position + offset;

		if (_params.pattern == "Radial")
		{
			Vector3 outwardDir = (_controller.transform.position - _center.position).normalized;
			if (outwardDir != Vector3.zero)
				_controller.transform.rotation = Quaternion.LookRotation(outwardDir);
		}

		if (_params.blockProjectiles || _params.knockbackForce > 0)
		{
			HandleCollisions();
		}
	}

	private void HandleCollisions()
	{
		float checkRadius = 0.5f;
		Collider[] hits = Physics.OverlapSphere(_controller.transform.position, checkRadius);

		foreach (var hit in hits)
		{
			if (hit.gameObject == _controller.gameObject) continue;

			if (_params.blockProjectiles)
			{
				var projectile = hit.GetComponent<ProjectileController>();
				if (projectile != null && projectile.TargetTag == "Player")
				{
					var poolable = projectile.GetComponent<PoolableObject>();
					if (poolable != null)
						poolable.ReturnToPool();
				}
			}

			if (_params.knockbackForce > 0)
			{
				if (hit.CompareTag(_controller.TargetTag))
				{
					Vector3 pushDir = (hit.transform.position - _center.position).normalized;
					var rb = hit.GetComponent<Rigidbody>();
					if (rb != null)
					{
						rb.AddForce(pushDir * _params.knockbackForce, ForceMode.Impulse);
					}
				}
			}
		}
	}
}

