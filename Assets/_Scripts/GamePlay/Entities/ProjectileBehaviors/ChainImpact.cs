using UnityEngine;
using Newtonsoft.Json;

public class ChainImpact : IImpactBehavior
{
	private Params _params;

	private class Params
	{
		public int count = 1;
		public float spreadAngle = 0f;
		public float offset = 0f;

	}

	public void Initialize(ProjectileController controller, string jsonParams)
	{
		if (!string.IsNullOrEmpty(jsonParams))
			_params = JsonConvert.DeserializeObject<Params>(jsonParams);
		else
			_params = new Params();
	}

	public void OnHit(IDamageable target, Vector3 hitPoint)
	{
	}



	public void SpawnChain(ProjectileController parent, Vector3 position, Vector3 normal)
	{
		string subID = parent.Data.SubProjectileID;
		if (string.IsNullOrEmpty(subID)) return;

		ProjectileData subData = DataManager.Instance.GetProjectileData(subID);
		if (subData == null) return;


		int count = _params.count;
		float startAngle = -_params.spreadAngle / 2f;
		float step = (count > 1) ? _params.spreadAngle / (count - 1) : 0;

		for (int i = 0; i < count; i++)
		{
			GameObject obj = PoolManager.Instance.GetPooledObject(subData.Asset);
			if (obj)
			{
				obj.transform.position = position + normal * _params.offset;

				Quaternion baseRot = (normal == Vector3.zero) ? parent.transform.rotation : Quaternion.LookRotation(normal);
				Quaternion spreadRot = Quaternion.Euler(0, startAngle + step * i, 0);
				obj.transform.rotation = baseRot * spreadRot;

				if (obj.TryGetComponent<IProjectile>(out var p))
				{
					p.SourceID = parent.SourceID;
					p.Initialize(new ProjectileInitParams
					{
						Data = subData,
						Damage = parent.GetDamage(),
						Luck = 0,
						TargetTag = parent.TargetTag,
						Owner = parent.Owner,
						Lifetime = subData.Lifetime
					});
				}
			}
		}
	}
}
