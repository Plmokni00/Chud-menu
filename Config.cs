using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using BepInEx;
using Chud.Menu;
using Newtonsoft.Json;
using UnityEngine;

namespace Chud.Core;

/// <summary>Saves what is switched on, every setting's option, and pins. Everything is stored by name.</summary>
internal static class Config
{
    private sealed class Data
    {
        public List<string> On = new();
        public Dictionary<string, string> Settings = new();
        public List<string> Pins = new();
    }

    public static string Folder => Path.Combine(Paths.GameRootPath, "Chud Menu");

    private static string MainFile => Path.Combine(Folder, "Menu.json");

    private static string PresetFile(int slot) => Path.Combine(Folder, "Preset " + (slot + 1) + ".json");

    private static bool dirty, loading;
    private static float saveAt;

    public static void Changed()
    {
        if (loading) return;
        dirty = true;
        saveAt = Time.unscaledTime + 2f;
    }

    public static void Tick()
    {
        if (dirty && Time.unscaledTime >= saveAt) Flush();
    }

    public static void Flush()
    {
        if (!dirty) return;
        dirty = false;
        Write(MainFile);
    }

    public static void Load() => Apply(Read(MainFile));

    public static bool SavePreset(int slot) => Write(PresetFile(slot));

    public static bool LoadPreset(int slot)
    {
        Data data = Read(PresetFile(slot));
        if (data == null) return false;
        Apply(data);
        Changed();
        return true;
    }

    public static void Reset()
    {
        Apply(null);
        Changed();
    }

    private static void Apply(Data data)
    {
        loading = true;
        try
        {
            foreach (Choice choice in Catalog.Items.OfType<Choice>())
            {
                string saved = null;
                data?.Settings?.TryGetValue(choice.Name, out saved);
                int index = Array.IndexOf(choice.Options, saved);
                choice.Select(index >= 0 ? index : choice.Default);
            }

            foreach (Mod mod in Catalog.Items.OfType<Mod>())
            {
                bool on = data?.On != null ? mod.Remembered && data.On.Contains(mod.Name) : mod.DefaultOn;
                Catalog.Set(mod, on, false);
            }

            Catalog.Pins.Clear();
            if (data?.Pins != null) Catalog.Pins.UnionWith(data.Pins);
        }
        finally { loading = false; }
    }

    private static bool Write(string path) => Log.Try("Saving " + path, () =>
    {
        var data = new Data
        {
            On = Catalog.Items.OfType<Mod>().Where(m => Catalog.IsWanted(m) && m.Remembered).Select(m => m.Name).ToList(),
            Settings = Catalog.Items.OfType<Choice>().ToDictionary(c => c.Name, c => c.Value),
            Pins = Catalog.Pins.ToList()
        };

        Directory.CreateDirectory(Folder);
        // Written beside the real file first, so a crash mid-save cannot destroy the old one.
        string temp = path + ".tmp";
        File.WriteAllText(temp, JsonConvert.SerializeObject(data, Formatting.Indented));
        if (File.Exists(path)) File.Replace(temp, path, path + ".bak");
        else File.Move(temp, path);
    });

    private static Data Read(string path)
    {
        foreach (string file in new[] { path, path + ".bak" })
        {
            if (!File.Exists(file)) continue;
            try
            {
                Data data = JsonConvert.DeserializeObject<Data>(File.ReadAllText(file));
                if (data != null) return data;
            }
            catch (Exception ex) { Log.Error("Reading " + file, ex); }
        }
        return null;
    }
}
