using UnityEngine;
using Newtonsoft.Json;

public class MortarBehavior : IMovementBehavior
{
	private ProjectileController _controller;
	private Params _params;
	private Vector3 _startPos;
	private Vector3 _targetPos;
	private float _flightTime;
	private float _elapsedTime;
	private bool _hasExploded;

	private class Params
	{
		public float minRange = 5f;
		public float maxRange = 15f;
		public float arcHeight = 5f;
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

		_startPos = controller.transform.position;

		Vector3 ownerPos = controller.Owner != null ? controller.Owner.position : _startPos;
		Vector2 randomCircle = Random.insideUnitCircle.normalized * Random.Range(_params.minRange, _params.maxRange);
		_targetPos = ownerPos + new Vector3(randomCircle.x, 0, randomCircle.y);

		float distance = Vector3.Distance(_startPos, _targetPos);
		float speed = controller.Data.Speed > 0 ? controller.Data.Speed : 10f;
		_flightTime = distance / speed;

		_elapsedTime = 0f;
		_hasExploded = false;
		_prevPos = _startPos;
	}

	private Vector3 _prevPos;

	public void UpdateBehavior()
	{
		if (_hasExploded) return;

		_elapsedTime += Time.deltaTime;
		float t = Mathf.Clamp01(_elapsedTime / _flightTime);

		Vector3 flatPos = Vector3.Lerp(_startPos, _targetPos, t);
		float arc = _params.arcHeight * 4f * t * (1f - t);
		Vector3 newPos = flatPos + Vector3.up * arc;

		Vector3 velocity = newPos - _prevPos;
		if (velocity.sqrMagnitude > 0.0001f)
		{
			_controller.transform.rotation = Quaternion.LookRotation(velocity.normalized);
		}

		_controller.transform.position = newPos;
		_prevPos = newPos;

		if (t >= 1f)
		{
			_hasExploded = true;
			SpawnExplosion();
		}
	}

	private void SpawnExplosion()
	{
		string subID = _controller.Data.SubProjectileID;
		if (string.IsNullOrEmpty(subID)) return;

		ProjectileData subData = DataManager.Instance.GetProjectileData(subID);
		if (subData == null) return;

		GameObject obj = PoolManager.Instance.GetPooledObject(subData.Asset);
		if (obj == null) return;

		obj.transform.position = _targetPos;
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
