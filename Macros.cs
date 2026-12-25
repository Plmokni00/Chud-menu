using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Chud.Core;
using Chud.Menu;
using Chud.UI;
using TMPro;
using UnityEngine;

namespace Chud.Mods;

internal static class Macros
{
    private const float Longest = 300f, Shortest = 0.3f, Every = 0.01f;

    private static readonly Mod Recorder = new MacroRecorder(), Gun = new MacroGun();
    private static readonly Mod Looping = Safety.Switch("Loop Macros", "Repeats a macro while you hold right trigger", false, on => Loop = on);
    private static readonly List<Macro> Saved = new();

    public static bool Loop;
    public static Macro Playing;

    private static Route recording, finished;
    private static MacroGhost ghost;
    private static float began;

    public static bool Recording => recording != null;

    private static string Folder => Path.Combine(Config.Folder, "Macros");

    public static IEnumerable<Item> Items()
    {
        yield return Recorder;
        yield return Gun;
        yield return Looping;
        if (finished != null) yield return new Command { Name = "Save Last Recording", Tip = "You did not save it yet", Run = AskToSave };
        foreach (Macro macro in Saved) yield return macro;
        yield return new Command { Name = "Rename Macro", Tip = "Pick one, then type its new name", Run = () => Pick("Rename Macro", Rename) };
        yield return new Command { Name = "Delete Macro", Tip = "Pick one. It asks you first.", Run = () => Pick("Delete Macro", Delete) };
        yield return new Command { Name = "Open Macros Folder", Tip = "Each file is one macro. Send them to friends or drop theirs in.", Run = OpenFolder };
        yield return new Command { Name = "Reload Macros", Tip = "Shows the ones you dropped in the folder", Run = Reload };
    }

    public static void Begin(VRRig rig)
    {
        recording = new Route { Zone = ZoneManagement.instance == null ? "" : ZoneManagement.instance.activeZones.Select(z => z.ToString()).FirstOrDefault() ?? "" };
        began = Time.time;
        ghost = new MacroGhost();
        Add(rig);
        ghost.Show(recording.Frames[0], "Recording", Role.Danger);
        Toasts.Show("Recording macro", "Let go to stop", Tone.Alert);
    }

    public static void Add(VRRig rig)
    {
        float time = Time.time - began;
        if (recording.Frames.Count == 0 || time <= Longest && time - recording.Length >= Every) recording.Frames.Add(Sample(rig, time));
    }

    public static void Finish()
    {
        Route made = recording;
        recording = null;
        ghost.Remove();
        if (made.Length < Shortest)
        {
            Toasts.Show("Macro not saved", "Hold it for longer", Tone.Warn);
            return;
        }

        finished = made;
        Catalog.RefreshMacros();
        AskToSave();
        Toasts.Show("Macro recorded", "Open your menu to save it", Tone.Done);
    }

    private static void AskToSave() => Catalog.Open("Save this macro?", () => new List<Item>
    {
        new Info { Name = "Length", Text = () => finished == null ? "" : Seconds(finished) },
        new Command { Name = "Yes", Tip = "Then you name it", Run = () => Catalog.Ask("Name your macro", FreeName(), Save) },
        new Command { Name = "No", Tip = "Throws it away", Run = () => { finished = null; Done(); } }
    });

    private static string Seconds(Route route) => route.Length.ToString("0.0", System.Globalization.CultureInfo.InvariantCulture) + " seconds";

    private static void Done()
    {
        Catalog.RefreshMacros();
        Catalog.GoTo("Macros");
    }

    private static string FreeName()
    {
        int number = 1;
        while (Taken("Macro " + number)) number++;
        return "Macro " + number;
    }

    private static string FileOf(string name) => Path.Combine(Folder, name + ".macro");

    private static bool Taken(string name) => File.Exists(FileOf(name)) || Catalog.Items.Any(i => string.Equals(i.Name, name, StringComparison.OrdinalIgnoreCase));

    private static string Clean(string name) => string.Concat(name.Split(Path.GetInvalidFileNameChars())).Trim(' ', '.');

    private static void Save(string typed)
    {
        string name = Clean(typed);
        if (name == "" || Taken(name))
        {
            if (name != "") Toasts.Show("That name is taken", null, Tone.Warn);
            AskToSave();
            return;
        }

        bool saved = Log.Try("Saving a macro", () =>
        {
            Directory.CreateDirectory(Folder);
            string temp = FileOf(name) + ".tmp";
            finished.Write(File.Create(temp));
            File.Move(temp, FileOf(name));
        });
        if (!saved)
        {
            Toasts.Show("Could not save it", null, Tone.Alert);
            AskToSave();
            return;
        }

        var macro = new Macro(name, finished);
        Saved.Add(macro);
        finished = null;
        Done();
        Catalog.Set(macro, true, false);
        Toasts.Show("Saved " + name, macro.Tip, Tone.Done);
    }

    public static void Load() => Log.Try("Reading the macros folder", () =>
    {
        Directory.CreateDirectory(Folder);
        List<string> names = Directory.GetFiles(Folder, "*.macro").Select(Path.GetFileNameWithoutExtension).OrderBy(n => n, StringComparer.OrdinalIgnoreCase).ToList();
        Saved.RemoveAll(m => !names.Contains(m.Name));
        foreach (string name in names.Where(n => Saved.All(m => m.Name != n)))
            if (!Log.Try("Reading the macro " + name, () => Saved.Add(new Macro(name, Route.Read(File.OpenRead(FileOf(name)), name)))))
                Toasts.Show("Can't read " + name, "That macro file is damaged", Tone.Warn);
    });

    private static void Reload()
    {
        Load();
        Catalog.RefreshMacros();
        Toasts.Show("Macros reloaded", Saved.Count == 1 ? "You have 1" : "You have " + Saved.Count, Tone.Done);
    }

    private static void Pick(string title, Action<Macro> then) => Catalog.Open(title, () =>
    {
        var items = new List<Item>(Saved.Select(m => new Command { Name = m.Name, Tip = Seconds(m.Route), Run = () => then(m) }));
        if (items.Count == 0) items.Add(new Info { Name = "None", Text = () => "You have no macros yet" });
        return items;
    });

    private static void Rename(Macro macro) => Catalog.Ask("Rename " + macro.Name, macro.Name, typed =>
    {
        string name = Clean(typed);
        bool same = string.Equals(name, macro.Name, StringComparison.OrdinalIgnoreCase);
        if (name != "" && name != macro.Name)
        {
            if (!same && Taken(name)) Toasts.Show("That name is taken", null, Tone.Warn);
            else if (Log.Try("Renaming a macro", () => File.Move(FileOf(macro.Name), FileOf(name))))
            {
                macro.Name = name;
                Config.Changed();
            }
            else Toasts.Show("Could not rename it", null, Tone.Alert);
        }
        Done();
    });

    private static void Delete(Macro macro) => Catalog.Open("Delete " + macro.Name + "?", () => new List<Item>
    {
        new Command
        {
            Name = "Yes", Tip = "You can't get it back", Run = () =>
            {
                if (Log.Try("Deleting a macro", () => File.Delete(FileOf(macro.Name)))) Saved.Remove(macro);
                else Toasts.Show("Could not delete it", null, Tone.Alert);
                Done();
            }
        },
        new Command { Name = "No", Tip = "Keeps it", Run = Done }
    });

    private static void OpenFolder()
    {
        Directory.CreateDirectory(Folder);
        Application.OpenURL(new Uri(Folder).AbsoluteUri);
    }

    private static Transform[] Parts(VRRig rig) => new[] { rig.transform, rig.head.rigTarget, rig.leftHand.rigTarget, rig.rightHand.rigTarget };

    private static VRMap[] Fingers(VRRig rig) => new VRMap[] { rig.leftThumb, rig.leftIndex, rig.leftMiddle, rig.rightThumb, rig.rightIndex, rig.rightMiddle };

    private static Vector3 Eyes(VRRig rig) => rig == Game.Me
        ? Game.Head.position
        : rig.head.rigTarget.position - rig.head.rigTarget.rotation * rig.head.trackingPositionOffset * rig.scaleFactor;

    private static float[] Sample(VRRig rig, float time)
    {
        var frame = new float[Route.Size];
        frame[0] = time;
        Put(Route.Head, Eyes(rig));
        Transform[] parts = Parts(rig);
        for (int i = 0; i < parts.Length; i++)
        {
            Put(Route.Places + i * 3, parts[i].position);
            for (int j = 0; j < 4; j++) frame[Route.Turns + i * 4 + j] = parts[i].rotation[j];
        }

        VRMap[] fingers = Fingers(rig);
        for (int i = 0; i < fingers.Length; i++) frame[Route.Fingers + i] = fingers[i].calcT;
        return frame;

        void Put(int at, Vector3 spot)
        {
            for (int i = 0; i < 3; i++) frame[at + i] = spot[i];
        }
    }

    public static Quaternion Turn(float[] frame, int part)
    {
        int at = Route.Turns + part * 4;
        return new Quaternion(frame[at], frame[at + 1], frame[at + 2], frame[at + 3]).normalized;
    }

    public static void Apply(VRRig rig, float[] frame, Vector3 offset)
    {
        Transform[] parts = Parts(rig);
        for (int i = 0; i < parts.Length; i++) parts[i].SetPositionAndRotation(Route.Spot(frame, Route.Places + i * 3) + offset, Turn(frame, i));

        VRMap[] fingers = Fingers(rig);
        for (int i = 0; i < fingers.Length; i++)
        {
            fingers[i].calcT = Mathf.Clamp01(frame[Route.Fingers + i]);
            fingers[i].LerpFinger(1f, false);
        }
    }
}

internal sealed class MacroRecorder : Mod
{
    private bool mine;

    public MacroRecorder() { Name = "Macro Recorder"; Tip = "Hold left trigger to record, let go to stop. On PC hold G."; Remembered = false; }

    private static bool Held => Controls.IsVr ? Controls.Off.Trigger : Controls.Aim.Primary;

    public override void Tick()
    {
        if (mine && !Held) Stop();
        else if (!mine && Held && !Macros.Recording && Macros.Playing == null && !MenuHost.IsOpen)
        {
            mine = true;
            Macros.Begin(Game.Me);
        }
    }

    public override void RigTick(VRRig rig)
    {
        if (mine) Macros.Add(rig);
    }

    public override void Disable()
    {
        if (mine) Stop();
    }

    private void Stop()
    {
        mine = false;
        Macros.Finish();
    }
}

internal sealed class MacroGun : Gun
{
    private bool mine;

    public MacroGun() { Name = "Macro Gun"; Tip = "Shoot someone and hold trigger to record what they do"; Locks = true; }

    protected override void Hold(VRRig rig)
    {
        if (Locked == null || mine || Macros.Recording || MenuHost.IsOpen) return;
        mine = true;
        Macros.Begin(Locked);
    }

    public override void LateTick()
    {
        base.LateTick();
        if (!mine) return;
        if (Locked == null || !Controls.Aim.Trigger) Stop();
        else Macros.Add(Locked);
    }

    public override void Disable()
    {
        if (mine) Stop();
        base.Disable();
    }

    private void Stop()
    {
        mine = false;
        Macros.Finish();
    }
}

internal sealed class Macro : Mod
{
    private const float Reach = 1f, Ahead = 1f, Glide = 10f, Arrive = 0.1f, Close = 0.5f, Pushed = 3f, Recent = 0.05f;

    public readonly Route Route;

    private MacroGhost ghost;
    private float time, glide;
    private bool used;
    private Vector3 offset, expected;
    private float[] frame;

    public Macro(string name, Route route)
    {
        Name = name;
        Route = route;
        Tip = "Stand on its ghost and hold right trigger to play it. On PC hold G.";
    }

    private bool Mine => Macros.Playing == this;

    private static bool Held => Controls.Aim.Trigger || !Controls.IsVr && Controls.Aim.Primary;

    public override void Tick()
    {
        if (Mine)
        {
            if (Held)
            {
                Step();
                return;
            }
            Stop();
        }

        if (!Held) used = false;
        else if (!used && Macros.Playing == null && !Macros.Recording && !MenuHost.IsOpen && (Route.Spot(Route.Frames[0]) - Game.Head.position).magnitude < Reach) Begin();
    }

    private void Begin()
    {
        Macros.Playing = this;
        used = true;
        time = 0f;
        frame = Route.Frames[0];
        expected = Game.Head.position;
        GlideFrom(expected - Route.Spot(frame));
        Walls.Pass(this, true);
        RigPose.Claim(this, rig => Macros.Apply(rig, frame, offset));
    }

    private void GlideFrom(Vector3 away)
    {
        offset = away;
        glide = Mathf.Max(Glide, away.magnitude / Arrive);
    }

    private void Step()
    {
        Vector3 head = Game.Head.position;
        if ((head - expected).magnitude > Pushed)
        {
            Stop(false);
            Toasts.Show("Macro stopped", "Something else moved you", Tone.Warn);
            return;
        }

        if (offset.magnitude < Close) time += Time.deltaTime;
        if (time >= Route.Length)
        {
            if (!Macros.Loop)
            {
                Stop();
                return;
            }
            GlideFrom(offset + Route.Spot(Route.At(Route.Length)) - Route.Spot(Route.Frames[0]));
            time = 0f;
        }

        offset = Vector3.MoveTowards(offset, Vector3.zero, glide * Time.deltaTime);
        frame = Route.At(time);
        expected = Route.Spot(frame) + offset;
        Game.MoveBy(expected - head);
    }

    private void Stop(bool keepSpeed = true)
    {
        Vector3 speed = Vector3.zero;
        time = Mathf.Min(time, Route.Length);
        if (time > Recent && offset.magnitude < Close) speed = (Route.Spot(Route.At(time)) - Route.Spot(Route.At(time - Recent))) / Recent;
        Macros.Playing = null;
        Walls.Pass(this, false);
        RigPose.Release(this);
        if (keepSpeed) Game.Player.SetPlayerVelocity(speed);
    }

    public override void LateTick()
    {
        ghost ??= new MacroGhost();
        ghost.Show(Mine ? Route.At(time + Ahead) : Route.Frames[0], Name, Role.Accent);
    }

    public override void Disable()
    {
        if (Mine) Stop();
        used = false;
        ghost?.Remove();
        ghost = null;
    }
}

internal sealed class MacroGhost
{
    private readonly GameObject[] parts = { Draw.Ball("Chud macro head", 0.2f), Draw.Ball("Chud macro hand", 0.1f), Draw.Ball("Chud macro hand", 0.1f) };
    private readonly TextMeshPro label = Draw.Label(null, Vector3.zero, 900f, 200f, "", 90f, Color.white, TextAlignmentOptions.Bottom, true);

    public MacroGhost()
    {
        parts[0].transform.localScale = new Vector3(0.2f, 0.2f, 0.3f);
        label.transform.localScale = Vector3.one * 0.001f;
    }

    public void Show(float[] frame, string name, Role role)
    {
        Color color = Theme.Current[role].ToColor();
        for (int i = 0; i < parts.Length; i++)
        {
            parts[i].transform.SetPositionAndRotation(Route.Spot(frame, Route.Places + 3 + i * 3), Macros.Turn(frame, i + 1));
            Draw.Tint(parts[i], color);
        }

        Vector3 at = parts[0].transform.position + Vector3.up * 0.3f;
        Camera screen = Controls.IsVr ? null : Controls.FlatCamera;
        label.transform.SetPositionAndRotation(at, Quaternion.LookRotation(at - (screen != null ? screen.transform.position : Game.Head.position), Vector3.up));
        label.text = name;
    }

    public void Remove()
    {
        foreach (GameObject part in parts) Draw.Remove(part.transform);
        Draw.Remove(label);
    }
}
