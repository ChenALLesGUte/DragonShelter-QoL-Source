using System.Reflection;
using Domains;
using Domains.TickerStructure;
using Entities;
using Gameplay.BubblesStructure;
using Gameplay.Entities.GenericComponents.SkillStructure;
using Gameplay.NotificationStructure;
using Gameplay.Services.ActionsJournalStructure;
using Gameplay.Services.FishingStructure;
using HarmonyLib;
using Helpers;
using InventorySystem;
using UnityEngine;

namespace DragonShelterFishingBonus;

[HarmonyPatch(typeof(FishingSkill), "GrantCatch")]
internal static class FishingBonusPatch
{
	private static readonly FieldInfo FishingServiceField =
		AccessTools.Field(typeof(FishingSkill), "_fishingService");

	private static readonly PropertyInfo OwnerProperty =
		AccessTools.Property(typeof(FishingSkill), "Owner");

	private static readonly PropertyInfo JournalProperty =
		AccessTools.Property(typeof(FishingSkill), "Journal");

	/// <summary>
	/// 完全接管 GrantCatch：原奖励 + 加成，提示只显示实际进入背包的数量。
	/// </summary>
	private static bool Prefix(FishingSkill __instance, FishDefinition fish, FishingZone zone, bool perfect)
	{
		try
		{
			var fishingService = FishingServiceField?.GetValue(__instance) as FishingService;
			var owner = OwnerProperty?.GetValue(__instance) as IEntity;
			var journal = JournalProperty?.GetValue(__instance) as ActionsJournalService;

			if (fish != null && !fish.RewardItem.IsEmpty)
			{
				int requested = fish.RewardCount;
				if (Plugin.Enabled.Value)
				{
					int bonus = Plugin.BonusAmount.Value;
					if (bonus > 0)
					{
						requested += bonus;
					}
				}

				if (requested < 0)
				{
					requested = 0;
				}

				int added = 0;
				IInventory inventory = owner?.Access<IInventory>();
				if (inventory != null && requested > 0)
				{
					int before = inventory.GetItemsCount(fish.RewardItem);
					using (InventoryChangeContext.Begin(InventoryChangeSource.Fishing))
					{
						InventoryHelper.AddOrDrop(inventory, owner, fish.RewardItem, requested);
					}

					int after = inventory.GetItemsCount(fish.RewardItem);
					added = after - before;
					if (added < 0)
					{
						added = 0;
					}
				}

				NotificationService notificationService = Domain.Instance.Get<NotificationService>();
				Sprite icon = fish.Icon != null ? fish.Icon : fish.RewardItem.Template.Icon;
				bool firstCatchEver = fishingService != null && fishingService.DiscoveredCatches.Count == 0;
				bool newlyDiscovered = fishingService != null
					&& zone != null
					&& !zone.IsFestivalZone
					&& fishingService.DiscoveredCatches.Add(fish.Guid);
				string text = newlyDiscovered
					? FishingText.Get("Fishing_NewCatch", fish.Name)
					: fish.Name;

				if (added > 0)
				{
					notificationService?.Show(icon, text, added);
				}
				else
				{
					notificationService?.Show(icon, text);
				}

				if (newlyDiscovered && firstCatchEver && owner != null)
				{
					var bubble = new ReplicaBubble(owner, new BubbleTextModel(FishingText.Get("Fishing_First" + fish.Kind)), 1);
					BubblesService bubbles = Domain.Instance.Get<BubblesService>();
					bubbles.Add(bubble);
					WaitHelper.Wait(Ticker.Instance, 4f, () => bubbles.Remove(bubble));
				}

				Plugin.Log.LogInfo($"钓鱼结算: {fish.Name}; 请求={requested}; 实际进包={added}");
			}

			journal?.Add(new UseSkillRecord(__instance, null));
			if (fish != null && zone != null)
			{
				journal?.Add(new FishingCatchRecord(fish.Guid, zone.IsFestivalZone));
				if (fishingService != null)
				{
					var args = new FishCaughtArgs(fish, owner, zone, perfect);
					fishingService.NotifyFishCaught(in args);
				}
			}
		}
		catch (System.Exception ex)
		{
			Plugin.Log.LogError("FishingBonus GrantCatch 失败，回退原版逻辑: " + ex);
			return true;
		}

		return false;
	}
}
