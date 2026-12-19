using System;
using System.Reflection;
using Entities;
using Gameplay.Common;
using Gameplay.Entities.Creatures.Dragon;
using Gameplay.Entities.GenericComponents.StatStructure;
using GenericServices.Foundation.GenericServices.Runtime.StatManagement;
using HarmonyLib;

namespace DragonShelterDragonNeedsV3;

internal static class GameContract
{
	internal static FieldInfo ManagerField { get; private set; }
	internal static FieldInfo RawField { get; private set; }

	internal static void Warmup()
	{
		ManagerField = AccessTools.Field(typeof(StatComponent), "_statManager")
			?? throw new MissingFieldException(typeof(StatComponent).FullName, "_statManager");
		RawField = AccessTools.Field(typeof(Stat), "_rawValue")
			?? throw new MissingFieldException(typeof(Stat).FullName, "_rawValue");

		if (ManagerField.FieldType != typeof(StatManager))
		{
			throw new InvalidOperationException("_statManager 类型不匹配。");
		}

		if (RawField.FieldType != typeof(float))
		{
			throw new InvalidOperationException("_rawValue 类型不匹配。");
		}

		// Touch key types so missing references fail early with a clear message.
		_ = typeof(Dragon);
		_ = typeof(IEntity);
		_ = typeof(StatManager);
		_ = typeof(StatTable);
	}

	internal static Stat WithValue(Stat original, float value)
	{
		object boxed = original;
		RawField.SetValue(boxed, value);
		return (Stat)boxed;
	}

	internal static StatManager GetManager(StatComponent component)
	{
		return ManagerField.GetValue(component) as StatManager;
	}
}
