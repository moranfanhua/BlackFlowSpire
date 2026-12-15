using BlackFlowSpire.Enemies;
using BlackFlowSpire.Ui.Common;
using Godot;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Nodes.Rooms;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.Localization;
using STS2RitsuLib.Interop.AutoRegistration;
using STS2RitsuLib.Scaffolding.Content;

namespace BlackFlowSpire.Powers;

[RegisterPower]
public sealed class HoundAttachmentPower : ModPowerTemplate
{
    private const string TrapScene = "res://BlackFlowSpire/Animations/Enemies/HoundProto/HoundTrap.tscn";
    private Node2D? _trap;
    private Node2D? _hit;
    private EnemyBody? _body;

    private HoundBlindPower? _blind;

    internal async Task Attach(PlayerChoiceContext context, Creature victim)
    {
        var previous = victim.GetPower<HoundBlindPower>()?.Amount ?? 0;
        var blind = await PowerCmd.Apply<HoundBlindPower>(context, victim, 1, Owner, null);
        if (blind != null && blind.Amount > previous) _blind = blind;
        AttachVisual(victim);
    }

    private void AttachVisual(Creature victim)
    {
        var room = NCombatRoom.Instance;
        if (room?.GetCreatureNode(Owner)?.Visuals is not { Body: EnemyBody body } visuals) return;
        var trap = ResourceLoader.Load<PackedScene>(TrapScene)?.Instantiate<Node2D>();
        if (trap == null) return;

        // The source trap stays at the caster's feet. Only the channel hit follows the victim.
        var hit = trap.GetNode<Node2D>("TrapLoopHit");
        trap.RemoveChild(hit);
        if (room.GetCreatureNode(victim)?.Visuals is { VfxSpawnPosition: { } anchor } targetVisuals)
        {
            hit.Name = $"HoundTrapHit_{Owner.CombatId}";
            hit.ZIndex = 1;
            Follow(targetVisuals, anchor, hit);
            _hit = hit;
        }
        else hit.Free();

        Follow(visuals, visuals, trap);
        _trap = trap;
        _body = body;
        body.Play("Skill_Loop");
        body.Hide();
    }

    // RitsuLib caches the first AnimationPlayer under Visuals for future creature cues.
    // Keep short-lived particle players outside that subtree, even for modded victims.
    private static void Follow(Node2D visuals, Node2D anchor, Node2D effect)
    {
        visuals.GetParent().AddChild(effect);
        effect.GlobalTransform = anchor.GlobalTransform;
        var link = new RemoteTransform2D();
        anchor.AddChild(link);
        link.RemotePath = link.GetPathTo(effect);
        effect.TreeExiting += () =>
        {
            if (GodotObject.IsInstanceValid(link)) link.QueueFree();
        };
    }

    public override async Task AfterRemoved(Creature oldOwner)
    {
        if (GodotObject.IsInstanceValid(_hit)) _hit!.QueueFree();
        if (GodotObject.IsInstanceValid(_trap)) _trap!.QueueFree();
        if (GodotObject.IsInstanceValid(_body))
        {
            _body!.Show();
            if (oldOwner.IsAlive) _body.Play("Skill_End");
        }
        _hit = _trap = null;
        _body = null;
        if (_blind is { } blind && blind.Owner.GetPower<HoundBlindPower>() == blind)
            await PowerCmd.Decrement(blind);
        _blind = null;
    }

    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.Counter;
    public override string CustomIconPath => "res://BlackFlowSpire/Images/Collectibles/rogue_6_relic_fight_30.png";
    public override string CustomBigIconPath => CustomIconPath;
    public override LocString Title => BlackFlowSpireLocalization.CreateLocString("POWERS.HOUND_ATTACHMENT.title");
    public override LocString Description => BlackFlowSpireLocalization.CreateLocString("POWERS.HOUND_ATTACHMENT.description");
}
