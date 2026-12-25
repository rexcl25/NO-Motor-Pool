using System.Collections.Generic;
using NuclearOption.SavedMission;
using UnityEngine;

namespace RexCL.MotorPool
{
    // Where a bought ship enters the water. The game has no shipyard, so the mod uses the spots the mission itself puts
    // that side's ships at: each ship's start position and its alternative spawn points. A spot only takes ships up to the
    // size of the ship the mission placed there, so a carrier never appears in a patrol boat's cove. Spots nearest the
    // map edge come first, and a spot is skipped while another ship is close to it.
    internal static class Naval
    {
        private struct Spot
        {
            public GlobalPosition Position;
            public Quaternion Rotation;
            public float Capacity;   // value of the largest ship the mission placed here
        }

        private const float ClearRadius = 300f;

        private static Mission cachedMission;
        private static readonly Dictionary<string, List<Spot>> spots = new Dictionary<string, List<Spot>>();

        // True when this mission has at least one spot for this side that can take this ship.
        public static bool Offered(Faction faction, ShipDefinition def)
        {
            foreach (var spot in Spots(faction))
                if (Fits(spot, def)) return true;
            return false;
        }

        public static bool TryFind(Faction faction, ShipDefinition def, out GlobalPosition position, out Quaternion rotation)
        {
            var ships = Object.FindObjectsByType<Ship>(FindObjectsSortMode.None);
            foreach (var spot in Spots(faction))
            {
                if (!Fits(spot, def)) continue;
                float clear = ClearRadius + def.length;
                bool taken = false;
                foreach (var ship in ships)
                {
                    if (ship == null || ship.disabled) continue;
                    if ((ship.transform.GlobalPosition() - spot.Position).magnitude < clear) { taken = true; break; }
                }
                if (taken) continue;
                position = spot.Position;
                rotation = spot.Rotation;
                return true;
            }
            position = default;
            rotation = Quaternion.identity;
            return false;
        }

        private static bool Fits(Spot spot, ShipDefinition def) => def.value <= spot.Capacity + 0.01f;

        private static List<Spot> Spots(Faction faction)
        {
            var mission = MissionManager.CurrentMission;
            if (mission != cachedMission)
            {
                cachedMission = mission;
                spots.Clear();
            }
            string side = faction != null ? faction.factionName ?? "" : "";
            if (spots.TryGetValue(side, out var list)) return list;

            list = new List<Spot>();
            if (mission?.ships != null)
            {
                foreach (var saved in mission.ships)
                {
                    if (saved == null || saved.faction != side) continue;
                    if (!Encyclopedia.Lookup.TryGetValue(saved.type ?? "", out var placed) || !(placed is ShipDefinition)) continue;
                    Add(list, saved.globalPosition, saved.rotation, placed.value);
                    if (saved.spawnPoints != null)
                        foreach (var point in saved.spawnPoints)
                            if (point != null) Add(list, point.position, point.rotation, placed.value);
                }
            }
            // Map edge first: the mission's own reinforcements come in from there.
            list.Sort((a, b) => Flat(b.Position).CompareTo(Flat(a.Position)));
            spots[side] = list;
            Plugin.Log.LogInfo($"{side}: {list.Count} ship spots in this mission.");
            return list;
        }

        private static void Add(List<Spot> list, GlobalPosition position, Quaternion rotation, float capacity)
        {
            if (rotation.x == 0f && rotation.y == 0f && rotation.z == 0f && rotation.w == 0f) rotation = Quaternion.identity;
            rotation.Normalize();
            // Two ships the mission placed close together give one spot that takes the larger of them.
            for (int i = 0; i < list.Count; i++)
            {
                if ((list[i].Position - position).magnitude < 50f)
                {
                    if (capacity > list[i].Capacity) list[i] = new Spot { Position = list[i].Position, Rotation = list[i].Rotation, Capacity = capacity };
                    return;
                }
            }
            list.Add(new Spot { Position = position, Rotation = rotation, Capacity = capacity });
        }

        private static float Flat(GlobalPosition p) => p.x * p.x + p.z * p.z;
    }
}
