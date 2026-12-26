using System;
using System.Collections.Generic;
using System.Reflection;
using System.Reflection.Emit;
using System.Runtime.CompilerServices;
using HarmonyLib;
using NuclearOption.Networking;
using UnityEngine;
using ConvoyGroup = Faction.ConvoyGroup;

namespace RexCL.MotorPool
{
    // Every place the mod steps into the game. Any error switches the mod off and leaves the game's own behavior.
    // The two tiny Faction lookups are swapped at the places that call them, not patched themselves, because the
    // game's runtime may copy such short methods straight into their callers, where a patch would never run.
    internal static class Patches
    {
        private static readonly AccessTools.FieldRef<ContributeToFaction, Transform> listRef =
            AccessTools.FieldRefAccess<ContributeToFaction, Transform>("convoySelectBackground");

        private static readonly MethodInfo gameGroups = AccessTools.Method(typeof(Faction), nameof(Faction.GetConvoyGroups));
        private static readonly MethodInfo gameLookup = AccessTools.Method(typeof(Faction), nameof(Faction.TryGetConvoyGroup), new[] { typeof(int), typeof(ConvoyGroup).MakeByRefType() });
        private static readonly MethodInfo modGroups = AccessTools.Method(typeof(Patches), nameof(Groups));
        private static readonly MethodInfo modLookup = AccessTools.Method(typeof(Patches), nameof(Lookup));

        private static int swapped;

        // The FACTORIES box: shown beside the Contribute dialog each time it opens (host only), hidden otherwise.
        public static void InstallFactories(Harmony harmony)
        {
            var reset = AccessTools.Method(typeof(ContributeToFaction), "ResetValues")
                        ?? throw new Exception("ContributeToFaction.ResetValues not found");
            foreach (var field in new[] { "currentFunds", "localHq", "aircraftDropdown", "giveVehicleConfirm" })
                if (AccessTools.Field(typeof(ContributeToFaction), field) == null) throw new Exception("ContributeToFaction." + field + " not found");
            harmony.Patch(reset, postfix: new HarmonyMethod(typeof(Patches), nameof(FactoriesOpened)));
        }

        private static void FactoriesOpened(ContributeToFaction __instance)
        {
            if (Factories.Broken) return;
            try { FactoryPanel.Show(__instance); }
            catch (Exception e) { Factories.Broken = true; Plugin.Log.LogError("Factory orders switched off after an error: " + e); }
        }

        public static void Install(Harmony harmony)
        {
            // Contribute screen: the list it shows and buys from.
            Swap(harmony, AccessTools.Method(typeof(ContributeToFaction), nameof(ContributeToFaction.RefreshVehicleList)), nameof(SwapGroups));
            Swap(harmony, AccessTools.Method(typeof(ContributeToFaction), nameof(ContributeToFaction.PurchaseConvoy)), nameof(SwapGroups));
            Swap(harmony, StateMachine(AccessTools.Method(typeof(ConvoyPurchaseOption), nameof(ConvoyPurchaseOption.CheckAllowedToSpawnConvoy))), nameof(SwapGroups));
            // Server: the purchase itself and the cooldown check.
            Swap(harmony, AccessTools.GetDeclaredMethods(typeof(Player)).Find(m => m.Name.StartsWith("UserCode_CmdPurchaseConvoy")), nameof(SwapLookup));
            Swap(harmony, AccessTools.Method(typeof(FactionHQ), nameof(FactionHQ.ServerGetDelaySpawnConvoy)), nameof(SwapLookup));
            if (swapped != 5) throw new InvalidOperationException($"Found {swapped} of the 5 places the game reads its platoon list. A game update probably changed them.");

            harmony.Patch(AccessTools.Method(typeof(FactionHQ), nameof(FactionHQ.AddConvoy)), prefix: Hook(nameof(OrderPrefix)));
            harmony.Patch(AccessTools.Method(typeof(FactionHQ), "DeployVehicles"), postfix: Hook(nameof(DeployPostfix)));
            harmony.Patch(AccessTools.Method(typeof(ContributeToFaction), nameof(ContributeToFaction.RefreshVehicleList)), postfix: Hook(nameof(ScreenPostfix)));
        }

        private static HarmonyMethod Hook(string name) => new HarmonyMethod(typeof(Patches), name);

        private static void Swap(Harmony harmony, MethodBase target, string transpiler)
        {
            if (target == null) throw new MissingMethodException("A Contribute screen method the mod needs is missing.");
            harmony.Patch(target, transpiler: Hook(transpiler));
        }

        private static MethodBase StateMachine(MethodInfo asyncMethod)
        {
            var attribute = asyncMethod?.GetCustomAttribute<AsyncStateMachineAttribute>();
            return attribute == null ? null : AccessTools.Method(attribute.StateMachineType, "MoveNext");
        }

        private static IEnumerable<CodeInstruction> SwapGroups(IEnumerable<CodeInstruction> code) => Replace(code, gameGroups, modGroups);
        private static IEnumerable<CodeInstruction> SwapLookup(IEnumerable<CodeInstruction> code) => Replace(code, gameLookup, modLookup);

        private static IEnumerable<CodeInstruction> Replace(IEnumerable<CodeInstruction> code, MethodInfo from, MethodInfo to)
        {
            bool found = false;
            foreach (var instruction in code)
            {
                if (instruction.Calls(from))
                {
                    instruction.opcode = OpCodes.Call;
                    instruction.operand = to;
                    found = true;
                }
                yield return instruction;
            }
            if (found) swapped++;
        }

        private static void SwitchOff(Exception e)
        {
            Plugin.Broken = true;   // until the game restarts; the saved setting is left alone
            Plugin.Log.LogError("Switched off after an error: " + e);
        }

        // Stands in for Faction.GetConvoyGroups: the faction's own platoons, then single vehicles while hosting.
        public static List<ConvoyGroup> Groups(Faction faction)
        {
            var own = faction.GetConvoyGroups();
            if (own == null || !Catalog.Active) return own;
            try { return Catalog.Combined(faction, own); }
            catch (Exception e) { SwitchOff(e); return own; }
        }

        // Stands in for Faction.TryGetConvoyGroup(int): numbers past the faction's own platoons are single vehicles.
        public static bool Lookup(Faction faction, int index, out ConvoyGroup convoyGroup)
        {
            if (Catalog.Active)
            {
                try
                {
                    int i = index - Catalog.BaseCount(faction);
                    var extras = Catalog.Extras(faction);
                    if (i >= 0 && i < extras.Count)
                    {
                        convoyGroup = extras[i];
                        return true;
                    }
                }
                catch (Exception e) { SwitchOff(e); }
            }
            return faction.TryGetConvoyGroup(index, out convoyGroup);
        }

        private static bool OrderPrefix(FactionHQ __instance, ConvoyGroup convoy)
        {
            try { return !Delivery.Order(__instance, convoy); }
            catch (Exception e) { SwitchOff(e); return true; }
        }

        private static void DeployPostfix(FactionHQ __instance)
        {
            try { Delivery.Deploy(__instance); }
            catch (Exception e) { Plugin.Log.LogError("Depot delivery failed: " + e); }
        }

        private static void ScreenPostfix(ContributeToFaction __instance)
        {
            if (!Catalog.Active) { SidePanel.Hide(listRef(__instance)); return; }   // a guest, or switched off: no box at all
            try { SidePanel.Fill(__instance, listRef(__instance)); }
            catch (Exception e) { Plugin.Log.LogError("Could not lay out the single vehicle list: " + e); }
        }
    }
}
