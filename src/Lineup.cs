using System;
using System.Collections.Generic;
using System.Linq;

namespace RexCL.MotorPool
{
    // Which side fields which vehicle. The game's unit data has no owner, so the defaults come from the game's own
    // missions: the vehicles each side places, builds in factories, and stocks. A vehicle in no list (a new one from a
    // game update, say) is offered to both sides until it is added to one.
    internal static class Lineup
    {
        public const string Boscali =
            "AFV6 AA, AFV6 APC, AFV6 AT, AFV6 IFV, AFV8 APC, AFV8 IFV, AFV8 Mobile Air Defense, " +
            "HLT CEV, HLT Fire Control, HLT Flatbed, HLT Fuel Tanker, HLT Mobile Artillery, HLT Munitions Truck, HLT Radar Truck, " +
            "HLT TBM Launcher, HLT Nuclear TBM Launcher, HLT Tractor, HLT-CRAM, HLT-HEL, LCV45 Recon Truck, StratoLance R9 Launcher, Type-12 MBT";

        public const string Primeva =
            "Linebreaker APC, Linebreaker IFV, Linebreaker SAM, " +
            "MSV Ballistic Missile Launcher, MSV Nuclear Ballistic Missile Launcher, MSV CRAM, MSV Fire Control, MSV Flatbed, MSV Fuel Tanker, " +
            "MSV LADS, MSV MLRS, MSV MRAP, MSV Munitions, MSV R9 Stratolance Launcher, MSV Radar, MSV Tractor, Spearhead MBT";

        public const string Shared =
            "AeroSentry SPAAG, FGA-57 Anvil, T9K41 Boltstrike, LCV25 AA, LCV25 AT, Hexhound GMG, Hexhound SAM, M12 Jackknife";

        // Ships, from the same missions: Annex and Cursor carriers, Argus frigates, and landing craft only ever sail for Boscali;
        // Hyperion carriers and Dynamo destroyers for Primeva; both sides use Shard corvettes and Surf patrol boats.
        public const string BoscaliShips = "Annex Class Carrier, Cursor Class LFD, Argus Class Frigate, OTB-31 landing craft";
        public const string PrimevaShips = "Hyperion Class Carrier, Dynamo Class Destroyer";
        public const string SharedShips = "Shard Class Corvette, Surf Class Patrol Boat";

        private static HashSet<string> boscali, primeva, shared, boscaliShips, primevaShips, sharedShips;

        public static bool Fields(Faction faction, UnitDefinition def)
        {
            if (boscali == null)
            {
                boscali = Names(Plugin.BoscaliVehicles.Value);
                primeva = Names(Plugin.PrimevaVehicles.Value);
                shared = Names(Plugin.SharedVehicles.Value);
                boscaliShips = Names(Plugin.BoscaliShips.Value);
                primevaShips = Names(Plugin.PrimevaShips.Value);
                sharedShips = Names(Plugin.SharedShips.Value);
            }
            if (!Plugin.OwnSideOnly.Value) return true;

            bool ship = def is ShipDefinition;
            bool inBoscali = Has(ship ? boscaliShips : boscali, def), inPrimeva = Has(ship ? primevaShips : primeva, def);
            if (Has(ship ? sharedShips : shared, def) || (!inBoscali && !inPrimeva)) return true;

            string side = faction != null ? faction.factionName ?? "" : "";
            if (side.Equals("Boscali", StringComparison.OrdinalIgnoreCase)) return inBoscali;
            if (side.Equals("Primeva", StringComparison.OrdinalIgnoreCase)) return inPrimeva;
            return true;   // a side from another mod: no lineup known, so offer everything
        }

        private static bool Has(HashSet<string> names, UnitDefinition def) => names.Contains(def.unitName ?? "") || names.Contains(def.jsonKey ?? "");

        internal static HashSet<string> Names(string list) => new HashSet<string>(
            (list ?? "").Split(',').Select(s => s.Trim()).Where(s => s.Length > 0), StringComparer.OrdinalIgnoreCase);
    }
}
