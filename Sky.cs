using System;
using System.Linq;
using Chud.Core;
using HarmonyLib;
using UnityEngine;

namespace Chud.Mods;

internal static class Sky
{
    private const int Rain = 2;
    private static readonly int[] Slots = { -1, 0, 1, 2, 3, 7 };

    private static readonly AccessTools.FieldRef<BetterDayNightManager, int> LastPicked = AccessTools.FieldRefAccess<BetterDayNightManager, int>("lastSentTimeIndex");
    private static readonly AccessTools.FieldRef<BetterDayNightManager, long> Day = AccessTools.FieldRefAccess<BetterDayNightManager, long>("gameEpochDay");
    private static readonly AccessTools.FieldRef<BetterDayNightManager, double> Now = AccessTools.FieldRefAccess<BetterDayNightManager, double>("currentTime");
    private static readonly AccessTools.FieldRef<BetterDayNightManager, Coroutine> Flash = AccessTools.FieldRefAccess<BetterDayNightManager, Coroutine>("animatingLightFlash");
    private static readonly Action<BetterDayNightManager, int, int> Redraw =
        AccessTools.MethodDelegate<Action<BetterDayNightManager, int, int>>(AccessTools.Method(typeof(BetterDayNightManager), "ChangeMaps"));

    private static int time, weather;
    private static BetterDayNightManager.WeatherType[] forecast, mine;
    private static bool busy;

    private static bool Picked => time != 0 || weather != 0;

    private static BetterDayNightManager.WeatherType Wanted =>
        weather == Rain ? BetterDayNightManager.WeatherType.Raining : BetterDayNightManager.WeatherType.None;

    public static void SetTime(int index)
    {
        BetterDayNightManager sky = BetterDayNightManager.instance;
        if (index == 0 && time != 0 && sky != null) sky.ClearTimeOfDay();
        time = index;
        Apply(sky);
    }

    public static void SetWeather(int index)
    {
        BetterDayNightManager sky = BetterDayNightManager.instance;
        if (index == 0 && weather != 0 && sky != null) sky.ClearFixedWeather();
        weather = index;
        Apply(sky);
    }

    private static int Slot(BetterDayNightManager sky) => Mathf.Min(Slots[time], sky.timeOfDayRange.Length - 1);

    private static bool IsKept(BetterDayNightManager sky) =>
        sky.weatherCycle == mine
        && (time == 0 || sky.currentSetting == TimeSettings.Static && LastPicked(sky) == Slot(sky) && Math.Abs(Now(sky) - sky.timeOfDayRange.Take(Slot(sky)).Sum() * 3600.0) < 1.0)
        && (weather == 0 || sky.overrideWeather && sky.overrideWeatherType == Wanted);

    private static void Apply(BetterDayNightManager sky)
    {
        if (sky == null || busy || !Picked && mine == null) return;
        busy = true;
        try
        {
            if (Flash(sky) != null) sky.StopCoroutine(Flash(sky));
            Flash(sky) = null;
            if (sky.weatherCycle != mine) forecast = sky.weatherCycle;
            mine = Picked ? Enumerable.Repeat(Wanted, forecast.Length).ToArray() : null;
            sky.weatherCycle = mine ?? forecast;
            if (time != 0) sky.SetTimeOfDay(Slot(sky));
            if (weather != 0) sky.SetFixedWeather(Wanted);
            sky.UpdateTimeOfDay(true);
            int now = sky.currentTimeIndex;
            if (!Picked) sky.currentWeatherIndex = ((int)(Day(sky) * sky.dayNightLightmapNames.Length) % forecast.Length + now) % forecast.Length;
            Redraw(sky, now, (now + 1) % sky.timeOfDayRange.Length);
        }
        finally { busy = false; }
    }

    [HarmonyPatch(typeof(BetterDayNightManager), "UpdateTimeOfDay")]
    private static class Keep
    {
        private static void Prefix(BetterDayNightManager __instance)
        {
            if (Picked && !busy && !IsKept(__instance)) Log.Try("Time and weather", () => Apply(__instance));
        }
    }

    [HarmonyPatch(typeof(BetterDayNightManager), "ChangeMaps")]
    private static class RainySky
    {
        private static void Prefix(BetterDayNightManager __instance, ref int fromIndex, ref int toIndex, out TimeSettings __state)
        {
            Hold(__instance, ref fromIndex, ref toIndex);
            __state = __instance.currentSetting;
            if (weather == Rain) __instance.currentSetting = TimeSettings.Normal;
        }

        private static void Postfix(BetterDayNightManager __instance, TimeSettings __state) => __instance.currentSetting = __state;
    }

    [HarmonyPatch(typeof(BetterDayNightManager), "PopulateAllLightmaps", typeof(int), typeof(int))]
    private static class Lighting { private static void Prefix(BetterDayNightManager __instance, ref int fromIndex, ref int toIndex) => Hold(__instance, ref fromIndex, ref toIndex); }

    private static void Hold(BetterDayNightManager sky, ref int fromIndex, ref int toIndex)
    {
        if (time != 0 && toIndex == (fromIndex + 1) % sky.timeOfDayRange.Length) fromIndex = toIndex = Slot(sky);
    }

    [HarmonyPatch(typeof(BetterDayNightManager), "OnPlayerJoined")]
    private static class OnlyForYou { private static bool Prefix() => !Picked; }
}
