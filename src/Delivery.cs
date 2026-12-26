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
        private static readonly Dictionary<FactionHQ, Queue<ShipDefinition>> harbors = new Dictionary<FactionHQ, Queue<ShipDefinition>>();
        private static readonly HashSet<FactionHQ> waitingLogged = new HashSet<FactionHQ>();
        private static int shipCount;

        // True when the order was handled here and the game's own handling should be skipped.
        public static bool Order(FactionHQ hq, ConvoyGroup group)
        {
            if (!Catalog.IsOurs(group)) return false;
            if (group.Constituents.Count > 0 && group.Constituents[0].Type is ShipDefinition ship)
            {
                spawnedRef(hq)[group] = Time.timeSinceLevelLoad;
                Harbor(hq).Enqueue(ship);   // the game has no stock for ships, so it always waits here for a free spot
                return true;
            }
            var def = group.Constituents.Count > 0 ? group.Constituents[0].Type as VehicleDefinition : null;
            if (def == null || !HasDepot(hq)) return false;   // no depot at all: let the game put it in stock, where cargo aircraft can still fetch it

            spawnedRef(hq)[group] = Time.timeSinceLevelLoad;  // starts this vehicle's own cooldown
            Line(hq).Enqueue(def);
            return true;
        }

        // Runs right after the game's own depot round, every time the HQ deploys.
        public static void Deploy(FactionHQ hq)
        {
            LaunchShip(hq);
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

        // One ship per round, so ships bought together never appear on top of each other.
        private static void LaunchShip(FactionHQ hq)
        {
            if (!harbors.TryGetValue(hq, out var harbor) || harbor.Count == 0) return;
            var ship = harbor.Peek();
            if (!Naval.TryFind(hq.faction, ship, out var position, out var rotation))
            {
                if (!waitingLogged.Contains(hq)) { waitingLogged.Add(hq); Plugin.Log.LogInfo("A bought ship is waiting for a free ship spot."); }
                return;
            }
            harbor.Dequeue();
            waitingLogged.Remove(hq);
            shipCount++;
            NetworkSceneSingleton<Spawner>.i.SpawnShip(ship.unitPrefab, position, rotation, hq, $"RexCL_{ship.jsonKey}_{shipCount}", 0.7f, holdPosition: false);
            Plugin.Log.LogInfo($"{hq.faction.factionName}: {ship.unitName} launched.");
        }

        public static void Forget()
        {
            var gone = new List<FactionHQ>();
            foreach (var hq in lines.Keys) if (hq == null) gone.Add(hq);
            foreach (var hq in gone) lines.Remove(hq);
            gone.Clear();
            foreach (var hq in harbors.Keys) if (hq == null) gone.Add(hq);
            foreach (var hq in gone) { harbors.Remove(hq); waitingLogged.Remove(hq); }
        }

        private static Queue<ShipDefinition> Harbor(FactionHQ hq)
        {
            Forget();
            if (!harbors.TryGetValue(hq, out var harbor)) harbors[hq] = harbor = new Queue<ShipDefinition>();
            return harbor;
        }

        // One vehicle out of the side's stock, free, including the ones the mission holds back in reserve. It joins the
        // same line as bought single vehicles and rolls out of the next free depot.
        public static bool SendFromStock(FactionHQ hq, VehicleDefinition def)
        {
            if (hq == null || def == null || !Factories.Active || Plugin.Broken || !HasDepot(hq)) return false;   // Broken: the depot hook that drains the line is off
            if (hq.GetVehicleSupplyRemaining(def) < 1) return false;
            hq.ModifyUnitSupply(def, -1);
            Line(hq).Enqueue(def);
            Plugin.Log.LogInfo($"{def.unitName} sent out of stock, {hq.GetVehicleSupplyRemaining(def)} left.");
            return true;
        }

        public static bool HasDepot(FactionHQ hq)
        {
            if (hq == null) return false;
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
