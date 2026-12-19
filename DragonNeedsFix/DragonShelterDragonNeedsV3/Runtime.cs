using System;
using System.Globalization;
using Gameplay.Common;
using Gameplay.Entities.Creatures.Dragon;
using GenericServices.Foundation.GenericServices.Runtime.StatManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace DragonShelterDragonNeedsV3;

internal sealed class Runtime
{
	internal static Runtime Instance { get; private set; }

	private readonly DragonRegistry _registry = new DragonRegistry();
	private float _nextScan;
	private float _nextHeartbeat;
	private long _energyWrites;
	private long _powerWrites;
	private long _repairs;
	private bool _scanning;

	internal static void Ensure()
	{
		if (Instance == null)
		{
			Instance = new Runtime();
			SceneManager.sceneLoaded += Instance.OnSceneLoaded;
		}
	}

	private Runtime()
	{
	}

	internal void Tick()
	{
		try
		{
			Plugin.Instance?.EnsureHost();

			if (Time.unscaledTime >= _nextScan)
			{
				_nextScan = Time.unscaledTime + 5f;
				Scan();
			}

			if (Time.unscaledTime >= _nextHeartbeat)
			{
				_nextHeartbeat = Time.unscaledTime + 30f;
				Plugin.Log.LogInfo(
					$"HEARTBEAT dragons={_registry.Count}; EnergySet={_energyWrites}; PowerSet={_powerWrites}; repairs={_repairs}; Enabled={Plugin.Enabled.Value}");
			}
		}
		catch (Exception ex)
		{
			Plugin.Log.LogWarning("Tick 异常（已忽略，继续运行）: " + ex.Message);
		}
	}

	private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
	{
		_nextScan = 0f;
		Plugin.Log.LogInfo("场景加载: " + scene.name);
		Plugin.Instance?.EnsureHost();
	}

	private void Scan()
	{
		if (_scanning)
		{
			return;
		}

		_scanning = true;
		try
		{
			_registry.Prune();
			var dragons = UnityEngine.Object.FindObjectsOfType<Dragon>(true);
			foreach (var dragon in dragons)
			{
				RegisterDragon(dragon, "scan");
			}
		}
		finally
		{
			_scanning = false;
		}
	}

	internal void RegisterDragon(Dragon dragon, string source)
	{
		try
		{
			Plugin.Instance?.EnsureHost();
			var added = _registry.Register(dragon, out var owner, out var reason);
			if (owner == null)
			{
				return;
			}

			if (added)
			{
				Plugin.Log.LogInfo($"已跟踪龙: {owner.Label}; 来源={source}");
			}

			if (!Plugin.Enabled.Value)
			{
				return;
			}

			foreach (var type in GetEnergyAndPower())
			{
				Refill(owner, type);
			}
		}
		catch (Exception ex)
		{
			Plugin.Log.LogWarning("RegisterDragon 异常（已忽略）: " + ex.Message);
		}
	}

	private void Refill(DragonOwner owner, StatType type)
	{
		if (type == null)
		{
			return;
		}

		var original = owner.Manager.Get(type);
		if (original.IsEmpty || original.Type != type)
		{
			return;
		}

		if (original.Value >= original.MaxValue)
		{
			return;
		}

		if (!FullValuePolicy.TryMaximum(original.MinValue, original.MaxValue, out var target))
		{
			return;
		}

		owner.Reconciling = true;
		try
		{
			owner.Manager.Set(GameContract.WithValue(original, target));
			_repairs++;
		}
		finally
		{
			owner.Reconciling = false;
		}
	}

	private static StatType[] GetEnergyAndPower()
	{
		try
		{
			var energy = StatTable.Energy;
			var power = StatTable.Power;
			if (energy == null || power == null)
			{
				return Array.Empty<StatType>();
			}

			return new[] { energy, power };
		}
		catch
		{
			return Array.Empty<StatType>();
		}
	}

	private static bool IsProtected(StatType type)
	{
		try
		{
			return type != null && (type == StatTable.Energy || type == StatTable.Power);
		}
		catch
		{
			return false;
		}
	}

	internal void BeforeStore(StatManager manager, ref Stat value, out WriteReceipt receipt)
	{
		receipt = null;

		try
		{
			Ensure();
			Plugin.Instance?.EnsureHost();

			if (!Plugin.Enabled.Value || value.IsEmpty || !IsProtected(value.Type))
			{
				return;
			}

			if (!_registry.TryGet(manager, out var owner))
			{
				return;
			}

			if (!FullValuePolicy.TryMaximum(value.MinValue, value.MaxValue, out var target))
			{
				return;
			}

			receipt = new WriteReceipt
			{
				Owner = owner,
				Type = value.Type,
				Received = value.Value,
				Target = target,
				Refill = owner.Reconciling
			};
			value = GameContract.WithValue(value, target);
		}
		catch (Exception ex)
		{
			Plugin.Log.LogWarning("BeforeStore 异常（已忽略）: " + ex.Message);
			receipt = null;
		}
	}

	internal void AfterStore(StatManager manager, WriteReceipt receipt)
	{
		if (receipt == null)
		{
			return;
		}

		try
		{
			var stored = manager.Get(receipt.Type);
			if (stored.IsEmpty)
			{
				return;
			}

			if (receipt.Type == StatTable.Energy)
			{
				_energyWrites++;
			}
			else if (receipt.Type == StatTable.Power)
			{
				_powerWrites++;
			}

			if (Plugin.TraceWrites.Value)
			{
				Plugin.Log.LogInfo(
					$"SET {receipt.Owner.Label}/{receipt.Type.name}: in={F(receipt.Received)} out={F(stored.Value)} max={F(receipt.Target)} refill={receipt.Refill}");
			}
		}
		catch (Exception ex)
		{
			Plugin.Log.LogWarning("AfterStore 异常（已忽略）: " + ex.Message);
		}
	}

	private static string F(float value) => value.ToString("R", CultureInfo.InvariantCulture);
}
