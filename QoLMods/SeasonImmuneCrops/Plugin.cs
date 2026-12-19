using BepInEx;
using BepInEx.Configuration;
using BepInEx.Logging;
using HarmonyLib;
using UnityEngine;

namespace DragonShelterSeasonImmuneCrops;

[BepInPlugin(Id, "Dragon Shelter Season Immune Crops", "1.5.1")]
public sealed class Plugin : BaseUnityPlugin
{
	public const string Id = "dragonshelter.seasonimmunecrops";

	internal static ManualLogSource Log { get; private set; }
	internal static ConfigEntry<bool> Enabled { get; private set; }
	internal static ConfigEntry<bool> AutoEnvironmentCare { get; private set; }
	internal static ConfigEntry<bool> HideStatusBubbles { get; private set; }

	private void Awake()
	{
		Log = Logger;
		Enabled = Config.Bind(
			"General",
			"Enabled",
			true,
			"忽略季节枯萎/阻挡，非当季作物也可生长；浇水仍需要（可交给龙）。");
		AutoEnvironmentCare = Config.Bind(
			"General",
			"AutoEnvironmentCare",
			true,
			"阴天/雨天也不缺光：自动补齐光照/遮阴等环境条件，并隐藏对应图标。浇水除外。");
		var legacy = Config.Bind(
			"General",
			"IgnoreSunlight",
			true,
			"旧选项，已并入 AutoEnvironmentCare。");
		if (legacy.Value)
		{
			AutoEnvironmentCare.Value = true;
		}

		HideStatusBubbles = Config.Bind(
			"General",
			"HideStatusBubbles",
			true,
			"隐藏季节阻挡气泡（红色❀）。浇水图标保留。");

		new Harmony(Id).PatchAll();

		var host = new GameObject("DragonShelterSeasonImmune.Host");
		Object.DontDestroyOnLoad(host);
		host.hideFlags = HideFlags.HideAndDontSave;
		host.AddComponent<EnvironmentCareHost>();

		Log.LogInfo(
			$"Season Immune Crops 1.5.1 已加载：AutoEnvironmentCare={AutoEnvironmentCare.Value}; 阴天缺光不再影响生长。");
	}
}
