using System.Collections.Generic;
using HarmonyLib;
using UnityEngine;
using ConvoyGroup = Faction.ConvoyGroup;

namespace RexCL.MotorPool
{
    // A bought platoon goes into the faction's stock, and depots only roll out a type while more than the mission's
    // reserve (2 by default) is in stock. One vehicle would sit in reserve forever, so single vehicles skip the stock
    // and wait in their own line for the next free depot instead.
    internal static class Delivery
    {
        private static readonly AccessTools.FieldRef<FactionHQ, Dictionary<ConvoyGroup, float>> spawnedRef =
            AccessTools.FieldRefAccess<FactionHQ, Dictionary<ConvoyGroup, float>>("convoySpawned");
        private static readonly AccessTools.FieldRef<FactionHQ, List<(VehicleDepot depot, float priority)>> depotsRef =
            AccessTools.FieldRefAccess<FactionHQ, List<(VehicleDepot depot, float priority)>>("depotSorted");

        private static readonly Dictionary<FactionHQ, Queue<VehicleDefinition>> lines = new Dictionary<FactionHQ, Queue<VehicleDefinition>>();

        // True when the order was handled here and the game's own handling should be skipped.
        public static bool Order(FactionHQ hq, ConvoyGroup group)
        {
            if (!Catalog.IsOurs(group)) return false;
            var def = group.Constituents.Count > 0 ? group.Constituents[0].Type as VehicleDefinition : null;
            if (def == null || !HasDepot(hq)) return false;   // no depot at all: let the game put it in stock, where cargo aircraft can still fetch it

            spawnedRef(hq)[group] = Time.timeSinceLevelLoad;  // starts this vehicle's own cooldown
            Line(hq).Enqueue(def);
            return true;
        }

        // Runs right after the game's own depot round, every time the HQ deploys.
        public static void Deploy(FactionHQ hq)
        {
            if (!lines.TryGetValue(hq, out var line) || line.Count == 0) return;
            var depots = depotsRef(hq);

            bool anyDepot = false;
            int count = line.Count;
            for (int i = 0; i < count; i++)
            {
                var def = line.Dequeue();
                bool sent = false;
                foreach (var entry in depots)
                {
                    if (entry.depot == null || entry.depot.Disabled) continue;
                    anyDepot = true;
                    if (entry.depot.TrySpawnVehicle(def)) { sent = true; break; }   // false while that depot is still busy
                }
                if (!sent) line.Enqueue(def);
            }

            if (!anyDepot)
            {
                // Every depot is gone: hand the vehicles to the faction's stock so nothing that was paid for is lost.
                while (line.Count > 0) hq.ModifyUnitSupply(line.Dequeue(), 1);
                Plugin.Log.LogInfo("No working depot left, waiting vehicles moved to the faction's stock.");
            }
        }

        public static void Forget()
        {
            var gone = new List<FactionHQ>();
            foreach (var hq in lines.Keys) if (hq == null) gone.Add(hq);
            foreach (var hq in gone) lines.Remove(hq);
        }

        private static bool HasDepot(FactionHQ hq)
        {
            foreach (var entry in depotsRef(hq))
                if (entry.depot != null && !entry.depot.Disabled) return true;
            return false;
        }

        private static Queue<VehicleDefinition> Line(FactionHQ hq)
        {
            Forget();
            if (!lines.TryGetValue(hq, out var line)) lines[hq] = line = new Queue<VehicleDefinition>();
            return line;
        }
    }
}
