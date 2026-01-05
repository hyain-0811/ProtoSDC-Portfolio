using UnityEngine;

public interface IMovementBehavior
{
	void Initialize(ProjectileController controller, string jsonParams);
	void UpdateBehavior();
}

public interface IImpactBehavior
{
	void Initialize(ProjectileController controller, string jsonParams);
	void OnHit(IDamageable target, Vector3 hitPoint);
}
public interface IOnProjectileDeath
{
	void OnDeath();
}
