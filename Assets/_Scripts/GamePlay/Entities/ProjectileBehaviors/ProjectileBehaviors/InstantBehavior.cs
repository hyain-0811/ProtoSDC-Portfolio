using UnityEngine;
using Newtonsoft.Json;

public class InstantBehavior : IMovementBehavior
{
	private ProjectileController _controller;
	private Params _params;

	private class Params
	{
		public float range = 100f;
		public bool showTrail = true;
	}

	public void Initialize(ProjectileController controller, string jsonParams)
	{
		_controller = controller;
		var rb = controller.GetComponent<Rigidbody>();
		rb.isKinematic = true;

		if (!string.IsNullOrEmpty(jsonParams))
			_params = JsonConvert.DeserializeObject<Params>(jsonParams);
		else
			_params = new Params();

		// Execute HitScan immediately
		RaycastHit hit;
		if (Physics.Raycast(controller.transform.position, controller.transform.forward, out hit, _params.range))
		{
			var damageable = hit.collider.GetComponent<IDamageable>();
			if (damageable != null)
			{
				_controller.HandleHit(damageable, hit.point);
			}

			if (_params.showTrail)
			{
				// Show Trail VFX if needed (simplification: just Debug line or LineRenderer if attached)
			}
		}

		// Instant projectiles die immediately after frame
		// Controller should handle lifetime, but for Instant, we might want to kill it next frame?
		// Usually Instant implies Destroy(gameObject, 0.1f) or similar.
	}

	public void UpdateBehavior()
	{
		// Nothing to update for instant
	}
}
