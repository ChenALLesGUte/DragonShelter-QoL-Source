using System;
using GenericServices.Foundation.GenericServices.Runtime.StatManagement;
using HarmonyLib;

namespace DragonShelterDragonNeedsV3;

[HarmonyPatch(typeof(StatManager), "Set", new Type[] { typeof(Stat) })]
internal static class StatStoredPatch
{
	private static void Prefix(StatManager __instance, ref Stat __0, out WriteReceipt __state)
	{
		__state = null;
		Runtime.Instance?.BeforeStore(__instance, ref __0, out __state);
	}

	private static void Postfix(StatManager __instance, WriteReceipt __state)
	{
		Runtime.Instance?.AfterStore(__instance, __state);
	}
}
