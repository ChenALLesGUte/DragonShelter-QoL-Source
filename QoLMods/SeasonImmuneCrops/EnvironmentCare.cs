using System;
using System.Collections.Generic;
using System.Reflection;
using Entities;
using Gameplay.Entities.Buildings.GardenStructure;
using HarmonyLib;
using UnityEngine;

namespace DragonShelterSeasonImmuneCrops;

internal static class CareTemplateUtil
{
	private static readonly HashSet<string> LoggedNames =
		new HashSet<string>(StringComparer.OrdinalIgnoreCase);

	/// <summary>
	/// 浇水与光照/遮阴在代码里都是 IrrigationCareTemplate，只能靠资源名区分。
	/// </summary>
	internal static bool IsWatering(SproutCareTemplate template)
	{
		if (template == null)
		{
			return false;
		}

		string n = template.name ?? string.Empty;
		LogOnce(n);

		return ContainsAny(n,
			"Water", "Irrig", "Hose", "Can",
			"浇", "水罐", "浇水");
	}

	internal static bool IsEnvironmentCare(SproutCareTemplate template)
	{
		return template != null && !IsWatering(template);
	}

	private static bool ContainsAny(string text, params string[] keys)
	{
		for (int i = 0; i < keys.Length; i++)
		{
			if (text.IndexOf(keys[i], StringComparison.OrdinalIgnoreCase) >= 0)
			{
				return true;
			}
		}

		return false;
	}

	private static void LogOnce(string name)
	{
		if (string.IsNullOrEmpty(name) || !LoggedNames.Add(name))
		{
			return;
		}

		Plugin.Log.LogInfo("护理模板: " + name + " => " +
			(ContainsAny(name, "Water", "Irrig", "Hose", "Can", "浇", "水罐", "浇水")
				? "浇水"
				: "环境(光/阴等)"));
	}
}

internal static class EnvironmentCareLogic
{
	private static readonly FieldInfo PlantField =
		AccessTools.Field(typeof(GardenBedComponent), "_plant");

	private static readonly FieldInfo CareLogicField =
		AccessTools.Field(typeof(GardenBedComponent), "_careLogicCollection");

	private static readonly FieldInfo CareDataField =
		AccessTools.Field(typeof(CareLogicCollection), "_data");

	private static readonly FieldInfo CareBedField =
		AccessTools.Field(typeof(CareLogicCollection), "_gardenBed");

	internal static void ApplyToBed(GardenBedComponent bed, string reason)
	{
		if (!Plugin.Enabled.Value || !Plugin.AutoEnvironmentCare.Value || bed == null)
		{
			return;
		}

		try
		{
			if (bed.State != GardenBedState.Sprout)
			{
				return;
			}

			var plant = PlantField?.GetValue(bed) as IEntity;
			if (plant == null)
			{
				return;
			}

			var sprout = plant.Access<ISprout>();
			if (sprout == null || sprout.IsGrown || sprout.Data == null)
			{
				return;
			}

			IReadOnlyList<SproutCareTemplate> blockers = sprout.Data.BlockingTemplates;
			if (blockers != null)
			{
				for (int i = 0; i < blockers.Count; i++)
				{
					var blocker = blockers[i];
					if (blocker != null && bed.ContainsEffect(blocker))
					{
						bed.RemoveEffect(blocker);
					}
				}
			}

			IReadOnlyList<SproutCareTemplate> careTemplates = sprout.Data.CareTemplates;
			if (careTemplates == null)
			{
				return;
			}

			var collection = CareLogicField?.GetValue(bed) as CareLogicCollection;
			for (int i = 0; i < careTemplates.Count; i++)
			{
				var template = careTemplates[i];
				if (!CareTemplateUtil.IsEnvironmentCare(template))
				{
					continue;
				}

				if (bed.ContainsEffect(template))
				{
					continue;
				}

				// 先走正常 Add；失败则绕过 EligibleCareTemplates 强制写入。
				bed.AddEffect(template, 0);
				if (!bed.ContainsEffect(template))
				{
					ForceAdd(collection, template, 0);
				}
			}
		}
		catch (Exception ex)
		{
			Plugin.Log.LogWarning("AutoEnvironment(" + reason + ") 跳过一床: " + ex.Message);
		}
	}

	private static void ForceAdd(CareLogicCollection collection, SproutCareTemplate template, int duration)
	{
		if (collection == null || template == null || CareDataField == null)
		{
			return;
		}

		if (collection.Contains(template))
		{
			return;
		}

		var data = CareDataField.GetValue(collection) as List<SproutCareLogic>;
		var gardenBed = CareBedField?.GetValue(collection) as IEntity;
		if (data == null || gardenBed == null)
		{
			return;
		}

		SproutCareLogic logic = template.CreateLogic(gardenBed, duration);
		if (logic != null)
		{
			data.Add(logic);
		}
	}

	internal static void ApplyToAllBeds(string reason)
	{
		if (!Plugin.Enabled.Value || !Plugin.AutoEnvironmentCare.Value)
		{
			return;
		}

		try
		{
			var beds = UnityEngine.Object.FindObjectsOfType<GardenBed>(true);
			for (int i = 0; i < beds.Length; i++)
			{
				var bed = beds[i];
				if (bed == null)
				{
					continue;
				}

				var component = ((Entity<GardenBedData>)(object)bed).Access<IGardenBed>() as GardenBedComponent;
				if (component != null)
				{
					ApplyToBed(component, reason);
				}
			}
		}
		catch (Exception ex)
		{
			Plugin.Log.LogWarning("AutoEnvironment 全图扫描失败: " + ex.Message);
		}
	}
}

[HarmonyPatch(typeof(GardenBedComponent), "OnDayChanged")]
internal static class EnvironmentCareDayPatch
{
	private static void Prefix(GardenBedComponent __instance)
	{
		EnvironmentCareLogic.ApplyToBed(__instance, "day-prefix");
	}

	private static void Postfix(GardenBedComponent __instance)
	{
		EnvironmentCareLogic.ApplyToBed(__instance, "day-postfix");
	}
}

[HarmonyPatch(typeof(GardenBedComponent), nameof(GardenBedComponent.Seed))]
internal static class EnvironmentCareSeedPatch
{
	private static void Postfix(GardenBedComponent __instance)
	{
		EnvironmentCareLogic.ApplyToBed(__instance, "seed");
	}
}

public sealed class EnvironmentCareHost : MonoBehaviour
{
	private float _nextScan;

	private void Update()
	{
		if (!Plugin.Enabled.Value || !Plugin.AutoEnvironmentCare.Value)
		{
			return;
		}

		if (Time.unscaledTime < _nextScan)
		{
			return;
		}

		_nextScan = Time.unscaledTime + 5f;
		EnvironmentCareLogic.ApplyToAllBeds("scan");
	}
}
