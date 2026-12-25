using System;
using BepInEx;
using BepInEx.Configuration;
using BepInEx.Logging;
using HarmonyLib;

namespace RexCL.MotorPool
{
    // Adds single vehicles to the Contribute screen's Ground Forces list. Works only where this game is the host
    // (single player, or a match you host): the host keeps the list players buy from, so other servers are left alone.
    [BepInPlugin("rexcl.motorpool", "RexCL Motor Pool", "1.2.0")]
    public class Plugin : BaseUnityPlugin
    {
        internal static ManualLogSource Log;
        internal static bool Broken;
        private int role = -1;
        private float nextCheck;

        internal static ConfigEntry<bool> Enabled, OwnSideOnly, OfferShips;
        internal static ConfigEntry<float> Markup, CooldownBase, CooldownPerMillion, CooldownMax;
        internal static ConfigEntry<string> Excluded, BoscaliVehicles, PrimevaVehicles, SharedVehicles, BoscaliShips, PrimevaShips, SharedShips;

        // Says in the log whether the mod is on: only while you host. As a guest in anyone else's game, modded or not,
        // every hook hands straight back to the game, so you play with the normal four platoons like everyone else.
        private void Update()
        {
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

            try
            {
                Patches.Install(new Harmony("rexcl.motorpool"));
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
