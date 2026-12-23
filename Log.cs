using System;
using BepInEx.Logging;

namespace Chud.Core;

internal static class Log
{
    public static ManualLogSource Source;

    public static void Info(string message) => Source?.LogInfo(message);

    public static void Error(string message, Exception ex) => Source?.LogError(message + ": " + ex);

    /// <summary>Runs a step that must never take the rest of the frame down with it.</summary>
    public static bool Try(string what, Action step)
    {
        try { step?.Invoke(); return true; }
        catch (Exception ex) { Error(what, ex); return false; }
    }
}
