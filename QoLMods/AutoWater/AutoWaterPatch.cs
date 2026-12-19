using System.Collections.Generic;
using System.Reflection;
using Entities;
using Gameplay.Entities.Buildings.GardenStructure;
using HarmonyLib;
using UnityEngine;

namespace DragonShelterAutoWater;

internal static class AutoWaterLogic
{
	private static readonly FieldInfo PlantField =
		AccessTools.Field(typeof(GardenBedComponent), "_plant");

	internal static void WaterBed(GardenBedComponent bed, string reason)
	{
		if (!Plugin.Enabled.Value || bed == null)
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

			// 季节阻挡效果会阻止 AddEffect；先清掉再浇水。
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
			if (careTemplates == null || careTemplates.Count == 0)
			{
				return;
			}

			const int unlimited = 0;
			for (int i = 0; i < careTemplates.Count; i++)
			{
				var template = careTemplates[i];
				if (template == null)
				{
					continue;
				}

				if (!bed.ContainsEffect(template))
				{
					bed.AddEffect(template, unlimited);
				}
			}
		}
		catch (System.Exception ex)
		{
			Plugin.Log.LogWarning("AutoWater(" + reason + ") 跳过一床: " + ex.Message);
		}
	}

	internal static void WaterAllBeds(string reason)
	{
		if (!Plugin.Enabled.Value)
		{
			return;
		}

		try
		{
			var beds = Object.FindObjectsOfType<GardenBed>(true);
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
					WaterBed(component, reason);
				}
			}
		}
		catch (System.Exception ex)
		{
			Plugin.Log.LogWarning("AutoWater 全图扫描失败: " + ex.Message);
		}
	}
}

[HarmonyPatch(typeof(GardenBedComponent), "OnDayChanged")]
internal static class AutoWaterDayPatch
{
	private static void Prefix(GardenBedComponent __instance)
	{
		AutoWaterLogic.WaterBed(__instance, "day-prefix");
	}

	private static void Postfix(GardenBedComponent __instance)
	{
		// 季节效果可能在白天结算里重新加上阻挡并拆掉浇水，结束后再补一次。
		AutoWaterLogic.WaterBed(__instance, "day-postfix");
	}
}

[HarmonyPatch(typeof(GardenBedComponent), nameof(GardenBedComponent.Seed))]
internal static class AutoWaterSeedPatch
{
	private static void Postfix(GardenBedComponent __instance)
	{
		AutoWaterLogic.WaterBed(__instance, "seed");
	}
}

public sealed class AutoWaterHost : MonoBehaviour
{
	private float _nextScan;

	private void Update()
	{
		if (!Plugin.Enabled.Value)
		{
			return;
		}

		if (Time.unscaledTime < _nextScan)
		{
			return;
		}

		_nextScan = Time.unscaledTime + 10f;
		AutoWaterLogic.WaterAllBeds("scan");
	}
}
