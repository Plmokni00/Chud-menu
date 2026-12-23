using System;
using Chud.Core;

namespace Chud.Menu;

/// <summary>One row in the menu. The name is also its key in the save file, so names are unique.</summary>
internal abstract class Item
{
    public string Name;
    public string Tip;

    /// <summary>Other players or the game's servers can tell it is being used.</summary>
    public bool Noticeable;
}

/// <summary>Does something once.</summary>
internal sealed class Command : Item
{
    public Action Run;
}

/// <summary>A line of text with nothing to press.</summary>
internal sealed class Info : Item
{
    public Func<string> Text;
}

/// <summary>A setting with a fixed list of options, changed in place with the arrows.</summary>
internal sealed class Choice : Item
{
    public string[] Options;
    public int Default;
    public Action<int> Changed;

    public int Index { get; private set; }

    public string Value => Options[Index];

    public void Select(int index)
    {
        Index = (index % Options.Length + Options.Length) % Options.Length;
        // Runs while settings load too, where one failure must not lose the rest.
        Log.Try(Name, () => Changed?.Invoke(Index));
    }
}

/// <summary>Something that stays on until switched off.</summary>
internal abstract class Mod : Item
{
    public bool On;
    public bool DefaultOn;

    /// <summary>False for things that should not come back by themselves next session.</summary>
    public bool Remembered = true;

    /// <summary>Only one mod of a group can be on.</summary>
    public string Group;

    /// <summary>Returns why it cannot run right now, or null.</summary>
    public Func<string> Blocked;

    public virtual void Enable() { }

    public virtual void Tick() { }

    public virtual void LateTick() { }

    /// <summary>Runs right after the game has posed your gorilla, and not while another mod drives it.</summary>
    public virtual void RigTick(VRRig rig) { }

    public virtual void Disable() { }
}

/// <summary>A switch that needs no per-frame work.</summary>
internal sealed class Toggle : Mod
{
    public Action<bool> Changed;

    public override void Enable() => Changed(true);

    public override void Disable() => Changed(false);
}
