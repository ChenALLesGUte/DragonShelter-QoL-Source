using System.Collections.Generic;
using System.Reflection;
using Gameplay.BubblesStructure;
using Gameplay.Entities.Buildings.GardenStructure;
using HarmonyLib;
using UnityEngine;

namespace DragonShelterSeasonImmuneCrops;

/// <summary>
/// 忽略 Wilt/Blocking（季节枯萎与阻挡）。
/// </summary>
[HarmonyPatch(typeof(CareLogicCollection), nameof(CareLogicCollection.HasAny))]
internal static class IgnoreSeasonHasAnyPatch
{
	private static bool Prefix(IEnumerable<SproutCareTemplate> careTemplate, ref bool __result)
	{
		if (!Plugin.Enabled.Value || careTemplate == null)
		{
			return true;
		}

		__result = false;
		return false;
	}
}

/// <summary>
/// 生长时：环境护理（光/阴）视为已满足；浇水仍按名字要求。
/// 这样即使 AddEffect 被地块白名单拦住，阴天也不会停长。
/// </summary>
[HarmonyPatch(typeof(CareLogicCollection), nameof(CareLogicCollection.HasAll))]
internal static class SelectiveHasAllPatch
{
	private static bool Prefix(
		CareLogicCollection __instance,
		IEnumerable<SproutCareTemplate> careTemplate,
		ref bool __result)
	{
		if (!Plugin.Enabled.Value || !Plugin.AutoEnvironmentCare.Value || careTemplate == null || __instance == null)
		{
			return true;
		}

		foreach (var template in careTemplate)
		{
			if (template == null)
			{
				continue;
			}

			if (CareTemplateUtil.IsEnvironmentCare(template))
			{
				continue;
			}

			if (!__instance.Contains(template))
			{
				__result = false;
				return false;
			}
		}

		__result = true;
		return false;
	}
}

[HarmonyPatch(typeof(SproutComponent), nameof(SproutComponent.Grow))]
internal static class ClearWiltBeforeGrowPatch
{
	private static readonly PropertyInfo IsWiltedProperty =
		AccessTools.Property(typeof(SproutComponent), "IsWilted");

	private static void Prefix(SproutComponent __instance)
	{
		if (!Plugin.Enabled.Value || __instance == null || IsWiltedProperty == null)
		{
			return;
		}

		try
		{
			if (__instance.IsWilted)
			{
				IsWiltedProperty.SetValue(__instance, false);
			}
		}
		catch (System.Exception ex)
		{
			Plugin.Log.LogWarning("清除枯萎状态失败: " + ex.Message);
		}
	}
}

[HarmonyPatch(typeof(GardenBedBubbleController), nameof(GardenBedBubbleController.Update))]
internal static class GardenBedBubbleUpdatePatch
{
	private static readonly FieldInfo SproutDataField =
		AccessTools.Field(typeof(GardenBedBubbleController), "_sproutData");

	private static readonly FieldInfo CareLogicField =
		AccessTools.Field(typeof(GardenBedBubbleController), "_careLogicCollection");

	private static readonly FieldInfo BubblesField =
		AccessTools.Field(typeof(GardenBedBubbleController), "_bubbles");

	private static readonly FieldInfo TemplateBubblesMapField =
		AccessTools.Field(typeof(GardenBedBubbleController), "_templateBubblesMap");

	private static readonly FieldInfo BubblesServiceField =
		AccessTools.Field(typeof(GardenBedBubbleController), "_bubblesService");

	private static readonly FieldInfo BedOwnerField =
		AccessTools.Field(typeof(GardenBedBubbleController), "_bedOwner");

	private static bool Prefix(GardenBedBubbleController __instance)
	{
		if (!Plugin.Enabled.Value || __instance == null)
		{
			return true;
		}

		if (!Plugin.AutoEnvironmentCare.Value && !Plugin.HideStatusBubbles.Value)
		{
			return true;
		}

		try
		{
			var sproutData = SproutDataField?.GetValue(__instance) as SproutData;
			if (sproutData == null)
			{
				return false;
			}

			var careLogic = CareLogicField?.GetValue(__instance) as CareLogicCollection;
			var service = BubblesServiceField?.GetValue(__instance) as BubblesService;
			var bubbles = BubblesField?.GetValue(__instance) as List<BubbleInfo>;
			var map = TemplateBubblesMapField?.GetValue(__instance) as Dictionary<SproutCareTemplate, BubbleIcon>;
			var bedOwner = BedOwnerField?.GetValue(__instance) as Entities.IEntity;
			if (careLogic == null || service == null || bubbles == null || map == null || bedOwner == null)
			{
				return true;
			}

			if (sproutData.CareTemplates != null)
			{
				for (int i = 0; i < sproutData.CareTemplates.Count; i++)
				{
					var template = sproutData.CareTemplates[i];
					if (template == null)
					{
						continue;
					}

					bool hasEffect = careLogic.Contains(template);

					// 光/阴等环境气泡隐藏；浇水气泡保留
					if (Plugin.AutoEnvironmentCare.Value && CareTemplateUtil.IsEnvironmentCare(template))
					{
						RemoveBubble(template, service, bubbles, map);
						continue;
					}

					if (!hasEffect && !map.ContainsKey(template))
					{
						AddCareBubble(bedOwner, template, service, bubbles, map);
					}
					else if (hasEffect && map.TryGetValue(template, out var existing))
					{
						map.Remove(template);
						service.Remove(existing);
						bubbles.Remove(existing);
					}
				}
			}

			if (sproutData.BlockingTemplates != null)
			{
				for (int i = 0; i < sproutData.BlockingTemplates.Count; i++)
				{
					var template = sproutData.BlockingTemplates[i];
					if (template == null)
					{
						continue;
					}

					if (Plugin.HideStatusBubbles.Value)
					{
						RemoveBubble(template, service, bubbles, map);
						continue;
					}

					bool hasEffect = careLogic.Contains(template);
					if (hasEffect && !map.ContainsKey(template))
					{
						AddBlockingBubble(bedOwner, template, service, bubbles, map);
					}
					else if (!hasEffect && map.TryGetValue(template, out var existing))
					{
						map.Remove(template);
						service.Remove(existing);
						bubbles.Remove(existing);
					}
				}
			}
		}
		catch (System.Exception ex)
		{
			Plugin.Log.LogWarning("气泡刷新失败，回退原版: " + ex.Message);
			return true;
		}

		return false;
	}

	private static void RemoveBubble(
		SproutCareTemplate template,
		BubblesService service,
		List<BubbleInfo> bubbles,
		Dictionary<SproutCareTemplate, BubbleIcon> map)
	{
		if (map.TryGetValue(template, out var icon))
		{
			map.Remove(template);
			service.Remove(icon);
			bubbles.Remove(icon);
		}
	}

	private static void AddCareBubble(
		Entities.IEntity bedOwner,
		SproutCareTemplate careTemplate,
		BubblesService service,
		List<BubbleInfo> bubbles,
		Dictionary<SproutCareTemplate, BubbleIcon> map)
	{
		var bubble = new BubbleIcon(bedOwner, new BubbleIconModel(careTemplate.Icon));
		bubbles.Add(bubble);
		service.Add(bubble);
		map[careTemplate] = bubble;
	}

	private static void AddBlockingBubble(
		Entities.IEntity bedOwner,
		SproutCareTemplate blockingTemplate,
		BubblesService service,
		List<BubbleInfo> bubbles,
		Dictionary<SproutCareTemplate, BubbleIcon> map)
	{
		var model = new BubbleIconModel(blockingTemplate.Icon);
		model.BackColor.Value = Color.red;
		var bubble = new BubbleIcon(bedOwner, model);
		bubbles.Add(bubble);
		service.Add(bubble);
		map[blockingTemplate] = bubble;
	}
}
