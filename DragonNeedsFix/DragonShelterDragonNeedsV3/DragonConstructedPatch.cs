using System;
using Gameplay.Entities.Creatures.Dragon;
using GlobalServices.PersistenceStructure;
using HarmonyLib;

namespace DragonShelterDragonNeedsV3;

[HarmonyPatch(typeof(Dragon), "Constructor", new Type[]
{
	typeof(DragonData),
	typeof(EntitySaveData)
})]
internal static class DragonConstructedPatch
{
	private static void Postfix(Dragon __instance)
	{
		Runtime.Instance?.RegisterDragon(__instance, "Constructor");
	}
}
