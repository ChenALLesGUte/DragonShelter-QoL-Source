using System.Collections.Generic;
using Entities;
using Gameplay.Entities.Creatures.Dragon;
using Gameplay.Entities.GenericComponents.StatStructure;
using GenericServices.Foundation.GenericServices.Runtime.StatManagement;
using UnityEngine;

namespace DragonShelterDragonNeedsV3;

internal sealed class DragonRegistry
{
	private readonly Dictionary<StatManager, DragonOwner> _owners =
		new Dictionary<StatManager, DragonOwner>(IdentityComparer<StatManager>.Instance);

	internal int Count => _owners.Count;

	internal bool TryGet(StatManager manager, out DragonOwner owner)
	{
		if (!_owners.TryGetValue(manager, out owner))
		{
			return false;
		}

		if (owner.Valid())
		{
			return true;
		}

		_owners.Remove(manager);
		owner = null;
		return false;
	}

	internal bool Register(Dragon dragon, out DragonOwner owner, out string reason)
	{
		owner = null;
		reason = "对象为空或已销毁";

		if (dragon == null)
		{
			return false;
		}

		var handler = ((Entity<DragonData>)(object)dragon).Access<IStatHandler>();
		var component = handler as StatComponent;
		if (component == null)
		{
			reason = "StatComponent 尚未就绪";
			return false;
		}

		var manager = GameContract.GetManager(component);
		if (manager == null)
		{
			reason = "StatManager 尚未就绪";
			return false;
		}

		if (TryGet(manager, out owner))
		{
			reason = "已注册";
			return false;
		}

		owner = new DragonOwner(dragon, component, manager);
		if (!owner.Valid())
		{
			owner = null;
			reason = "所有权校验失败";
			return false;
		}

		_owners.Add(manager, owner);
		reason = "已注册";
		return true;
	}

	internal void Prune()
	{
		var stale = new List<StatManager>();
		foreach (var pair in _owners)
		{
			if (!pair.Value.Valid())
			{
				stale.Add(pair.Key);
			}
		}

		foreach (var key in stale)
		{
			_owners.Remove(key);
		}
	}

	internal DragonOwner[] Snapshot()
	{
		var array = new DragonOwner[_owners.Count];
		_owners.Values.CopyTo(array, 0);
		return array;
	}
}
