using System.Collections.Generic;
using NuclearOption.Networking;
using UnityEngine;

namespace RexCL.MotorPool
{
    // Factory orders, the server side: what each factory was given by the mission, what it may be ordered to build instead, and the
    // funds paid by factories put on funds. Only the host's game runs this, and only for the host's own side.
    internal static class Factories
    {
        internal sealed class Option
        {
            public UnitDefinition Unit;   // null means funds
            public string Label;
        }

        internal sealed class Record
        {
            public Factory Factory;
            public FactionHQ Owner;            // the side that held it when first seen
            public UnitDefinition Original;    // what the mission had it build
            public float OriginalInterval;
            public float Base;                 // the mission's time with the BuildTime setting applied
            public bool Touched;               // anything set by the mod, put back if the factory changes hands
            public bool Funds;                 // on funds instead of units
            public bool Changed;               // anything other than the mission's own order
            public string Place;
            public string Name;                // Place, numbered when several share it
            public List<Option> Options;
        }

        private const float PayEvery = 30f;

        private static readonly Dictionary<Factory, Record> records = new Dictionary<Factory, Record>();
        private static object mission;
        private static float lastPaid = -1f, nextSweep, nextFind;

        internal static bool Broken;

        public static bool Active => Plugin.Enabled.Value && Plugin.FactoryOrders.Value && !Broken && Role() == 1;

        // 1 hosting, 2 a guest in someone else's game, 0 not in a game.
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

        // The side's factories that can take orders: ones the mission set to build vehicles or aircraft.
        public static List<Record> For(FactionHQ hq)
        {
            Forget();
            var list = new List<Record>();
            if (hq == null) return list;
            foreach (var factory in Object.FindObjectsByType<Factory>(FindObjectsSortMode.None))
            {
                if (factory == null || factory.attachedUnit == null || factory.attachedUnit.disabled) continue;
                if (factory.attachedUnit.NetworkHQ != hq) continue;
                var record = Get(factory);
                if (record == null) continue;
                if (record.Owner != hq && !record.Touched)
                {
                    // Taken from the other side since it was first seen: ours now, with our side's vehicles.
                    record.Owner = hq;
                    record.Options = BuildOptions(record, record.Original is VehicleDefinition);
                    Speed(record);
                }
                else if (record.Owner == hq && !record.Touched) Speed(record);   // taken back after it was lost
                if (record.Owner == hq) list.Add(record);
            }
            list.Sort((a, b) => string.CompareOrdinal(a.Place, b.Place));
            var seen = new Dictionary<string, int>();
            foreach (var record in list) seen[record.Place] = seen.TryGetValue(record.Place, out int n) ? n + 1 : 1;
            var number = new Dictionary<string, int>();
            foreach (var record in list)
            {
                if (seen[record.Place] < 2) { record.Name = record.Place; continue; }
                number[record.Place] = number.TryGetValue(record.Place, out int n) ? n + 1 : 1;
                record.Name = $"{record.Place} ({number[record.Place]})";
            }
            return list;
        }

        private static Record Get(Factory factory)
        {
            if (records.TryGetValue(factory, out var record)) return record;
            var unit = factory.productionUnit;
            bool vehicles = factory.factoryType == Factory.FactoryType.Vehicles && unit is VehicleDefinition;
            bool aircraft = factory.factoryType == Factory.FactoryType.Aircraft && unit is AircraftDefinition;
            if (!vehicles && !aircraft) { records[factory] = null; return null; }   // idle, nuclear, or something new: left alone

            record = new Record
            {
                Factory = factory,
                Owner = factory.attachedUnit.NetworkHQ,
                Original = unit,
                OriginalInterval = Mathf.Max(1f, factory.productionInterval),
                Place = Place(factory),
            };
            record.Base = Mathf.Max(10f, Mathf.Round(record.OriginalInterval * Plugin.BuildTime.Value));
            record.Options = BuildOptions(record, vehicles);
            records[factory] = record;
            Speed(record);
            return record;
        }

        private static List<Option> BuildOptions(Record record, bool vehicles)
        {
            var excluded = Lineup.Names(Plugin.FactoryExcluded.Value);
            var faction = record.Owner != null ? record.Owner.faction : null;
            var units = new List<UnitDefinition>();
            if (vehicles)
            {
                foreach (var def in Encyclopedia.i.vehicles)
                {
                    if (def == null || def.unitPrefab == null || !def.IsAllowed(false)) continue;
                    if (excluded.Contains(def.unitName ?? "") || excluded.Contains(def.jsonKey ?? "")) continue;
                    if (def.unitPrefab.GetComponent<GroundVehicle>() == null) continue;
                    if (def != record.Original && !Lineup.Fields(faction, def)) continue;
                    units.Add(def);
                }
            }
            else
            {
                foreach (var def in Encyclopedia.i.aircraft)
                {
                    if (def == null || def.unitPrefab == null || !def.IsAllowed(false)) continue;
                    if (excluded.Contains(def.unitName ?? "") || excluded.Contains(def.jsonKey ?? "")) continue;
                    units.Add(def);
                }
            }
            units.Remove(record.Original);
            units.Sort((a, b) => { int c = a.value.CompareTo(b.value); return c != 0 ? c : string.CompareOrdinal(a.unitName, b.unitName); });

            var options = new List<Option>
            {
                new Option { Unit = record.Original, Label = $"{record.Original.unitName} (mission order), every {Clock(record.Base)}" },
                new Option { Unit = null, Label = $"Funds: {UnitConverter.ValueReading(FundsPerMinute(record))} a minute" },
            };
            foreach (var def in units)
                options.Add(new Option { Unit = def, Label = $"{def.unitName}, every {Clock(Interval(record, def))}" });
            return options;
        }

        // The BuildTime setting: the mission's own order, just quicker. Progress so far is kept.
        private static void Speed(Record record)
        {
            if (record.Funds || record.Changed || Mathf.Approximately(record.Base, record.OriginalInterval)) return;
            if (record.Factory.productionUnit != record.Original) return;
            record.Factory.ChangeProductionTime(record.Base);
            record.Touched = true;
        }

        // Which option the factory is on now.
        public static int Current(Record record)
        {
            if (record.Funds) return 1;
            var unit = record.Factory != null ? record.Factory.productionUnit : null;
            for (int i = 0; i < record.Options.Count; i++)
                if (record.Options[i].Unit != null && record.Options[i].Unit == unit) return i;
            return 0;
        }

        public static void Apply(Record record, int index)
        {
            if (!Active || record == null || index < 0 || index >= record.Options.Count) return;
            var factory = record.Factory;
            if (factory == null || factory.attachedUnit == null || factory.attachedUnit.NetworkHQ != record.Owner) return;
            if (index == Current(record)) return;

            var option = record.Options[index];
            if (option.Unit == null)
            {
                factory.ChangeProductionType("");   // idle: the game stops building, the mod pays funds instead
                record.Funds = true;
                if (lastPaid < 0f) lastPaid = MissionTime();
                Plugin.Log.LogInfo($"{record.Place}: now on funds, {UnitConverter.ValueReading(FundsPerMinute(record))} a minute.");
            }
            else
            {
                factory.ChangeProductionType(option.Unit.jsonKey);
                factory.ChangeProductionTime(Interval(record, option.Unit));
                record.Funds = false;
                Plugin.Log.LogInfo($"{record.Place}: now building {option.Unit.unitName}, one every {Clock(factory.productionInterval)}.");
            }
            record.Changed = index != 0;
            record.Touched = true;
        }

        // Funds every 30 seconds of mission time, and a factory that changed hands goes back to the mission's order.
        public static void Tick()
        {
            if (Role() != 1) { if (records.Count > 0) { records.Clear(); lastPaid = -1f; } return; }

            // Finds the host side's factories without waiting for the Contribute screen, so BuildTime applies from the start.
            if (Time.unscaledTime >= nextFind)
            {
                nextFind = Time.unscaledTime + 10f;
                if (GameManager.GetLocalPlayer<Player>(out var player) && player != null && player.HQ != null) For(player.HQ);
            }
            if (records.Count == 0) return;

            var current = MissionManager.CurrentMission;
            if (!ReferenceEquals(current, mission)) { mission = current; records.Clear(); lastPaid = -1f; return; }

            if (Time.unscaledTime >= nextSweep)
            {
                nextSweep = Time.unscaledTime + 5f;
                foreach (var record in records.Values)
                {
                    if (record == null || !record.Touched || record.Factory == null || record.Factory.attachedUnit == null) continue;
                    if (record.Factory.attachedUnit.NetworkHQ == record.Owner) continue;
                    Restore(record);
                }
            }

            float now = MissionTime();
            if (lastPaid < 0f) { lastPaid = now; return; }
            if (now < lastPaid) { lastPaid = now; return; }
            if (now - lastPaid < PayEvery) return;
            float elapsed = now - lastPaid;
            lastPaid = now;
            foreach (var record in records.Values)
            {
                if (record == null || !record.Funds || record.Factory == null) continue;
                var unit = record.Factory.attachedUnit;
                if (unit == null || unit.disabled || unit.NetworkHQ != record.Owner || record.Owner == null) continue;
                record.Owner.AddBonusFunds(FundsPerMinute(record) * elapsed / 60f);   // shared out to the side's players with the next payout
            }
        }

        private static void Restore(Record record)
        {
            var factory = record.Factory;
            factory.ChangeProductionType(record.Original.jsonKey);
            factory.ChangeProductionTime(record.OriginalInterval);
            record.Funds = false;
            record.Changed = false;
            record.Touched = false;
            Plugin.Log.LogInfo($"{record.Place} changed hands: back on the mission's order, {record.Original.unitName}.");
        }

        private static void Forget()
        {
            var current = MissionManager.CurrentMission;
            if (!ReferenceEquals(current, mission)) { mission = current; records.Clear(); lastPaid = -1f; }
            var gone = new List<Factory>();
            foreach (var key in records.Keys) if (key == null) gone.Add(key);
            foreach (var key in gone) records.Remove(key);
        }

        // Same value per minute as the mission's order: a dearer unit takes longer, a cheaper one is quicker.
        public static float Interval(Record record, UnitDefinition def)
        {
            if (def == record.Original || !Plugin.KeepBudget.Value || record.Original.value <= 0f || def.value <= 0f) return record.Base;
            float ratio = Mathf.Clamp(def.value / record.Original.value, Plugin.FastestRatio.Value, Plugin.SlowestRatio.Value);
            return Mathf.Max(10f, Mathf.Round(record.Base * ratio));
        }

        public static float FundsPerMinute(Record record) =>
            record.Original.value / record.Base * 60f * Plugin.FundsShare.Value;

        public static float MissionTime()
        {
            var manager = NetworkSceneSingleton<MissionManager>.i;
            return manager != null ? manager.MissionTime : Time.time;
        }

        public static string Clock(float seconds)
        {
            int s = Mathf.Max(0, Mathf.RoundToInt(seconds));
            return s >= 3600 ? $"{s / 3600}:{s / 60 % 60:00}:{s % 60:00}" : $"{s / 60}:{s % 60:00}";
        }

        // "Factory near <airbase>": the building's own airbase, or the nearest one.
        private static string Place(Factory factory)
        {
            string name = null;
            if (factory.attachedUnit is Building building)
            {
                var own = building.GetAirbase();
                if (own != null && own.SavedAirbase != null) name = own.SavedAirbase.DisplayName;
            }
            if (string.IsNullOrEmpty(name))
            {
                float best = float.MaxValue;
                var here = factory.transform.position;
                foreach (var airbase in Object.FindObjectsByType<Airbase>(FindObjectsSortMode.None))
                {
                    if (airbase == null || airbase.SavedAirbase == null || string.IsNullOrEmpty(airbase.SavedAirbase.DisplayName)) continue;
                    var at = airbase.center != null ? airbase.center.position : airbase.transform.position;
                    float d = (at - here).sqrMagnitude;
                    if (d < best) { best = d; name = airbase.SavedAirbase.DisplayName; }
                }
            }
            return string.IsNullOrEmpty(name) ? "Factory" : "Factory near " + name;
        }
    }
}
