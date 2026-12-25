using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using Chud.Core;
using Chud.Menu;
using Chud.UI;
using TMPro;
using UnityEngine;

namespace Chud.Mods;

internal static class Macros
{
    public static readonly List<Route> Saved = new();
    public static readonly PlayMacros Player = new();
    public static readonly RecordMacro Recorder = new();
    public static float Speed = 1f;
    public static bool Loop;

    private static int taken = -1;

    private static string Folder => Path.Combine(Config.Folder, "Macros");

    public static string Button => !Controls.IsVr ? "T" : Controls.MenuOnRight ? "A" : "X";

    public static IEnumerable<Item> Items()
    {
        yield return Player;
        yield return Recorder;
        yield return new Command { Name = "Saved Macros", Tip = "Play, rename or delete them", Run = Open };
        yield return Safety.Switch("Loop Macros", "Starts over at the end until you press X", false, on => Loop = on);
        yield return Movement.Numbers("Macro Speed", "1 is how fast you did it", 2, v => Speed = v, 0.5f, 0.75f, 1f, 1.25f, 1.5f, 2f).In("x");
    }

    public static bool Take()
    {
        if (!Controls.Off.PrimaryDown || MenuHost.IsOpen || taken == Time.frameCount) return false;
        taken = Time.frameCount;
        return true;
    }

    private static string FileOf(string name) => Path.Combine(Folder, name + ".macro");

    public static void Load() => Log.Try("Reading the macros folder", () =>
    {
        Directory.CreateDirectory(Folder);
        List<string> names = Directory.GetFiles(Folder, "*.macro").Select(Path.GetFileNameWithoutExtension).OrderBy(n => n, StringComparer.OrdinalIgnoreCase).ToList();
        Saved.RemoveAll(r => !names.Contains(r.Name));
        foreach (string name in names.Where(n => Saved.All(r => r.Name != n)))
            if (!Log.Try("Reading the macro " + name, () => Saved.Add(Route.Read(File.OpenRead(FileOf(name)), name)))) Toasts.Show("Can't read " + name, "That macro file is damaged", Tone.Warn);
    });

    public static bool Save(Route route)
    {
        string place = route.Zone == "" ? "Macro" : Regex.Replace(char.ToUpperInvariant(route.Zone[0]) + route.Zone.Substring(1), "(?<=[a-z])(?=[A-Z0-9])", " ");
        return Log.Try("Saving a macro", () =>
        {
            Directory.CreateDirectory(Folder);
            route.Name = Free(place + " ", 1);
            string temp = FileOf(route.Name) + ".tmp";
            route.Write(File.Create(temp));
            File.Move(temp, FileOf(route.Name));
            Saved.Add(route);
        });
    }

    private static string Free(string name, int number)
    {
        while (File.Exists(FileOf(name + number))) number++;
        return name + number;
    }

    private static List<string> Zones() =>
        ZoneManagement.instance == null ? new List<string>() : ZoneManagement.instance.activeZones.Select(z => z.ToString()).ToList();

    public static string Zone() => Zones().FirstOrDefault() ?? "";

    private static void Open()
    {
        Load();
        Catalog.Open("Saved Macros", All);
    }

    private static List<Item> All()
    {
        var items = new List<Item> { new Command { Name = "Open Macros Folder", Tip = "Each file is one macro. Send them to friends or drop theirs in.", Run = OpenFolder } };
        if (Saved.Count == 0) items.Add(new Info { Name = "None", Text = () => "None yet. Turn on Record Macro." });
        items.AddRange(Saved.Select(r => new Command { Name = r.Name, Tip = About(r), Run = () => Show(r) }));
        return items;
    }

    private static string About(Route route) => Mathf.Max(1, Mathf.RoundToInt(route.Length)) + " seconds" + (route.Zone == "" ? "" : ", starts in " + route.Zone);

    private static void Show(Route route) => Catalog.Open(route.Name, () => new List<Item>
    {
        new Command { Name = "Back to Macros", Tip = "Shows all of them again", Run = Open },
        new Info { Name = "About", Text = () => About(route) },
        new Command { Name = "Play Now", Tip = "Takes you to the start and plays it", Run = () => Go(route, true) },
        new Command { Name = "Go to Start", Tip = "Takes you there without playing it", Run = () => Go(route, false) },
        new Command { Name = "Rename", Tip = "Type a new name for it", Run = () => Catalog.Ask("Rename " + route.Name, route.Name, name => Rename(route, name)) },
        new Command { Name = "Delete", Tip = "Asks you first", Run = () => Sure(route) }
    });

    private static void Sure(Route route) => Catalog.Open("Delete " + route.Name + "?", () => new List<Item>
    {
        new Command { Name = "Keep It", Tip = "Goes back", Run = () => Show(route) },
        new Command { Name = "Delete It", Tip = "You can't get it back", Run = () => Delete(route) }
    });

    private static void Go(Route route, bool play)
    {
        if (route.Zone != "" && Zones().Count > 0 && !Zones().Contains(route.Zone))
        {
            Toasts.Show("You are in the wrong map", "It starts in " + route.Zone, Tone.Warn);
            return;
        }

        Player.Stop();
        Game.TeleportTo(Game.Player.bodyCollider.transform.position + Route.Spot(route.Frames[0]) - Game.Head.position);
        if (!play) return;
        Catalog.Set(Player, true, false);
        Player.Begin(route, 0f);
    }

    private static void Rename(Route route, string name)
    {
        name = string.Concat(name.Split(Path.GetInvalidFileNameChars())).Trim(' ', '.');
        if (name != "" && name != route.Name)
        {
            bool taken = !string.Equals(name, route.Name, StringComparison.OrdinalIgnoreCase) && File.Exists(FileOf(name));
            if (taken) Toasts.Show("That name is taken", null, Tone.Warn);
            else if (Log.Try("Renaming a macro", () => File.Move(FileOf(route.Name), FileOf(name)))) route.Name = name;
            else Toasts.Show("Could not rename it", null, Tone.Alert);
        }
        Show(route);
    }

    private static void Delete(Route route)
    {
        if (!Log.Try("Deleting a macro", () => File.Delete(FileOf(route.Name))))
        {
            Toasts.Show("Could not delete it", null, Tone.Alert);
            return;
        }

        Player.Forget(route);
        Toasts.Show("Deleted " + route.Name, null, Tone.Off);
        Open();
    }

    private static void OpenFolder()
    {
        Directory.CreateDirectory(Folder);
        Application.OpenURL(new Uri(Folder).AbsoluteUri);
    }

    private static Transform[] Parts(VRRig rig) => new[] { rig.transform, rig.head.rigTarget, rig.leftHand.rigTarget, rig.rightHand.rigTarget };

    private static VRMap[] Fingers(VRRig rig) => new VRMap[] { rig.leftThumb, rig.leftIndex, rig.leftMiddle, rig.rightThumb, rig.rightIndex, rig.rightMiddle };

    public static float[] Sample(VRRig rig, float time)
    {
        var frame = new float[Route.Size];
        frame[0] = time;
        Put(Route.Head, Game.Head.position);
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

    public static void Apply(VRRig rig, float[] frame, Vector3 offset)
    {
        Transform[] parts = Parts(rig);
        for (int i = 0; i < parts.Length; i++)
        {
            int turn = Route.Turns + i * 4;
            parts[i].SetPositionAndRotation(Route.Spot(frame, Route.Places + i * 3) + offset,
                new Quaternion(frame[turn], frame[turn + 1], frame[turn + 2], frame[turn + 3]).normalized);
        }

        VRMap[] fingers = Fingers(rig);
        for (int i = 0; i < fingers.Length; i++)
        {
            fingers[i].calcT = Mathf.Clamp01(frame[Route.Fingers + i]);
            fingers[i].LerpFinger(1f, false);
        }
    }
}

internal sealed class RecordMacro : Mod
{
    private const float Longest = 300f, Every = 0.01f;

    private Route route;
    private LineRenderer line;
    private float began;

    public RecordMacro() { Name = "Record Macro"; Tip = "Press X to start, then X again to stop and save"; Remembered = false; }

    public override void Tick()
    {
        if (Macros.Player.Playing) return;
        if (route != null && Time.time - began >= Longest) Catalog.Set(this, false, false);
        else if (!Macros.Take()) return;
        else if (route != null) Catalog.Set(this, false, false);
        else if (RigPose.Driven) Toasts.Show("Can't record right now", "Another mod is moving your body", Tone.Warn);
        else Begin();
    }

    private void Begin()
    {
        route = new Route { Zone = Macros.Zone() };
        began = Time.time;
        line = Draw.Line("Chud macro recording", 0.02f, false, 0);
        Draw.Tint(line, Theme.Current[Role.Danger].ToColor());
        Game.Tagger.StartVibration(Controls.Off.IsLeft, 0.5f, 0.1f);
        Toasts.Show("Recording", "Press " + Macros.Button + " to stop", Tone.Alert);
    }

    public override void RigTick(VRRig rig)
    {
        if (route == null) return;
        float time = Time.time - began;
        if (route.Frames.Count > 0 && time - route.Length < Every) return;
        route.Frames.Add(Macros.Sample(rig, route.Frames.Count == 0 ? 0f : time));
        if (route.Frames.Count % 6 != 1) return;
        line.positionCount++;
        line.SetPosition(line.positionCount - 1, Game.Head.position);
    }

    public override void Disable()
    {
        if (route == null) return;
        Route made = route;
        route = null;
        Draw.Remove(line);
        Game.Tagger.StartVibration(Controls.Off.IsLeft, 0.5f, 0.1f);
        if (made.Length < 0.5f) Toasts.Show("Not saved", "That was too short", Tone.Warn);
        else if (!Macros.Save(made)) Toasts.Show("Could not save it", null, Tone.Alert);
        else
        {
            Catalog.Set(Macros.Player, true, false);
            Toasts.Show("Saved " + made.Name, "Stand on the line and press " + Macros.Button + " to play it", Tone.Done);
        }
    }
}

internal sealed class PlayMacros : Mod
{
    private const float Reach = 2f, Sight = 30f, Glide = 10f, Close = 0.5f, Pushed = 3f, Recent = 0.05f;

    private readonly Dictionary<Route, LineRenderer> lines = new();
    private readonly GameObject[] ghost = new GameObject[3];
    private TextMeshPro label;
    private Route playing, near;
    private float time, nearTime, nextLook;
    private bool ready;
    private Vector3 offset, expected;
    private float[] frame;

    public bool Playing => playing != null;

    public PlayMacros() { Name = "Play Macros"; Tip = "Shows your macros. Stand on a line and press X to play or stop."; }

    public override void Enable() => Macros.Load();

    public override void Tick()
    {
        if (Playing)
        {
            if (Macros.Take()) Stop();
            else Step();
            return;
        }

        if (Macros.Recorder.On || !Macros.Take()) return;
        Route route = Route.Pick(Macros.Saved, Game.Head.position, Reach, out float at);
        if (route != null) Begin(route, at);
        else Toasts.Show("No macro here", "Stand on one of the lines first", Tone.Warn);
    }

    public void Begin(Route route, float at)
    {
        playing = route;
        time = at;
        frame = route.At(at);
        expected = Game.Head.position;
        offset = expected - Route.Spot(frame);
        Walls.Pass(this, true);
        RigPose.Claim(this, rig => Macros.Apply(rig, frame, offset));
        Game.Tagger.StartVibration(Controls.Off.IsLeft, 0.3f, 0.05f);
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

        if (offset.magnitude < Close) time += Time.deltaTime * Macros.Speed;
        if (time >= playing.Length)
        {
            if (!Macros.Loop)
            {
                Stop();
                return;
            }
            offset += Route.Spot(playing.At(playing.Length)) - Route.Spot(playing.Frames[0]);
            time = 0f;
        }

        offset = Vector3.MoveTowards(offset, Vector3.zero, Glide * Time.deltaTime);
        frame = playing.At(time);
        expected = Route.Spot(frame) + offset;
        Game.MoveBy(expected - head);
    }

    public void Stop(bool keepSpeed = true)
    {
        if (!Playing) return;
        Vector3 speed = Vector3.zero;
        time = Mathf.Min(time, playing.Length);
        if (keepSpeed && time > Recent && offset.magnitude < Close)
            speed = (Route.Spot(playing.At(time)) - Route.Spot(playing.At(time - Recent))) / Recent * Macros.Speed;
        playing = null;
        Walls.Pass(this, false);
        RigPose.Release(this);
        if (keepSpeed) Game.Player.SetPlayerVelocity(speed);
    }

    public void Forget(Route route)
    {
        if (playing == route) Stop();
        nextLook = 0f;
    }

    public override void LateTick()
    {
        if (Time.time >= nextLook) Look();
        bool show = near != null && !Playing && !Macros.Recorder.On;
        if (label == null) Make();
        label.gameObject.SetActive(show);
        foreach (GameObject ball in ghost) ball.SetActive(show);
        if (!show) return;

        float[] pose = near.At(Time.time * Macros.Speed % near.Length);
        for (int i = 0; i < ghost.Length; i++) ghost[i].transform.position = Route.Spot(pose, Route.Places + 3 + i * 3);

        Vector3 at = Route.Spot(near.At(ready ? nearTime : 0f)) + Vector3.up * 0.45f;
        Camera screen = Controls.IsVr ? null : Controls.FlatCamera;
        Vector3 away = at - (screen != null ? screen.transform.position : Game.Head.position);
        label.transform.SetPositionAndRotation(at, Quaternion.LookRotation(away, Vector3.up));
        label.text = ready ? near.Name + "\nPress " + Macros.Button : near.Name;
    }

    private void Look()
    {
        nextLook = Time.time + 0.25f;
        Vector3 head = Game.Head.position;
        near = Route.Pick(Macros.Saved, head, Reach, out nearTime);
        ready = near != null;
        if (!ready) near = Route.Pick(Macros.Saved, head, Sight, out _);

        List<Route> seen = Macros.Saved.Where(r => { r.Nearest(head, out float far); return far <= Sight; }).ToList();
        foreach (Route route in lines.Keys.Except(seen).ToList())
        {
            Draw.Remove(lines[route]);
            lines.Remove(route);
        }

        foreach (Route route in seen)
        {
            if (!lines.ContainsKey(route)) lines[route] = Trace(route);
            Draw.Tint(lines[route], Theme.Current[route == near ? Role.Accent : Role.Track].ToColor());
        }

        if (ghost[0] == null) return;
        foreach (GameObject ball in ghost) Draw.Tint(ball, Theme.Current.Accent.ToColor());
    }

    private static LineRenderer Trace(Route route)
    {
        Vector3[] points = route.Frames.Where((_, i) => i % 6 == 0 || i == route.Frames.Count - 1).Select(f => Route.Spot(f)).ToArray();
        LineRenderer line = Draw.Line("Chud macro", 0.02f, false, points.Length);
        line.SetPositions(points);
        return line;
    }

    private void Make()
    {
        for (int i = 0; i < ghost.Length; i++)
        {
            ghost[i] = Draw.Ball("Chud macro ghost", i == 0 ? 0.24f : 0.1f);
            Draw.Tint(ghost[i], Theme.Current.Accent.ToColor());
        }
        label = Draw.Label(null, Vector3.zero, 900f, 260f, "", 90f, Color.white, TextAlignmentOptions.Bottom, true);
        label.transform.localScale = Vector3.one * 0.001f;
    }

    public override void Disable()
    {
        Stop();
        foreach (LineRenderer line in lines.Values) Draw.Remove(line);
        lines.Clear();
        Draw.Remove(label);
        label = null;
        for (int i = 0; i < ghost.Length; i++)
        {
            if (ghost[i] != null) Draw.Remove(ghost[i].transform);
            ghost[i] = null;
        }
        near = null;
        nextLook = 0f;
    }
}
