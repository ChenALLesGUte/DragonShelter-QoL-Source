using BepInEx;
using BepInEx.Configuration;
using BepInEx.Logging;
using HarmonyLib;
using UnityEngine;

namespace DragonShelterDragonNeedsV3;

[BepInPlugin(Id, "Dragon Shelter Dragon Needs V3 Patch 4", "3.0.3")]
[BepInIncompatibility("dragonshelter.dragonneeds")]
[BepInIncompatibility("dragonshelter.dragonneeds.v2")]
public sealed class Plugin : BaseUnityPlugin
{
	public const string Id = "dragonshelter.dragonneeds.v3";

	internal static Plugin Instance { get; private set; }
	internal static ManualLogSource Log { get; private set; }
	internal static ConfigEntry<bool> Enabled { get; private set; }
	internal static ConfigEntry<bool> TraceWrites { get; private set; }

	private Harmony _harmony;
	private GameObject _host;

	private void Awake()
	{
		Instance = this;
		Log = Logger;

		Enabled = Config.Bind("General", "Enabled", true, "仅控制龙的 Energy（龙之能量）与 Power（元素力量）。");
		TraceWrites = Config.Bind("Diagnostics", "TraceWrites", false, "记录每次被改写的 Set，日志会很多。");

		try
		{
			GameContract.Warmup();
			Runtime.Ensure();
			_harmony = new Harmony(Id);
			_harmony.PatchAll(typeof(Plugin).Assembly);
			EnsureHost();
			Log.LogInfo("Dragon Needs 3.0.3 已启动：Energy + Power 永久保持满值（已适配当前游戏版本）。");
		}
		catch (System.Exception ex)
		{
			Log.LogError("Dragon Needs 启动失败: " + ex);
		}
	}

	internal void EnsureHost()
	{
		if (_host != null)
		{
			return;
		}

		_host = new GameObject("DragonNeedsV3.Controller");
		Object.DontDestroyOnLoad(_host);
		_host.hideFlags = HideFlags.HideAndDontSave;
		_host.AddComponent<Controller>();
	}

	private void OnDestroy()
	{
		Log?.LogInfo("Plugin 组件被销毁；Harmony 补丁仍会保留到进程结束。");
	}

	private void OnApplicationQuit()
	{
		_harmony?.UnpatchSelf();
		_harmony = null;
	}
}
