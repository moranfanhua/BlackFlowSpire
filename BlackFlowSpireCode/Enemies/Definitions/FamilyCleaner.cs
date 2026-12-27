using BlackFlowSpire.Abstract.Combat;
using BlackFlowSpire.BattleGauges.Definitions;
using BlackFlowSpire.Ui.Common;
using Godot;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.MonsterMoves.Intents;
using MegaCrit.Sts2.Core.MonsterMoves.MonsterMoveStateMachine;
using MegaCrit.Sts2.Core.Nodes.Combat;
using STS2RitsuLib.Interop.AutoRegistration;

namespace BlackFlowSpire.Enemies.Definitions;

[RegisterMonster]
public sealed class FamilyCleaner : BlackFlowSpireEnemyModel, IBattleGaugeIntent
{
    public override string SourceEnemyId => "enemy_1283_sgkill";
    public override EnemyRank Rank => EnemyRank.Elite;
    public override LocString Title => ModLocalization.CreateLocString("ENEMIES.FAMILY_CLEANER.name");
    public override int MinInitialHp => 38;
    public override int MaxInitialHp => MinInitialHp;
    public override bool HasDeathSfx => false;

    private bool _hidden;

    string IBattleGaugeIntent.GaugeId => BloodDebtGauge.GaugeId;
    public override bool ShouldAllowHitting(Creature creature) => creature != Creature || !_hidden;
    public override bool ShouldAllowTargeting(Creature target) => target != Creature || !_hidden;

    protected override MonsterMoveStateMachine GenerateMoveStateMachine()
    {
        var hide = new MoveState("HIDE_MOVE", _ =>
        {
            SetHidden(true);
            return Task.CompletedTask;
        }, new BuffIntent());
        var stab = PursuitAttack("STAB_MOVE", () => 12, () => BloodDebtGauge.For(CombatState)?.Active == true ? 6 : 0,
            attack => EnemyVisuals.Attack(attack, FamilyVisuals.Directory, 12, "Stab", "Ambush"),
            afterSequence: () => SetHidden(false));
        hide.FollowUpState = stab;
        stab.FollowUpState = hide;
        return new MonsterMoveStateMachine([hide, stab], hide);
    }

    protected override NCreatureVisuals TryCreateCreatureVisuals()
    {
        var visuals = base.TryCreateCreatureVisuals();
        if (_hidden) SetOpacity(visuals);
        return visuals;
    }

    private void SetHidden(bool hidden)
    {
        _hidden = hidden;
        if (Creature.GetCreatureNode() is { } node) SetOpacity(node.Visuals);
    }

    private void SetOpacity(NCreatureVisuals visuals)
    {
        if (visuals.Body is EnemyBody body)
            body.Modulate = new Color(body.Modulate, _hidden ? 0.35f : 1f);
    }
}
