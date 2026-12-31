using System.Reflection;
using Chud.Menu;
using Chud.Mods;
using Chud.UI;
using HarmonyLib;
using UnityEngine;

namespace Chud.Core;

internal sealed class Runner : MonoBehaviour
{
    public static Runner Instance { get; private set; }

    private const float Settle = 2f, Longest = 45f;
    private static readonly FieldInfo Dressed = AccessTools.Field(typeof(VRRig), "initializedCosmetics");
    private bool started, welcomed;
    private float calm, waited;

    private void Awake() => Instance = this;

    private void Update()
    {
        if (!Game.Ready) return;
        if (!started)
        {
            started = true;
            Log.Try("Start-up", Begin);
        }

        Controls.Poll();
        if (!welcomed) Welcome();
        Log.Try("Menu", MenuHost.Tick);
        Catalog.Tick();
        Boards.Tick();
        Config.Tick();
    }

    private void LateUpdate()
    {
        if (!started || !Game.Ready) return;
        Catalog.LateTick();
        Log.Try("Checkpoint", Checkpoint.LateTick);
        Log.Try("Ghost body", () => GhostBody.Show(RigPose.Driven));
        Log.Try("Menu", MenuHost.LateTick);
        Log.Try("Notifications", Toasts.LateTick);
    }

    private void OnApplicationQuit() => Config.Flush();

    private static void Begin()
    {
        Catalog.Build();
        Config.Load();
    }

    private void Welcome()
    {
        waited += Time.unscaledDeltaTime;
        bool built = Dressed == null || (bool)Dressed.GetValue(Game.Me) || waited > Longest;
        calm = !built || Game.Player.inOverlay || Time.unscaledDeltaTime > 0.1f ? 0f : calm + Time.unscaledDeltaTime;
        if (calm < Settle || !Controls.IsVr && !Application.isFocused) return;
        welcomed = true;
        Toasts.Show("Thanks for choosing Chud Menu", "please enjoy :3 " + (!Controls.IsVr ? "Press Q" : (MenuHost.HoldToOpen ? "Hold " : "Press ") + (Controls.MenuOnRight ? "B" : "Y")) + " to open", least: 10f);
    }
}
