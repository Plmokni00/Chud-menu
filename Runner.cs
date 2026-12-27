using Chud.Menu;
using Chud.Mods;
using Chud.UI;
using UnityEngine;

namespace Chud.Core;

internal sealed class Runner : MonoBehaviour
{
    public static Runner Instance { get; private set; }

    private bool started;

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
        Toasts.Show("Thanks for choosing Chud Menu", "please enjoy :3 " + (!Controls.IsVr ? "Press Q" : (MenuHost.HoldToOpen ? "Hold " : "Press ") + (Controls.MenuOnRight ? "B" : "Y")) + " to open");
    }
}
