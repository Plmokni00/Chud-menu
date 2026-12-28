using System;
using System.Collections.Generic;
using System.Linq;
using Chud.Core;
using Chud.Menu;
using Chud.UI;
using GorillaNetworking;
using GorillaTag.Cosmetics;
using HarmonyLib;
using UnityEngine;

namespace Chud.Mods;

internal sealed class ProjectileSpammer : Mod
{
    public static float Delay = 0.25f;

    private readonly Dropper left = new(Controls.Left), right = new(Controls.Right);
    private readonly List<int> held = new();
    private readonly List<ThrowableHoldableCosmetic> thrown = new();
    private float nextLook;

    public ProjectileSpammer() { Name = "Projectile Spammer"; Tip = "Hold grip to drop projectiles from your cosmetics"; }

    public override void Enable() => nextLook = 0f;

    public override void Tick()
    {
        if ((Controls.Left.Grip || Controls.Right.Grip) && Time.time >= nextLook) Look();
        left.Tick(held, thrown);
        right.Tick(held, thrown);
    }

    public override void Disable()
    {
        left.Drop();
        right.Drop();
    }

    private void Look()
    {
        nextLook = Time.time + 1f;
        held.Clear();
        thrown.Clear();
        if (Cosmetics.Loaded == null) return;
        foreach (CosmeticsController.CosmeticItem item in Game.Me.mergedSet.items)
        {
            if (item.isNullItem || !Game.Me.cosmeticsObjectRegistry.TryGetLoaded(item.displayName, out CosmeticItemInstance worn)) continue;
            foreach (GameObject part in worn.objects.Concat(worn.leftObjects).Concat(worn.rightObjects).Concat(worn.holdableObjects))
            {
                if (part == null) continue;
                held.AddRange(part.GetComponentsInChildren<SnowballThrowable>(true).SelectMany(t => t.matDataIndexes.Take(1)));
                held.AddRange(part.GetComponentsInChildren<SnowballGrabZone>(true).Select(zone => zone.materialIndex));
                held.AddRange(part.GetComponentsInChildren<BackpackGrabbableCosmetic>(true).Select(bag => bag.materialIndex));
                thrown.AddRange(part.GetComponentsInChildren<ThrowableHoldableCosmetic>());
            }
        }

        List<int> kinds = held.Distinct().ToList();
        held.Clear();
        held.AddRange(kinds);
        if (held.Count + thrown.Count > 0) return;
        nextLook = Time.time + 5f;
        Toasts.Show("No projectiles", "Put on a cosmetic that has one", Tone.Warn);
    }

    private sealed class Dropper
    {
        private static readonly Action<ThrowableHoldableCosmetic, Vector3, Quaternion, Vector3, VRRig> Launch =
            AccessTools.MethodDelegate<Action<ThrowableHoldableCosmetic, Vector3, Quaternion, Vector3, VRRig>>(AccessTools.Method(typeof(ThrowableHoldableCosmetic), "OnThrowLocal"));
        private static readonly AccessTools.FieldRef<ThrowableHoldableCosmetic, RubberDuckEvents> Events =
            AccessTools.FieldRefAccess<ThrowableHoldableCosmetic, RubberDuckEvents>("_events");

        private readonly Hand hand;
        private SnowballThrowable inHand;
        private float next;
        private int turn;

        public Dropper(Hand hand) => this.hand = hand;

        public void Tick(List<int> held, List<ThrowableHoldableCosmetic> thrown)
        {
            if (!hand.Grip)
            {
                Drop();
                return;
            }

            if (Time.time < next) return;
            next = Time.time + Delay;
            Drop();
            int kinds = held.Count + thrown.Count;
            if (kinds == 0) return;
            int kind = turn++ % kinds;
            if (kind < held.Count) Make(held[kind]);
            else Throw(thrown[kind - held.Count]);
        }

        public void Drop()
        {
            if (inHand != null && inHand.gameObject.activeSelf) inHand.DropItemCleanup();
            inHand = null;
        }

        private void Make(int kind)
        {
            EquipmentInteractor hands = EquipmentInteractor.instance;
            if ((hand.IsLeft ? hands.leftHandHeldEquipment : hands.rightHandHeldEquipment) != null) return;
            SnowballMaker maker = hand.IsLeft ? SnowballMaker.leftHandInstance : SnowballMaker.rightHandInstance;
            if (maker != null) maker.TryCreateSnowball(kind, out inHand);
        }

        private void Throw(ThrowableHoldableCosmetic item)
        {
            if (item == null || !item.isActiveAndEnabled) return;
            Vector3 at = hand.Palm.position, speed = Game.Player.GetInteractPointVelocityTracker(hand.IsLeft).GetAverageVelocity(true);
            Quaternion turned = hand.Palm.rotation;
            if (Game.InRoom) Events(item)?.Activate?.RaiseOthers(at, turned, speed, Game.Scale);
            Launch(item, at, turned, speed, Game.Me);
        }
    }
}
