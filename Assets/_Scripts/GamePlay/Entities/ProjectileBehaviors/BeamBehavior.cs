using UnityEngine;
using Newtonsoft.Json;
using System.Collections.Generic;

public class BeamBehavior : IMovementBehavior
{
	private ProjectileController _controller;
	private Params _params;
	private float _lastTickTime;
	private HashSet<int> _hitTargets = new HashSet<int>();

	private class Params
	{
		public float width = 0.5f;
		public float maxDistance = 50f;
		public float tickRate = 0.1f;
		public bool singleHit = false;
	}

	public void Initialize(ProjectileController controller, string jsonParams)
	{
		_controller = controller;
		var rb = controller.GetComponent<Rigidbody>();
		if (rb != null) rb.isKinematic = true;

		if (!string.IsNullOrEmpty(jsonParams))
			_params = JsonConvert.DeserializeObject<Params>(jsonParams);
		else
			_params = new Params();

		_hitTargets.Clear();
		_lastTickTime = 0f;

		// Beams persist/pierce (Infinite Penetration)
		_controller.PenetrationCount = -1;
	}

	public void UpdateBehavior()
	{
		RaycastHit[] hits;
		float radius = _params.width;

		if (radius > 0.05f)
		{
			hits = Physics.SphereCastAll(_controller.transform.position, radius, _controller.transform.forward, _params.maxDistance, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
		}
		else
		{
			if (Physics.Raycast(_controller.transform.position, _controller.transform.forward, out RaycastHit hit, _params.maxDistance))
			{
				hits = new RaycastHit[] { hit };
			}
			else
			{
				hits = new RaycastHit[0];
			}
		}

		bool canDamage = false;
		if (_params.singleHit)
		{
			canDamage = true;
		}
		else
		{
			if (Time.time - _lastTickTime >= _params.tickRate)
			{
				canDamage = true;
				_lastTickTime = Time.time;
			}
		}

		if (canDamage)
		{
			foreach (var hit in hits)
			{
				var damageable = hit.collider.GetComponent<IDamageable>();
				if (damageable != null)
				{
					int id = hit.collider.gameObject.GetInstanceID();
					if (_params.singleHit)
					{
						if (_hitTargets.Contains(id)) continue;
						_hitTargets.Add(id);
						_controller.HandleHit(damageable, hit.point);
					}
					else
					{
						_controller.HandleHit(damageable, hit.point);
					}
				}
			}
		}
	}
}
