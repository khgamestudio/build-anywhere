#nullable enable
using System;
using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using Microsoft.Xna.Framework;
using StardewModdingAPI;
using StardewModdingAPI.Events;
using StardewValley;
using xTile.Dimensions;

namespace BuildAnywhere;

public class ModEntry : Mod
{
    internal static ModConfig Config = null!;
    internal static IMonitor Logger = null!;

    private static readonly Dictionary<string, Func<bool>> AllowedLocations = new();

    public override void Entry(IModHelper helper)
    {
        Config = helper.ReadConfig<ModConfig>();
        Logger = Monitor;

        AllowedLocations["Railroad"] = () => Config.EnableRailroad;
        AllowedLocations["Woods"] = () => Config.EnableWoods;
        AllowedLocations["Backwoods"] = () => Config.EnableBackwoods;
        AllowedLocations["Forest"] = () => Config.EnableForest;
        AllowedLocations["Desert"] = () => Config.EnableDesert;
        AllowedLocations["BugLand"] = () => Config.EnableBugLand;
        AllowedLocations["Mountain"] = () => Config.EnableMountain;

        var harmony = new Harmony(ModManifest.UniqueID);

        harmony.Patch(
            original: AccessTools.Method(
                typeof(GameLocation),
                nameof(GameLocation.doesTileHaveProperty),
                new[] { typeof(int), typeof(int), typeof(string), typeof(string), typeof(bool) }
            ),
            postfix: new HarmonyMethod(typeof(ModEntry), nameof(DoesTileHaveProperty_Postfix))
        );

        // Find the public CheckItemPlantRules overload (string, bool, bool, out string)
        var checkPlantRules = typeof(GameLocation).GetMethod(
            nameof(GameLocation.CheckItemPlantRules),
            BindingFlags.Public | BindingFlags.Instance,
            null,
            new[] { typeof(string), typeof(bool), typeof(bool), typeof(string).MakeByRefType() },
            null
        );

        if (checkPlantRules != null)
        {
            harmony.Patch(
                original: checkPlantRules,
                prefix: new HarmonyMethod(typeof(ModEntry), nameof(CheckItemPlantRules_Prefix))
            );
        }
        else
        {
            Monitor.Log("Failed to find GameLocation.CheckItemPlantRules — seed planting patch will not work.", LogLevel.Error);
        }

        harmony.Patch(
            original: AccessTools.Method(typeof(GameLocation), nameof(GameLocation.CanPlantSeedsHere)),
            postfix: new HarmonyMethod(typeof(ModEntry), nameof(CanPlantSeedsHere_Postfix))
        );

        harmony.Patch(
            original: AccessTools.Method(typeof(GameLocation), nameof(GameLocation.IsBuildableLocation)),
            postfix: new HarmonyMethod(typeof(ModEntry), nameof(IsBuildableLocation_Postfix))
        );

        harmony.Patch(
            original: AccessTools.Method(
                typeof(GameLocation),
                nameof(GameLocation.isBuildable),
                new[] { typeof(Vector2), typeof(bool) }
            ),
            postfix: new HarmonyMethod(typeof(ModEntry), nameof(IsBuildable_Postfix))
        );

        helper.Events.GameLoop.GameLaunched += OnGameLaunched;
    }

    private static bool IsLocationAllowed(GameLocation? location)
    {
        if (location == null)
            return false;

        return AllowedLocations.TryGetValue(location.Name, out var check) && check();
    }

    public static void DoesTileHaveProperty_Postfix(
        GameLocation __instance,
        int xTile, int yTile,
        string propertyName, string layerName,
        ref string? __result)
    {
        // Only intervene when the game checked for "Diggable" on "Back" and got null
        if (__result != null)
            return;
        if (propertyName != "Diggable" || layerName != "Back")
            return;
        if (!IsLocationAllowed(__instance))
            return;

        // Safety: skip water tiles
        if (__instance.isWaterTile(xTile, yTile))
            return;

        // Safety: skip tiles that already have an object or terrain feature
        var tileLocation = new Vector2(xTile, yTile);
        if (__instance.objects.ContainsKey(tileLocation))
            return;
        if (__instance.terrainFeatures.ContainsKey(tileLocation))
            return;

        // Safety: skip impassable tiles (buildings, walls, etc.)
        if (!__instance.isTilePassable(new Location(xTile, yTile), Game1.viewport))
            return;

        __result = "T";
    }

    public static void CheckItemPlantRules_Prefix(
        GameLocation __instance,
        ref bool defaultAllowed)
    {
        if (defaultAllowed)
            return;
        if (!IsLocationAllowed(__instance))
            return;

        defaultAllowed = true;
    }

    public static void CanPlantSeedsHere_Postfix(
        GameLocation __instance,
        ref bool __result,
        string itemId, int tileX, int tileY, bool isGardenPot, ref string deniedMessage)
    {
        // Only intervene if planting was denied
        if (__result)
            return;
        if (!IsLocationAllowed(__instance))
            return;

        __result = true;
        deniedMessage = "";
    }

    public static void IsBuildableLocation_Postfix(
        GameLocation __instance,
        ref bool __result)
    {
        if (__result)
            return;
        if (!IsLocationAllowed(__instance))
            return;

        __result = true;
    }

    public static void IsBuildable_Postfix(
        GameLocation __instance,
        Vector2 tileLocation,
        ref bool __result)
    {
        if (__result)
            return;
        if (!IsLocationAllowed(__instance))
            return;

        int x = (int)tileLocation.X;
        int y = (int)tileLocation.Y;

        // Reject water tiles
        if (__instance.isWaterTile(x, y))
            return;

        // Reject tiles that already have a building
        if (__instance.getBuildingAt(tileLocation) != null)
            return;

        // Reject impassable tiles (walls, cliffs, etc.)
        if (!__instance.isTilePassable(new Location(x, y), Game1.viewport))
            return;

        __result = true;
    }

    private void OnGameLaunched(object? sender, GameLaunchedEventArgs e)
    {
        var gmcm = Helper.ModRegistry.GetApi<IGenericModConfigMenuApi>("spacechase0.GenericModConfigMenu");
        if (gmcm is null)
            return;

        gmcm.Register(
            mod: ModManifest,
            reset: () => Config = new ModConfig(),
            save: () => Helper.WriteConfig(Config)
        );

        gmcm.AddSectionTitle(
            mod: ModManifest,
            text: () => "Allowed Locations"
        );

        gmcm.AddBoolOption(
            mod: ModManifest,
            getValue: () => Config.EnableRailroad,
            setValue: val => Config.EnableRailroad = val,
            name: () => "Railroad",
            tooltip: () => "Allow tilling and planting at the Railroad."
        );

        gmcm.AddBoolOption(
            mod: ModManifest,
            getValue: () => Config.EnableWoods,
            setValue: val => Config.EnableWoods = val,
            name: () => "Secret Woods",
            tooltip: () => "Allow tilling and planting in the Secret Woods."
        );

        gmcm.AddBoolOption(
            mod: ModManifest,
            getValue: () => Config.EnableBackwoods,
            setValue: val => Config.EnableBackwoods = val,
            name: () => "Backwoods",
            tooltip: () => "Allow tilling and planting in the Backwoods."
        );

        gmcm.AddBoolOption(
            mod: ModManifest,
            getValue: () => Config.EnableForest,
            setValue: val => Config.EnableForest = val,
            name: () => "Cindersnap Forest",
            tooltip: () => "Allow tilling and planting in Cindersap Forest."
        );

        gmcm.AddBoolOption(
            mod: ModManifest,
            getValue: () => Config.EnableDesert,
            setValue: val => Config.EnableDesert = val,
            name: () => "Desert",
            tooltip: () => "Allow tilling and planting in the Calico Desert."
        );

        gmcm.AddBoolOption(
            mod: ModManifest,
            getValue: () => Config.EnableBugLand,
            setValue: val => Config.EnableBugLand = val,
            name: () => "Bug Land",
            tooltip: () => "Allow tilling and planting in Bug Land (experimental)."
        );

        gmcm.AddBoolOption(
            mod: ModManifest,
            getValue: () => Config.EnableMountain,
            setValue: val => Config.EnableMountain = val,
            name: () => "Mountain",
            tooltip: () => "Allow tilling, planting, and building at the Mountain (lake, mines entrance, Robin's shop)."
        );
    }
}

public interface IGenericModConfigMenuApi
{
    void Register(IManifest mod, Action reset, Action save, bool titleScreenOnly = false);

    void AddSectionTitle(IManifest mod, Func<string> text, Func<string>? tooltip = null);

    void AddBoolOption(IManifest mod, Func<bool> getValue, Action<bool> setValue,
        Func<string> name, Func<string>? tooltip = null, string? fieldId = null);
}
