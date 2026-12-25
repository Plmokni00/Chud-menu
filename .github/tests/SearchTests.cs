using System;
using System.Collections.Generic;
using System.Linq;
using Chud.Menu;
using Chud.UI;
using UnityEngine;

internal static class SearchTests
{
    public static void Run(Action<bool, string> check)
    {
        Search(check);
        Pages(check);
        Naming(check);
        MacroButtons(check);
        Following(check);
    }

    private static string Names(MenuView view) => string.Join(",", view.Rows.Select(r => r.Label));

    private static void Say(string query)
    {
        Catalog.Press("wipe");
        foreach (char letter in query) Catalog.Press("type:" + letter);
    }

    private static void Search(Action<bool, string> check)
    {
        void Finds(string query, string names)
        {
            Say(query);
            check(Names(Catalog.View()) == names, "Search: " + query + " finds " + Names(Catalog.View()) + ", not " + names);
        }

        Layout.Style = Style.Tiles;
        Catalog.Build();
        Catalog.Press("search");
        check(Catalog.Searching && Catalog.View().Home, "Search: the categories stay up until you type");
        Finds("fly", "Fly,Fly Speed,Joystick Fly");
        Finds("BOOST sp", "Speed Boost");
        Finds("antireport", "Anti-Report");
        Finds("airhorn", "Airhorn");
        Finds("about", "");
        check(Catalog.View().Tip == "No mods match that", "Search: says when nothing matches");
        Finds("   noclip", "Noclip");
        Catalog.Press("row:Noclip");
        check(Catalog.View().Rows[0].On, "Search: a result can be turned on");

        Say("flyx");
        Catalog.Press("erase");
        check(Catalog.Query == "fly", "Search: backspace removes a letter");
        Say(new string('a', 40));
        check(Catalog.Query.Length == 24, "Search: stops at 24 letters");

        Say("visual");
        Catalog.Press("page:1");
        check(Catalog.View().Page == 1 && Catalog.View().Pages > 1, "Search: has pages");
        Catalog.Press("tab:2");
        check(Catalog.Query == "" && Catalog.Searching && Catalog.View().Page == 0 && Catalog.View().Title == "Movement Mods", "Search: a category clears it and starts at the first page");
        Say("visual");
        Catalog.Press("page:1");
        Catalog.Press("home");
        check(Catalog.Query == "" && Catalog.View().Home && Catalog.View().Page == 0, "Search: Home clears it");
        Catalog.Press("done");
        check(!Catalog.Searching, "Search: Close ends it");

        Catalog.Press("row:Nothing");
        MenuHost.Typing = true;
        check(Catalog.TipOf(null).Contains("Esc") && !Catalog.TipOf(null).Contains("Q closes"), "Search: the hint is right while typing");
        MenuHost.Typing = false;
        check(Catalog.TipOf(null).Contains("Q closes"), "Search: the hint goes back after typing");
    }

    private static void Pages(Action<bool, string> check)
    {
        int fps = 72;
        var people = new List<Item> { new Command { Name = "Bob: the 2nd", Run = () => Catalog.Open("Bob: the 2nd", () => new List<Item> { new Info { Name = "FPS", Text = () => fps + " FPS" } }) } };
        Catalog.Press("tab:2");
        Catalog.Open("Players", () => people);
        check(Catalog.View().Title == "Players" && Catalog.Live.Count == 1, "Players: the list opens");
        people.Add(new Command { Name = "Amy", Run = () => { } });
        check(Catalog.Live.Count == 2 && Names(Catalog.View()) == "Bob: the 2nd,Amy", "Players: someone joining shows up");
        Catalog.Press("row:Bob: the 2nd");
        check(Names(Catalog.View()) == "72 FPS", "Players: a name with a colon opens");
        RowView before = Catalog.Live.Single();
        fps = 90;
        RowView after = Catalog.Live.Single();
        check(before.Id == after.Id && after.Label == "90 FPS", "Players: new FPS is new text on the same row");
        Say("noclip");
        Catalog.Press("done");
        check(Catalog.View().Title == "Movement Mods", "Players: searching leaves the page");
    }

    private static void Naming(Action<bool, string> check)
    {
        string told = null;
        void Ask()
        {
            told = null;
            Catalog.Press("tab:2");
            Catalog.Ask("Rename City 1", "City 1", name => told = name);
        }

        Ask();
        check(Catalog.Asking && Catalog.Searching && Catalog.Query == "City 1" && Catalog.View().Title == "Rename City 1", "Naming: opens with the old name");
        Catalog.Press("erase");
        Catalog.Press("type:2");
        check(Catalog.View().Rows.Count == 1 && Catalog.View().Title == "Rename City 1", "Naming: typing does not search");
        Catalog.Press("done");
        check(told == "City 2" && !Catalog.Asking && !Catalog.Searching && Catalog.Query == "", "Naming: Close gives the new name");
        Ask();
        Catalog.Press("wipe");
        Catalog.Press("done");
        check(told == "", "Naming: clearing it gives nothing");
        Ask();
        Catalog.Press("home");
        Say("noclip");
        Catalog.Press("done");
        check(told == null && !Catalog.Asking, "Naming: Home forgets the question");
    }

    private static void MacroButtons(Action<bool, string> check)
    {
        Chud.Mods.Macros.Names.Add("City Jump");
        Chud.Mods.Macros.Names.Add("fly");
        Catalog.RefreshMacros();
        Catalog.GoTo("Macros");
        check(Names(Catalog.View()) == "Macro Recorder,City Jump", "Macros: each one is a button, and one called Fly can't clash with the mod");
        Catalog.Press("row:City Jump");
        var macro = (Mod)Catalog.Items.Find(i => i.Name == "City Jump");
        check(macro.On, "Macros: its button turns it on");
        Chud.Mods.Macros.Names.Remove("City Jump");
        Catalog.RefreshMacros();
        check(Names(Catalog.View()) == "Macro Recorder" && !macro.On && !Catalog.Items.Contains(macro), "Macros: a deleted one is switched off and gone");
    }

    private static void Following(Action<bool, string> check)
    {
        Vector3 Look(float degrees) => new(MathF.Sin(degrees / Mathf.Rad2Deg), 0f, MathF.Cos(degrees / Mathf.Rad2Deg));
        bool Faces(Follow follow, float yaw) => Mathf.Abs(Mathf.DeltaAngle(follow.Yaw, yaw)) < 4f;
        var follow = new Follow();
        void Run(Vector3 head, Vector3 look)
        {
            for (int i = 0; i < 180; i++) follow.Step(head, look, 1f / 90f);
        }

        var home = new Vector3(0f, 1.6f, 0f);
        var away = new Vector3(1f, 1.6f, 2f);
        follow.Start(home, Look(20f));
        Run(home, Look(45f));
        Run(new Vector3(0.08f, 1.55f, 0.05f), Look(20f));
        check(Mathf.Abs(follow.Yaw - 20f) < 0.01f && (follow.Spot - home).magnitude < 0.001f, "Keyboard: small head moves leave it still");
        Run(home, Look(110f));
        check(Faces(follow, 110f), "Keyboard: comes around when you turn");
        Run(home, Look(-170f));
        check(Faces(follow, -170f), "Keyboard: comes around when you turn past behind");
        Run(away, Look(-170f));
        check((follow.Spot - away).magnitude < 0.03f, "Keyboard: comes along when you walk");
        float yaw = follow.Yaw;
        Run(away, new Vector3(0f, 1f, 0f));
        check(follow.Yaw == yaw, "Keyboard: looking straight up does not spin it");
    }
}
