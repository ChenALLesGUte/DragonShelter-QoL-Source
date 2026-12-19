using System;
using Entities;
using Gameplay.Entities.Creatures.Dragon;
using Gameplay.Entities.GenericComponents.StatStructure;
using GenericServices.Foundation.GenericServices.Runtime.StatManagement;
using UnityEngine;

namespace DragonShelterDragonNeedsV3;

internal sealed class DragonOwner
{
	internal readonly WeakReference<Dragon> Dragon;
	internal readonly StatComponent Component;
	internal readonly StatManager Manager;
	internal readonly string Label;
	internal bool Reconciling;

	internal DragonOwner(Dragon dragon, StatComponent component, StatManager manager)
	{
		Dragon = new WeakReference<Dragon>(dragon);
		Component = component;
		Manager = manager;
		Label = dragon.name + " #" + dragon.GetInstanceID();
	}

	internal bool Valid()
	{
		if (!Dragon.TryGetTarget(out var target) || target == null)
		{
			return false;
		}

		var handler = ((Entity<DragonData>)(object)target).Access<IStatHandler>();
		if (!ReferenceEquals(handler, Component))
		{
			return false;
		}

		return ReferenceEquals(GameContract.GetManager(Component), Manager);
	}
}
