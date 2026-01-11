using System.Collections.Generic;
using UnityEngine;

public static class ProjectileBehaviorFactory
{
	public static IMovementBehavior CreateMovement(string type)
	{
		switch (type)
		{
			case "Homing": return new HomingBehavior();
			case "Orbit": return new OrbitBehavior();
			case "Beam": return new BeamBehavior();
			case "Instant": return new InstantBehavior();
			case "Area": return new AreaBehavior();
			case "Mine": return new MineBehavior();
			case "Mortar": return new MortarBehavior();
			case "Straight":
			default: return new StraightBehavior();
		}
	}

	public static IImpactBehavior CreateImpact(string type)
	{
		switch (type)
		{
			case "Chain": return new ChainImpact();
			// case "Pierce": return new PierceImpact(); // Future
			// case "Explode": // Legacy "Explode" is now Chain(SubID=Explosion)
			default: return null; // Default behavior handling in Controller
		}
	}
}
