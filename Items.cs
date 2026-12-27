using System;
using Chud.Core;

namespace Chud.Menu;

internal abstract class Item
{
    public string Name;
    public string Tip;
    public string File;

    public string Id => File ?? Name;
}

internal sealed class Command : Item
{
    public Action Run;
}

internal sealed class Info : Item
{
    public Func<string> Text;
}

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
        Log.Try(Name, () => Changed?.Invoke(Index));
    }
}

internal abstract class Mod : Item
{
    public bool On;
    public bool DefaultOn;

    public bool Remembered = true;

    public bool Retry;

    public string Group;

    public Func<string> Blocked;

    public virtual void Enable() { }

    public virtual void Tick() { }

    public virtual void LateTick() { }

    public virtual void RigTick(VRRig rig) { }

    public virtual void Disable() { }
}

internal sealed class Toggle : Mod
{
    public Action<bool> Changed;

    public override void Enable() => Changed(true);

    public override void Disable() => Changed(false);
}
