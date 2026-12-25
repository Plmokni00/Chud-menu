using System;
using System.Collections.Generic;
using System.Linq;
using Chud.Menu;
using Chud.UI;

internal sealed class VRRig
{
}

namespace UnityEngine
{
    internal struct Vector3
    {
        public float x, y, z;

        public Vector3(float x, float y, float z) => (this.x, this.y, this.z) = (x, y, z);

        public float sqrMagnitude => x * x + y * y + z * z;
        public float magnitude => MathF.Sqrt(x * x + y * y + z * z);

        public static Vector3 operator +(Vector3 a, Vector3 b) => new(a.x + b.x, a.y + b.y, a.z + b.z);
        public static Vector3 operator -(Vector3 a, Vector3 b) => new(a.x - b.x, a.y - b.y, a.z - b.z);
        public static Vector3 operator *(Vector3 a, float b) => new(a.x * b, a.y * b, a.z * b);
    }

    internal static class Mathf
    {
        public const float Rad2Deg = 180f / MathF.PI;

        public static int RoundToInt(float a) => (int)MathF.Round(a);
        public static float Max(float a, float b) => MathF.Max(a, b);
        public static int Max(int a, int b) => Math.Max(a, b);
        public static int Clamp(int a, int low, int high) => Math.Clamp(a, low, high);
        public static float Clamp01(float a) => Math.Clamp(a, 0f, 1f);
        public static float Exp(float a) => MathF.Exp(a);
        public static float Abs(float a) => MathF.Abs(a);
        public static float Atan2(float a, float b) => MathF.Atan2(a, b);
        public static float DeltaAngle(float a, float b) => MathF.IEEERemainder(b - a, 360f);
    }

    internal static class Time
    {
        public static float smoothDeltaTime = 0.01f, realtimeSinceStartup = 0f;
    }

    internal static class Application
    {
        public static void OpenURL(string url)
        {
        }
    }
}

namespace Chud.Core
{
    internal static class Log
    {
        public static bool Try(string what, Action step)
        {
            step?.Invoke();
            return true;
        }
    }

    internal static class Config
    {
        public static void Changed()
        {
        }
    }
}

namespace Chud.UI
{
    internal static class MenuHost
    {
        public static bool Typing;

        public static void StartTyping()
        {
        }

        public static void Redraw()
        {
        }
    }

    internal static class Toasts
    {
        public static void Show(string title, string detail = null, Tone tone = Tone.Info)
        {
        }
    }
}

namespace Chud.Mods
{
    internal sealed class Fake : Mod
    {
        public Fake(string name) => Name = name;

        public static IEnumerable<Item> Many(params string[] names) => names.Select(n => new Fake(n) { Tip = "About " + n });
    }

    internal static class Options
    {
        public static IEnumerable<Item> Items() => new Item[]
        {
            new Choice { Name = "Fly Speed", Options = new[] { "Slow", "Fast" } },
            new Info { Name = "About", Text = () => "Chud Menu" }
        };

        public static IEnumerable<Item> Credits() => Fake.Many();
    }

    internal static class Movement
    {
        public static IEnumerable<Item> Items() => Fake.Many("Joystick Fly", "Fly", "Speed Boost", "Noclip");
    }

    internal static class Macros
    {
        public static IEnumerable<Item> Items() => Names.Select(Make).ToList();

        private static readonly Dictionary<string, Item> Made = new();

        private static Item Make(string name) => Made.TryGetValue(name, out Item made) ? made : Made[name] = new Fake(name);

        public static List<string> Names = new() { "Macro Recorder" };

        public static void Load()
        {
        }
    }

    internal static class Visuals
    {
        public static IEnumerable<Item> Items() => Fake.Many(Enumerable.Range(0, 40).Select(i => "Visual " + i).ToArray());
    }

    internal static class Fun
    {
        public static IEnumerable<Item> Items() => Fake.Many("Bracelet");
    }

    internal static class Safety
    {
        public static IEnumerable<Item> Items() => Fake.Many("Anti-Report");
    }

    internal static class BodyMods
    {
        public static IEnumerable<Item> Items() => Fake.Many();
    }

    internal static class TagMods
    {
        public static IEnumerable<Item> Items() => Fake.Many();
    }

    internal static class RoomMods
    {
        public static IEnumerable<Item> Items() => Fake.Many();

        public static void Leave()
        {
        }
    }

    internal static class MasterMods
    {
        public static IEnumerable<Item> Items() => Fake.Many();
    }

    internal static class Soundboard
    {
        public static IEnumerable<Item> Items() => Fake.Many("Airhorn");
    }

    internal static class SpeedBoost
    {
        public static void Apply()
        {
        }
    }

    internal static class RigPose
    {
        public static bool Driven => false;

        public static void Apply(VRRig rig)
        {
        }
    }
}
