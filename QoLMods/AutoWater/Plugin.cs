using BepInEx;
using BepInEx.Configuration;
using BepInEx.Logging;
using HarmonyLib;
using UnityEngine;

namespace DragonShelterAutoWater;

[BepInPlugin(Id, "Dragon Shelter Auto Water", "1.1.0")]
public sealed class Plugin : BaseUnityPlugin
{
	public const string Id = "dragonshelter.autowater";

	internal static ManualLogSource Log { get; private set; }
	internal static ConfigEntry<bool> Enabled { get; private set; }

	private void Awake()
	{
		Log = Logger;
		Enabled = Config.Bind("General", "Enabled", true, "自动给需要浇水的作物补上浇水效果。");
		new Harmony(Id).PatchAll();

		var host = new GameObject("DragonShelterAutoWater.Host");
		Object.DontDestroyOnLoad(host);
		host.hideFlags = HideFlags.HideAndDontSave;
		host.AddComponent<AutoWaterHost>();

		Log.LogInfo("Auto Water 1.1.0 已加载。");
	}
}
