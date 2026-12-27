using System;
using System.Reflection;
using BepInEx;
using Chud.Core;
using HarmonyLib;
using UnityEngine;

namespace Chud;

[BepInPlugin("chudmenu", "Chud Menu", Version)]
public sealed class Plugin : BaseUnityPlugin
{
    public const string Version = "1.0.0";

    private void Awake()
    {
        Log.Source = Logger;
        var harmony = new Harmony("chudmenu");

        foreach (Type type in Assembly.GetExecutingAssembly().GetTypes())
        {
            if (!type.IsDefined(typeof(HarmonyPatch), false)) continue;
            try { harmony.CreateClassProcessor(type).Patch(); }
            catch (Exception ex) { Log.Error("Hook " + type.Name + " failed; its feature is off", ex); }
        }
    }

    private void Start()
    {
        var host = new GameObject("Chud Menu");
        DontDestroyOnLoad(host);
        host.AddComponent<Runner>();
    }
}
