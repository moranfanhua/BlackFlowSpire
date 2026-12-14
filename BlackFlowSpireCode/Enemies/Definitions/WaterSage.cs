using BlackFlowSpire.Combat;
using BlackFlowSpire.Ui;
using Godot;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Commands.Builders;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.MonsterMoves.Intents;
using MegaCrit.Sts2.Core.MonsterMoves.MonsterMoveStateMachine;
using MegaCrit.Sts2.Core.ValueProps;
using STS2RitsuLib.Interop.AutoRegistration;

namespace BlackFlowSpire.Enemies.Definitions;

[RegisterMonster]
public sealed class WaterSage : BlackFlowSpireEnemyModel
{
    private const string Effects = "res://BlackFlowSpire/Animations/Enemies/WaterSage/";
    private int _bufferRound = -1;

    public override string SourceEnemyId => "enemy_2134_shrshep";
    public override LocString Title => BlackFlowSpireLocalization.CreateLocString("ENEMIES.WATER_SAGE.name");
    public override int MinInitialHp => 42;
    public override int MaxInitialHp => MinInitialHp;
    public override bool HasDeathSfx => false;

    protected override MonsterMoveStateMachine GenerateMoveStateMachine()
    {
        var bolt = SingleTargetAttack("WATER_BOLT_MOVE", () => 7, presentation: AnimateWater);
        var prayer = new MoveState("PRAYER_MOVE", _ => CreatureCmd.GainBlock(Creature, 8, ValueProp.Unpowered, null),
            new DefendIntent());
        var surge = new MoveState("SURGE_MOVE", _ =>
        {
            var attack = DamageCmd.Attack(9).FromMonster(this);
            AnimateWater(attack);
            return attack.Execute(null);
        }, new SingleAttackIntent(9));
        bolt.FollowUpState = prayer;
        prayer.FollowUpState = surge;
        surge.FollowUpState = bolt;
        return new MonsterMoveStateMachine([bolt, prayer, surge], bolt);
    }

    public override async Task AfterAttack(PlayerChoiceContext choiceContext, AttackCommand command)
    {
        var results = command.Results.SelectMany(hit => hit);
        if (command.Attacker == Creature && IsPerformingMove)
        {
            foreach (var victim in results.Where(r => r.UnblockedDamage > 0).Select(r => r.Receiver).Distinct())
                await BlackFlowSpireElementalInjuryPower.Inflict<RampageInjuryPower>(choiceContext, victim, 350, Creature);
            return;
        }

        // Resolve the whole attack first. Blocked hits still count, non-attack damage does not.
        if (!Creature.IsAlive || _bufferRound == CombatState.RoundNumber || !results.Any(r => r.Receiver == Creature))
            return;
        _bufferRound = CombatState.RoundNumber;
        await PowerCmd.Apply<BufferPower>(choiceContext, Creature, 1, Creature, null);
    }

    private void AnimateWater(AttackCommand attack)
    {
        attack.WithAttackerAnim("Attack", 12f / 30f).AfterAttackerAnim(async () =>
        {
            if (Creature.GetCreatureNode() is not { } caster || Creature.GetVfxContainer() is not { } layer) return;
            var origin = layer.GetGlobalTransform().AffineInverse() * caster.Visuals.GlobalPosition;
            layer.AddChild(CreateEffect("Cast", origin));
            var start = origin + new Vector2(-70, -108);
            IEnumerable<Creature> targets = attack.SingleTarget is { } victim ? [victim] : CombatState.PlayerCreatures;
            foreach (var target in targets)
            {
                if (!target.IsHittable || target.GetCreatureNode() is not { } node) continue;
                var end = layer.GetGlobalTransform().AffineInverse() * node.VfxSpawnPosition;
                var drop = new Sprite2D
                {
                    Texture = GD.Load<Texture2D>(Effects + "char_gdglow_summer_09.png"),
                    Hframes = 2, Vframes = 2, Position = start, Rotation = (end - start).Angle(),
                    Modulate = new Color(0.62f, 0.88f, 1f)
                };
                layer.AddChild(drop);
                var tween = drop.CreateTween();
                tween.TweenProperty(drop, "position", end, 0.22);
                tween.TweenCallback(Callable.From(drop.QueueFree));
            }
            await Cmd.CustomScaledWait(0.22f, 0.22f);
        }).WithHitVfxNode(target =>
        {
            if (target.GetCreatureNode() is not { } node || target.GetVfxContainer() is not { } layer) return null;
            return CreateEffect("Impact", layer.GetGlobalTransform().AffineInverse() * node.VfxSpawnPosition);
        });
    }

    private static Node2D CreateEffect(string name, Vector2 position)
    {
        var effect = GD.Load<PackedScene>(Effects + name + ".tscn").Instantiate<Node2D>();
        effect.Position = position;
        effect.Ready += () =>
        {
            var tween = effect.CreateTween();
            tween.TweenInterval(1.1);
            tween.TweenCallback(Callable.From(effect.QueueFree));
        };
        return effect;
    }
}
