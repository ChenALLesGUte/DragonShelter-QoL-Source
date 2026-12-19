using BepInEx;
using BepInEx.Configuration;
using BepInEx.Logging;
using HarmonyLib;

namespace DragonShelterFishingBonus;

[BepInPlugin(Id, "Dragon Shelter Fishing Bonus", "1.1.0")]
public sealed class Plugin : BaseUnityPlugin
{
	public const string Id = "dragonshelter.fishingbonus";

	internal static ManualLogSource Log { get; private set; }
	internal static ConfigEntry<bool> Enabled { get; private set; }
	internal static ConfigEntry<int> BonusAmount { get; private set; }

	private void Awake()
	{
		Log = Logger;
		Enabled = Config.Bind("General", "Enabled", true, "钓鱼成功时额外增加可配置数量。");
		BonusAmount = Config.Bind("General", "BonusAmount", 10, "每次成功钓鱼额外获得的数量（加在原奖励上）。最小 0。");
		new Harmony(Id).PatchAll();
		Log.LogInfo($"Fishing Bonus 1.1.0 已加载。额外数量={BonusAmount.Value}；提示按实际进包数量显示。");
	}
}
