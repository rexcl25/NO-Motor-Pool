using System;
using BepInEx;
using BepInEx.Configuration;
using BepInEx.Logging;
using HarmonyLib;

namespace RexCL.MotorPool
{
    // Adds single vehicles to the Contribute screen's Ground Forces list. Works only where this game is the host
    // (single player, or a match you host): the host keeps the list players buy from, so other servers are left alone.
    [BepInPlugin("rexcl.motorpool", "RexCL Motor Pool", "1.3.0")]
    public class Plugin : BaseUnityPlugin
    {
        internal static ManualLogSource Log;
        internal static bool Broken;
        private int role = -1;
        private float nextCheck;

        internal static ConfigEntry<bool> Enabled, OwnSideOnly, OfferShips, FactoryOrders, KeepBudget;
        internal static ConfigEntry<float> Markup, CooldownBase, CooldownPerMillion, CooldownMax, FundsShare, FastestRatio, SlowestRatio, BuildTime;
        internal static ConfigEntry<string> Excluded, BoscaliVehicles, PrimevaVehicles, SharedVehicles, BoscaliShips, PrimevaShips, SharedShips, FactoryExcluded;

        // Says in the log whether the mod is on: only while you host. As a guest in anyone else's game, modded or not,
        // every hook hands straight back to the game, so you play with the normal four platoons like everyone else.
        private void Update()
        {
            if (Enabled.Value && FactoryOrders.Value && !Factories.Broken)
            {
                try { Factories.Tick(); }
                catch (Exception e) { Factories.Broken = true; Log.LogError("Factory orders switched off after an error, factories run as the mission set them: " + e); }
            }

            if (UnityEngine.Time.unscaledTime < nextCheck) return;
            nextCheck = UnityEngine.Time.unscaledTime + 2f;
            int now = Catalog.Role();
            if (now == role) return;
            role = now;
            if (now == 1) Log.LogInfo(Enabled.Value && !Broken ? "Hosting: single vehicles are on for this match." : "Hosting, but the mod is switched off.");
            else if (now == 2) Log.LogInfo("Joined a game someone else hosts: Motor Pool is off for this match.");
        }

        private void Awake()
        {
            Log = Logger;

            Enabled = Config.Bind("General", "Enabled", true,
                "Offer single vehicles on the Contribute screen when you are the host.");
            Markup = Config.Bind("Prices", "SingleUnitMarkup", 1.1f,
                new ConfigDescription("Price of one vehicle compared with the game's own platoon price for it (vehicle value plus full ammunition). " +
                                      "1.1 means 10% more than buying it as part of a platoon.", new AcceptableValueRange<float>(0.5f, 5f)));
            CooldownBase = Config.Bind("Cooldowns", "Seconds", 10f,
                new ConfigDescription("Shortest wait before the same vehicle can be bought again.", new AcceptableValueRange<float>(0f, 600f)));
            CooldownPerMillion = Config.Bind("Cooldowns", "ExtraSecondsPerMillion", 1f,
                new ConfigDescription("Seconds added for every $1m the vehicle costs.", new AcceptableValueRange<float>(0f, 60f)));
            CooldownMax = Config.Bind("Cooldowns", "MaxSeconds", 30f,
                new ConfigDescription("Longest wait for any vehicle. The game's own platoons wait 60 to 180 seconds.", new AcceptableValueRange<float>(0f, 600f)));
            Excluded = Config.Bind("Vehicles", "Excluded", "HLT Nuclear TBM Launcher, MSV Nuclear Ballistic Missile Launcher",
                "Vehicle names, separated by commas, that are never offered.");
            OwnSideOnly = Config.Bind("Vehicles", "OwnSideOnly", true,
                "Offer each side only its own vehicles plus the shared ones. Off offers every vehicle to both sides.");
            BoscaliVehicles = Config.Bind("Vehicles", "Boscali", Lineup.Boscali, "Vehicles only Boscali (BDF) can buy, separated by commas.");
            PrimevaVehicles = Config.Bind("Vehicles", "Primeva", Lineup.Primeva, "Vehicles only Primeva (PALA) can buy, separated by commas.");
            SharedVehicles = Config.Bind("Vehicles", "Shared", Lineup.Shared,
                "Vehicles both sides can buy. A vehicle in none of the three lists is offered to both sides.");
            OfferShips = Config.Bind("Ships", "Offer", true,
                "Offer single ships too. They appear at the ship spots the mission uses for your side, edge of the map first, and only on missions where your side has ships.");
            BoscaliShips = Config.Bind("Ships", "Boscali", Lineup.BoscaliShips, "Ships only Boscali (BDF) can buy, separated by commas.");
            PrimevaShips = Config.Bind("Ships", "Primeva", Lineup.PrimevaShips, "Ships only Primeva (PALA) can buy, separated by commas.");
            SharedShips = Config.Bind("Ships", "Shared", Lineup.SharedShips, "Ships both sides can buy. A ship in none of the three lists is offered to both sides.");

            FactoryOrders = Config.Bind("Factories", "Enabled", true,
                "Show the FACTORIES box on the Contribute screen when you are the host, to change what your side's factories build or put them on funds.");
            BuildTime = Config.Bind("Factories", "BuildTime", 0.5f,
                new ConfigDescription("Your side's factory build times as a share of the mission's own. 0.5 builds twice as fast, 1 keeps the mission's times. " +
                                      "Funds from a factory on funds follow the same speed.", new AcceptableValueRange<float>(0.1f, 2f)));
            KeepBudget = Config.Bind("Factories", "KeepBudget", true,
                "A factory keeps the budget the mission gave it: a unit worth twice as much takes twice as long to build, a cheaper one is quicker. " +
                "Off keeps the mission's build time for anything.");
            FastestRatio = Config.Bind("Factories", "FastestRatio", 0.25f,
                new ConfigDescription("With KeepBudget, the shortest build time as a share of the mission's own (0.25 = at most 4 times as fast).",
                    new AcceptableValueRange<float>(0.05f, 1f)));
            SlowestRatio = Config.Bind("Factories", "SlowestRatio", 4f,
                new ConfigDescription("With KeepBudget, the longest build time as a multiple of the mission's own.", new AcceptableValueRange<float>(1f, 20f)));
            FundsShare = Config.Bind("Factories", "FundsShare", 0.75f,
                new ConfigDescription("A factory on funds pays this share of the value it would have built in the same time, using the unit and time the mission gave it.",
                    new AcceptableValueRange<float>(0f, 2f)));
            FactoryExcluded = Config.Bind("Factories", "Excluded", "HLT Nuclear TBM Launcher, MSV Nuclear Ballistic Missile Launcher",
                "Unit names, separated by commas, that factories are never ordered to build.");

            var harmony = new Harmony("rexcl.motorpool");
            try
            {
                Patches.InstallFactories(harmony);
            }
            catch (Exception e)
            {
                Factories.Broken = true;
                Log.LogError("Could not hook the factory orders, that part is off: " + e);
            }

            try
            {
                Patches.Install(harmony);
                Log.LogInfo("RexCL Motor Pool loaded. Single vehicles appear on the Contribute screen while you host.");
            }
            catch (Exception e)
            {
                Broken = true;
                Log.LogError("Could not hook the game, the mod is off: " + e);
            }
        }
    }
}
