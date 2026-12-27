using BlackFlowSpire.Abstract.Combat;
using BlackFlowSpire.Combat;
using BlackFlowSpire.Ui.Common;
using Godot;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Commands.Builders;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.MonsterMoves.Intents;
using MegaCrit.Sts2.Core.MonsterMoves.MonsterMoveStateMachine;
using MegaCrit.Sts2.Core.Nodes.Combat;
using MegaCrit.Sts2.Core.ValueProps;
using STS2RitsuLib.Interop.AutoRegistration;

namespace BlackFlowSpire.Enemies.Definitions;

[RegisterMonster]
public sealed class WanderingDeadwood : BlackFlowSpireEnemyModel
{
    public override string SourceEnemyId => "enemy_10064_ftyzss_2";
    public override EnemyRank Rank => EnemyRank.Normal;
    public override LocString Title => ModLocalization.CreateLocString("ENEMIES.WANDERING_DEADWOOD.name");
    public override int MinInitialHp => 44;
    public override int MaxInitialHp => MinInitialHp;
    public override bool HasDeathSfx => false;

    private bool _revealed;

    protected override NCreatureVisuals TryCreateCreatureVisuals()
    {
        var visuals = base.TryCreateCreatureVisuals();
        // NCreatureVisuals populates Body only after entering the scene tree.
        if (!_revealed)
        {
            var body = visuals.GetNode<EnemyBody>("Visuals");
            body.Modulate = new Color(body.Modulate, 0.35f);
        }
        return visuals;
    }

    protected override MonsterMoveStateMachine GenerateMoveStateMachine()
    {
        var wait = new MoveState("HIDE_MOVE", _ => Task.CompletedTask, new HideIntent());
        var swing = new TargetedAttack(this, "SWING_MOVE", () => 12, BlackFlowSpireEnemyTargetRule.RandomPlayer,
            1, attack => attack.WithAttackerAnim("Attack", 17f / 30f))
        {
            BeforeSequence = () => Reveal(attacked: false)
        };
        wait.FollowUpState = swing;
        swing.FollowUpState = swing;
        return new MonsterMoveStateMachine([wait, swing], wait);
    }

    // Resolve after the entire attack, so the new block cannot absorb its later hits.
    public override Task AfterAttack(PlayerChoiceContext choiceContext, AttackCommand command) =>
        !_revealed && command.Results.SelectMany(hit => hit).Any(r => r.Receiver == Creature)
            ? Reveal(attacked: true) : Task.CompletedTask;

    private async Task Reveal(bool attacked)
    {
        if (_revealed || !Creature.IsAlive) return;
        _revealed = true;
        if (Creature.GetCreatureNode()?.Visuals.Body is EnemyBody body)
            body.Modulate = new Color(body.Modulate, 1f);
        await CreatureCmd.TriggerAnim(Creature, "Skill", 34f / 30f);
        if (attacked) await CreatureCmd.GainBlock(Creature, 12, ValueProp.Unpowered, null);
    }

    private sealed class HideIntent : SleepIntent
    {
        protected override LocString GetIntentDescription(IEnumerable<Creature> targets, Creature owner) =>
            owner.Monster is WanderingDeadwood { _revealed: true }
                ? base.GetIntentDescription(targets, owner)
                : ModLocalization.CreateLocString("ENEMIES.WANDERING_DEADWOOD.hide");
    }
}
