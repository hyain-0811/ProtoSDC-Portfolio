using UnityEngine;
using Newtonsoft.Json;

public class AreaBehavior : IMovementBehavior
{
	private ProjectileController _controller;
	private Params _params;
	private float _lastTickTime;

	private class Params
	{
		public float radius = 5f;
		public float tickRate = 0.5f;
		public float inheritDamage = 1.0f;
	}

	public void Initialize(ProjectileController controller, string jsonParams)
	{
		_controller = controller;
		var rb = controller.GetComponent<Rigidbody>();
		rb.linearVelocity = Vector3.zero;
		rb.isKinematic = true;

		if (!string.IsNullOrEmpty(jsonParams))
			_params = JsonConvert.DeserializeObject<Params>(jsonParams);
		else
			_params = new Params();

		// Area attacks persist/hit multiple targets (Infinite Penetration)
		_controller.PenetrationCount = -1;

		_controller.transform.localScale = Vector3.one * (_params.radius * 2f);

		if (_params.tickRate <= 0)
		{
			DealDamage();
		}
	}

	public void UpdateBehavior()
	{
		if (_params.tickRate > 0)
		{
			if (Time.time - _lastTickTime >= _params.tickRate)
			{
				DealDamage();
				_lastTickTime = Time.time;
			}
		}
	}

	private void DealDamage()
	{
		Collider[] hits = Physics.OverlapSphere(_controller.transform.position, _params.radius);
		foreach (var hit in hits)
		{
			var damageable = hit.GetComponent<IDamageable>();
			if (damageable != null)
			{
				_controller.HandleHit(damageable, hit.transform.position);
			}
		}
	}
}
