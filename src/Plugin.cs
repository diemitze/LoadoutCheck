using BepInEx;
using BepInEx.Configuration;
using BepInEx.Logging;
using BepInEx.Unity.IL2CPP;
using HarmonyLib;
using UnityEngine;

namespace LoadoutCheck
{
    [BepInPlugin(PluginGuid, PluginName, PluginVersion)]
    [BepInProcess("EscapeFromTarkov.exe")]
    public sealed class Plugin : BasePlugin
    {
        public const string PluginGuid = "com.20fpsguy.loadoutcheck";
        public const string PluginName = "Loadout Check";
        public const string PluginVersion = "2.1.0";

        internal static ManualLogSource Logger;
        internal static ConfigEntry<bool> ShowBadges;
        internal static ConfigEntry<bool> ShowRadiation;
        internal static ConfigEntry<int> BadgeSize;
        internal static ConfigEntry<bool> AskBeforeRaid;
        internal static ConfigEntry<bool> CheckFood;
        internal static ConfigEntry<bool> WarningSound;
        internal static ConfigEntry<int> MinAmmo;

        private Harmony _harmony;

        public override void Load()
        {
            Logger = Log;

            ShowBadges = Config.Bind("Badges", "Show badges", true,
                "Small icons on meds showing what they fix: heavy bleed, light bleed, fracture, pain, HP, stims, water, food.");
            ShowRadiation = Config.Bind("Badges", "Show radiation badge", false,
                "Badge on meds that remove radiation exposure. Off by default because vanilla radiation is rare.");
            BadgeSize = Config.Bind("Badges", "Badge size", 20,
                new ConfigDescription("Icon size in pixels.", new AcceptableValueRange<int>(12, 40)));

            AskBeforeRaid = Config.Bind("Checklist", "Ask before raid", true,
                "Warn and ask for confirmation before the map list when meds, ammo or a weapon are missing. PMC raids only.");
            CheckFood = Config.Bind("Checklist", "Check food and water", true,
                "Include food and water in the checklist.");
            WarningSound = Config.Bind("Checklist", "Warning sound", true,
                "Play a sound when the warning pops up.");
            MinAmmo = Config.Bind("Checklist", "Minimum rounds", 90,
                new ConfigDescription("Rounds for your weapon's caliber you should carry.", new AcceptableValueRange<int>(10, 500)));

            _harmony = new Harmony(PluginGuid);
            _harmony.PatchAll(typeof(Plugin).Assembly);
            Logger.LogInfo($"{PluginName} {PluginVersion} loaded");
        }

        public override bool Unload()
        {
            _harmony?.UnpatchSelf();
            Icons.Clear();
            return true;
        }
    }
}
