using BlackFlowSpire.Abstract.Combat;
using BlackFlowSpire.Combat;
using BlackFlowSpire.Ui.Common;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.MonsterMoves.Intents;
using MegaCrit.Sts2.Core.MonsterMoves.MonsterMoveStateMachine;
using MegaCrit.Sts2.Core.Nodes.Combat;
using MegaCrit.Sts2.Core.ValueProps;
using STS2RitsuLib.Interop.AutoRegistration;

namespace BlackFlowSpire.Enemies.Definitions;

[RegisterMonster]
public sealed class AshArtwork : BlackFlowSpireEnemyModel
{
    public override string SourceEnemyId => "enemy_10070_ftkbtt_2";
    public override EnemyRank Rank => EnemyRank.Elite;
    public override LocString Title => ModLocalization.CreateLocString("ENEMIES.ASH_ARTWORK.name");
    public override int MinInitialHp => 45;
    public override int MaxInitialHp => MinInitialHp;
    public override bool HasDeathSfx => false;

    private const string Hide = "HIDE_MOVE";
    private const string Shoot = "SHOOT_MOVE";
    private bool _revealed;

    protected override NCreatureVisuals TryCreateCreatureVisuals()
    {
        var visuals = base.TryCreateCreatureVisuals();
        if (!_revealed) visuals.GetNode<EnemyBody>("Visuals").SetForm("A_");
        return visuals;
    }

    protected override MonsterMoveStateMachine GenerateMoveStateMachine()
    {
        var hide = new MoveState(Hide, _ => Task.CompletedTask, new HideIntent());
        var shoot = new TargetedAttack(this, Shoot, () => 11, BlackFlowSpireEnemyTargetRule.RandomPlayer, 1,
            attack => attack.WithAttackerAnim("Attack", 16f / 30f), targetCount: 2)
        {
            BeforeSequence = () =>
            {
                Reveal();
                return Task.CompletedTask;
            }
        };
        hide.FollowUpState = shoot;
        shoot.FollowUpState = shoot;
        return new MonsterMoveStateMachine([hide, shoot], hide);
    }

    public override Task AfterDamageReceived(PlayerChoiceContext choiceContext, Creature target,
        DamageResult result, ValueProp props, Creature? dealer, CardModel? cardSource)
    {
        if (target != Creature || _revealed || !Creature.IsAlive || !props.IsPoweredAttack())
            return Task.CompletedTask;
        Reveal();
        // Preserve any already announced targets and never replace an arrival wait or stun.
        if (!IsPerformingMove && NextMove?.Id == Hide && MoveStateMachine?.States[Shoot] is MoveState shoot)
            SetMoveImmediate(shoot, forceTransition: true);
        return dealer is { IsAlive: true } && dealer.Side != Creature.Side
            ? PowerCmd.Apply<VulnerablePower>(choiceContext, dealer, 1, Creature, null)
            : Task.CompletedTask;
    }

    private void Reveal()
    {
        if (_revealed) return;
        _revealed = true;
        (Creature.GetCreatureNode()?.Visuals.Body as EnemyBody)?.SetForm("");
    }

    private sealed class HideIntent : SleepIntent
    {
        protected override LocString GetIntentDescription(IEnumerable<Creature> targets, Creature owner) =>
            ModLocalization.CreateLocString("ENEMIES.ASH_ARTWORK.hide");
    }
}
