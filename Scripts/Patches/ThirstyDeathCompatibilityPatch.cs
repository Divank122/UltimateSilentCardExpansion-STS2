using System.Reflection;
using HarmonyLib;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;
using USCE.Scripts.Powers;

namespace USCE.Scripts.Patches;

/// <summary>One DLL supports both the stable and beta AfterDeath signatures.</summary>
[HarmonyPatch]
internal static class ThirstyDeathCompatibilityPatch
{
    private static MethodBase TargetMethod()
    {
        Type[] stable = [typeof(PlayerChoiceContext), typeof(Creature), typeof(bool), typeof(float)];
        Type[] beta = [typeof(PlayerChoiceContext), typeof(Creature), typeof(CardModel), typeof(bool), typeof(float)];
        return AccessTools.DeclaredMethod(typeof(AbstractModel), "AfterDeath", beta)
            ?? AccessTools.DeclaredMethod(typeof(AbstractModel), "AfterDeath", stable)
            ?? throw new MissingMethodException(typeof(AbstractModel).FullName, "AfterDeath");
    }

    [HarmonyPostfix]
    private static void AfterDeath(AbstractModel __instance, object[] __args, ref Task __result)
    {
        if (__instance is not ThirstyPower thirsty) return;
        var creature = (Creature)__args[1];
        // Beta inserts source before wasRemovalPrevented; both end with bool, float.
        var wasRemovalPrevented = (bool)__args[^2];
        if (__result.IsCompletedSuccessfully)
            thirsty.AfterCompatibleDeath(creature, wasRemovalPrevented);
        else
            __result = AfterCompletion(__result, thirsty, creature, wasRemovalPrevented);
    }

    private static async Task AfterCompletion(Task original, ThirstyPower thirsty, Creature creature, bool wasRemovalPrevented)
    {
        await original;
        thirsty.AfterCompatibleDeath(creature, wasRemovalPrevented);
    }
}
