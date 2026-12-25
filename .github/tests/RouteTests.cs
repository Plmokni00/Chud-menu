using System;
using System.IO;
using Chud.Core;
using UnityEngine;

internal static class RouteTests
{
    private static float[] Frame(float time, float x, float turn = 1f)
    {
        var frame = new float[Route.Size];
        frame[0] = time;
        frame[Route.Head] = frame[Route.Places] = x;
        for (int i = 0; i < 4; i++) frame[Route.Turns + i * 4 + 3] = turn;
        return frame;
    }

    private static Route Line(string name, float from, float to)
    {
        var route = new Route { Name = name, Zone = "city" };
        for (int i = 0; i <= 10; i++) route.Frames.Add(Frame(i * 0.1f, from + (to - from) * i / 10f));
        return route;
    }

    private static byte[] Bytes(Route route)
    {
        var file = new MemoryStream();
        route.Write(file);
        return file.ToArray();
    }

    private static bool Refuses(byte[] file)
    {
        try { Route.Read(new MemoryStream(file), "bad"); }
        catch (Exception ex) when (ex is IOException or InvalidDataException) { return true; }
        return false;
    }

    public static void Run(Action<bool, string> check)
    {
        bool Near(float a, float b) => MathF.Abs(a - b) < 0.001f;
        Route route = Line("a", 0f, 10f);
        check(Near(Route.Spot(route.At(0.55f)).x, 5.5f), "Macro: moves smoothly between moments");
        check(Near(Route.Spot(route.At(-1f)).x, 0f) && Near(Route.Spot(route.At(99f)).x, 10f), "Macro: stays inside its ends");

        var flipped = new Route();
        flipped.Frames.Add(Frame(0f, 0f));
        flipped.Frames.Add(Frame(1f, 0f, -1f));
        check(Near(flipped.At(0.5f)[Route.Turns + 3], 1f), "Macro: hands turn the short way");

        Route other = Line("b", 5f, 5f + 10f);
        check(Route.Pick(new[] { route, other }, new Vector3(5.2f, 0f, 0f), 2f, out float at) == other && at == 0f, "Macro: a start beats the middle of another line");
        check(Route.Pick(new[] { route }, new Vector3(6.1f, 0f, 1f), 2f, out at) == route && Near(at, 0.6f), "Macro: joins in the middle");
        check(Route.Pick(new[] { route }, new Vector3(0f, 9f, 0f), 2f, out _) == null, "Macro: too far away does nothing");

        byte[] file = Bytes(route);
        Route back = Route.Read(new MemoryStream(file), "again");
        check(back.Zone == "city" && back.Frames.Count == 11 && Near(Route.Spot(back.At(0.3f)).x, 3f), "Macro: saving and loading keeps it");
        check(Refuses(file[..^7]) && Refuses(new byte[300]) && Refuses(Array.Empty<byte>()), "Macro: refuses broken files");
        route.Frames[4][Route.Head] = float.NaN;
        check(Refuses(Bytes(route)), "Macro: refuses broken numbers");
        route.Frames[4] = Frame(9f, 4f);
        check(Refuses(Bytes(route)), "Macro: refuses moments out of order");
    }
}
