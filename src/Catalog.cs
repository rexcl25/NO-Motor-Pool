using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using HarmonyLib;
using NuclearOption.Networking;
using UnityEngine;
using ConvoyGroup = Faction.ConvoyGroup;

namespace RexCL.MotorPool
{
    // The single vehicle "platoons". They live beside each faction's own list, never inside it, and are only handed out
    // while this game is the server, so a server without the mod never sees an index it does not know.
    internal static class Catalog
    {
        private class Entry
        {
            public List<ConvoyGroup> Extras;
            public List<ConvoyGroup> Base;
            public int BaseCount;
            public List<ConvoyGroup> Combined;
        }

        private static readonly Dictionary<Faction, Entry> entries = new Dictionary<Faction, Entry>();
        private static readonly HashSet<ConvoyGroup> ours = new HashSet<ConvoyGroup>();
        private static readonly AccessTools.FieldRef<ConvoyGroup, float> costRef = AccessTools.FieldRefAccess<ConvoyGroup, float>("cost");
        private static readonly AccessTools.FieldRef<Faction, List<ConvoyGroup>> groupsRef = AccessTools.FieldRefAccess<Faction, List<ConvoyGroup>>("convoyGroups");
        private static readonly HashSet<string> listed = new HashSet<string>();

        public static bool Active => Plugin.Enabled.Value && !Plugin.Broken && IsServer();

        // What this game is doing right now: 1 hosting, 2 a guest in someone else's game, 0 not in a game.
        public static int Role()
        {
            try
            {
                var manager = NetworkManagerNuclearOption.i;
                if (manager == null) return 0;
                if (manager.Server != null && manager.Server.Active) return 1;
                if (manager.Client != null && manager.Client.Active) return 2;
            }
            catch { }
            return 0;
        }

        public static bool IsServer()
        {
            try
            {
                var manager = NetworkManagerNuclearOption.i;
                return manager != null && manager.Server != null && manager.Server.Active;
            }
            catch { return false; }
        }

        public static bool IsOurs(ConvoyGroup group) => group != null && ours.Contains(group);

        public static int BaseCount(Faction faction) => groupsRef(faction)?.Count ?? 0;

        public static List<ConvoyGroup> Extras(Faction faction)
        {
            if (!entries.TryGetValue(faction, out var entry))
            {
                entry = new Entry { Extras = Build(faction) };
                entries[faction] = entry;
            }
            return entry.Extras;
        }

        // The list the Contribute screen shows: the faction's own platoons first, so their numbers never change, then single vehicles.
        public static List<ConvoyGroup> Combined(Faction faction, List<ConvoyGroup> baseList)
        {
            var extras = Extras(faction);
            var entry = entries[faction];
            if (entry.Combined == null || entry.Base != baseList || entry.BaseCount != baseList.Count)
            {
                entry.Base = baseList;
                entry.BaseCount = baseList.Count;
                entry.Combined = new List<ConvoyGroup>(baseList.Count + extras.Count);
                entry.Combined.AddRange(baseList);
                entry.Combined.AddRange(extras);
            }
            return entry.Combined;
        }

        private static List<ConvoyGroup> Build(Faction faction)
        {
            var excluded = new HashSet<string>(
                (Plugin.Excluded.Value ?? "").Split(',').Select(s => s.Trim()).Where(s => s.Length > 0),
                StringComparer.OrdinalIgnoreCase);
            var own = groupsRef(faction);

            var defs = new List<VehicleDefinition>();
            foreach (var def in Encyclopedia.i.vehicles)
            {
                if (def == null || def.unitPrefab == null) continue;
                if (!def.IsAllowed(false)) continue;
                if (excluded.Contains(def.unitName) || excluded.Contains(def.jsonKey)) continue;
                if (def.unitPrefab.GetComponent<GroundVehicle>() == null) continue;   // depots can only roll out ground vehicles
                if (!Lineup.Fields(faction, def)) continue;                            // the other side's vehicles
                defs.Add(def);
            }
            defs.Sort((a, b) =>
            {
                int c = ((int)a.vehicleType).CompareTo((int)b.vehicleType);
                if (c != 0) return c;
                c = a.value.CompareTo(b.value);
                return c != 0 ? c : string.CompareOrdinal(a.unitName, b.unitName);
            });

            // Ships after every vehicle, cheapest first. Whether this mission has a spot for one is checked when the list is shown.
            var ships = new List<ShipDefinition>();
            if (Plugin.OfferShips.Value && Encyclopedia.i.ships != null)
            {
                foreach (var def in Encyclopedia.i.ships)
                {
                    if (def == null || def.unitPrefab == null) continue;
                    if (!def.IsAllowed(false)) continue;
                    if (excluded.Contains(def.unitName) || excluded.Contains(def.jsonKey)) continue;
                    if (def.unitPrefab.GetComponent<Ship>() == null) continue;
                    if (!Lineup.Fields(faction, def)) continue;
                    ships.Add(def);
                }
                ships.Sort((a, b) => { int c = a.value.CompareTo(b.value); return c != 0 ? c : string.CompareOrdinal(a.unitName, b.unitName); });
            }
            var all = new List<UnitDefinition>(defs.Count + ships.Count);
            all.AddRange(defs);
            all.AddRange(ships);

            // The index travels as one byte when the screen asks for the cooldown.
            int room = 255 - (own?.Count ?? 0);
            if (all.Count > room) all.RemoveRange(room, all.Count - room);

            var result = new List<ConvoyGroup>(all.Count);
            var log = new StringBuilder();
            foreach (var def in all)
            {
                var vehicle = def as VehicleDefinition;
                var group = new ConvoyGroup
                {
                    Name = (vehicle != null ? Label(vehicle.vehicleType) : "Ship") + ": " + def.unitName,
                    icon = vehicle != null ? Icon(own, vehicle.vehicleType) : (def.mapIcon != null ? def.mapIcon : def.friendlyIcon),
                };
                group.Constituents.Add(new Faction.ConvoyUnit { Type = def, Count = 1 });

                float platoonPrice;
                try { platoonPrice = group.GetCost(); }           // the game's own formula: value plus a full load of ammunition
                catch { platoonPrice = def.value; }
                if (platoonPrice <= 0f) platoonPrice = def.value;
                float price = platoonPrice * Plugin.Markup.Value;
                costRef(group) = price;
                group.coolDown = Mathf.Max(0f, Mathf.Min(Plugin.CooldownMax.Value, Plugin.CooldownBase.Value + Plugin.CooldownPerMillion.Value * price));

                result.Add(group);
                ours.Add(group);
                log.Append($"\n  {group.Name}: {UnitConverter.ValueReading(price)} (platoon rate {UnitConverter.ValueReading(platoonPrice)}), cooldown {group.coolDown:F0}s");
            }

            if (listed.Add(faction.factionName ?? ""))
                Plugin.Log.LogInfo($"{faction.factionName}: {result.Count} single vehicles on offer:{log}");
            return result;
        }

        // The matching platoon's icon: tank, mechanized infantry, air defense, or logistics. The vehicles' own map icons are plain white shapes.
        private static Sprite Icon(List<ConvoyGroup> own, VehicleType type)
        {
            if (own == null || own.Count == 0) return null;
            int slot;
            switch (type)
            {
                case VehicleType.MBT: case VehicleType.ART: slot = 0; break;
                case VehicleType.UGV: case VehicleType.LCV: case VehicleType.AFV: slot = 1; break;
                case VehicleType.AAA: case VehicleType.IR_SAM: case VehicleType.R_SAM: case VehicleType.RDR: slot = 2; break;
                default: slot = 3; break;
            }
            return own[Mathf.Min(slot, own.Count - 1)].icon;
        }

        private static string Label(VehicleType type)
        {
            switch (type)
            {
                case VehicleType.TRUCK: return "Support";
                case VehicleType.UGV: return "Drone";
                case VehicleType.LCV: return "Light";
                case VehicleType.AFV: return "Armored";
                case VehicleType.MBT: return "Tank";
                case VehicleType.ART: return "Artillery";
                case VehicleType.AAA: return "AA gun";
                case VehicleType.IR_SAM: return "SAM (IR)";
                case VehicleType.R_SAM: return "SAM (radar)";
                case VehicleType.RDR: return "Radar";
                default: return type.ToString();
            }
        }
    }
}
