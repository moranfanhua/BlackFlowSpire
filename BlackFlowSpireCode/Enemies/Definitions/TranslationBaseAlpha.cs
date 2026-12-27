using BlackFlowSpire.Abstract.Combat;
using BlackFlowSpire.Ui.Common;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.MonsterMoves.Intents;
using MegaCrit.Sts2.Core.MonsterMoves.MonsterMoveStateMachine;
using MegaCrit.Sts2.Core.Nodes.Combat;
using MegaCrit.Sts2.Core.ValueProps;
using STS2RitsuLib.Interop.AutoRegistration;

namespace BlackFlowSpire.Enemies.Definitions;

[RegisterMonster]
public sealed class TranslationBaseAlpha : BlackFlowSpireEnemyModel
{
    public override string SourceEnemyId => "enemy_10081_mpplai";
    public override EnemyRank Rank => EnemyRank.Elite;
    public override LocString Title => ModLocalization.CreateLocString("ENEMIES.TRANSLATION_BASE_ALPHA.name");
    public override int MinInitialHp => 36;
    public override int MaxInitialHp => MinInitialHp;
    public override bool HasDeathSfx => false;

    private const string Flurry = "FLURRY_MOVE";
    private const string Pulse = "PULSE_MOVE";
    private const int Threshold = 4;
    private int _attacks;
    private int _otherHits;
    private string? _form;

    public override float DeathAnimLengthOverride => _form == null ? 2f : 1f;

    protected override NCreatureVisuals TryCreateCreatureVisuals()
    {
        var visuals = base.TryCreateCreatureVisuals();
        if (_form != null && visuals.Body is EnemyBody body) body.SetForm(_form + "_");
        return visuals;
    }

    protected override MonsterMoveStateMachine GenerateMoveStateMachine()
    {
        var first = new MoveState("OBSERVE_MOVE", _ => Task.CompletedTask, new SleepIntent());
        var second = new MoveState("WATCH_MOVE", _ => Task.CompletedTask, new SleepIntent());
        var stabilize = new MoveState("STABILIZE_MOVE", _ =>
        {
            Transform("C");
            return CreatureCmd.GainBlock(Creature, 10, ValueProp.Unpowered, null);
        }, new DefendIntent());
        var ram = SingleTargetAttack("RAM_MOVE", () => 9,
            presentation: attack => attack.WithAttackerAnim("Move", 12f / 30f));
        var flurry = SingleTargetAttack(Flurry, () => 4, hits: 2,
            presentation: attack => attack.WithAttackerAnim("Attack", 20f / 30f));
        var pulse = AllTargetAttack(Pulse, 7, attack => attack.WithAttackerAnim("Attack", 20f / 30f));
        first.FollowUpState = second;
        second.FollowUpState = stabilize;
        stabilize.FollowUpState = ram.FollowUpState = ram;
        flurry.FollowUpState = flurry;
        pulse.FollowUpState = pulse;
        return new MonsterMoveStateMachine([first, second, stabilize, ram, flurry, pulse], first);
    }

    public override Task AfterDamageReceived(PlayerChoiceContext choiceContext, Creature target, DamageResult result,
        ValueProp props, Creature? dealer, CardModel? cardSource)
    {
        if (target != Creature || _form != null || !Creature.IsAlive || result.UnblockedDamage <= 0)
            return Task.CompletedTask;

        bool attack = props.IsPoweredAttack();
        int count = attack ? ++_attacks : ++_otherHits;
        if (count == Threshold && MoveStateMachine?.States[attack ? Flurry : Pulse] is MoveState move)
        {
            Transform(attack ? "B" : "D");
            SetMoveImmediate(move, forceTransition: true);
        }
        return Task.CompletedTask;
    }

    private void Transform(string form)
    {
        _form = form;
        (Creature.GetCreatureNode()?.Visuals.Body as EnemyBody)?.SetForm(form + "_", "A_Die_" + form);
    }
}
