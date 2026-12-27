using BlackFlowSpire.Abstract.Combat;
using BlackFlowSpire.Combat;
using BlackFlowSpire.Powers;
using BlackFlowSpire.Ui.Common;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Commands.Builders;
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
public sealed class MaterialAntagonist : BlackFlowSpireEnemyModel
{
    public override string SourceEnemyId => "enemy_1532_minima";
    public override EnemyRank Rank => EnemyRank.Boss;
    public override LocString Title => ModLocalization.CreateLocString("ENEMIES.MATERIAL_ANTAGONIST.name");
    public override int MinInitialHp => 145;
    public override int MaxInitialHp => MinInitialHp;
    public override bool HasDeathSfx => false;

    private bool _landed;

    public override Task AfterAddedToRoom() =>
        PowerCmd.Apply<FlightPower>(new ThrowingPlayerChoiceContext(), Creature, 1, Creature, null);

    public override decimal ModifyDamageAdditive(Creature? target, decimal amount, ValueProp props,
        Creature? dealer, CardModel? cardSource, MegaCrit.Sts2.Core.Entities.Cards.CardPlay? cardPlay) =>
        Creature.IsAlive && props.IsPoweredAttack() && dealer?.Side == Creature.Side &&
        dealer?.Monster is SwampSearchlight or AnvilDrone or FragmentDrone or FrostDrone or R11AssaultArmor or R11aAssaultArmor &&
        CombatState.Enemies.FirstOrDefault(c => c.IsAlive && c.Monster is MaterialAntagonist) == Creature ? 2 : 0;

    protected override MonsterMoveStateMachine GenerateMoveStateMachine()
    {
        var drones = SingleTargetAttack("DRONES_MOVE", () => 5, hits: 2,
            presentation: a => a.WithAttackerAnim("Attack", 32f / 30f).OnlyPlayAnimOnce());
        var blast = AllTargetAttack("BLAST_MOVE", 12, a => a.WithAttackerAnim("Attack", 32f / 30f));
        var crush = SingleTargetAttack("CRUSH_MOVE", () => 20);
        var brace = new MoveState("BRACE_MOVE", _ => CreatureCmd.GainBlock(Creature, 18, ValueProp.Unpowered, null),
            new DefendIntent());
        var check = new ConditionalBranchState("CHECK_FLIGHT");
        check.AddState(crush, () => _landed);
        check.AddState(drones, () => true);
        var afterDrones = new ConditionalBranchState("CHECK_BLAST");
        afterDrones.AddState(crush, () => _landed);
        afterDrones.AddState(blast, () => true);
        drones.FollowUpState = afterDrones;
        blast.FollowUpState = check;
        crush.FollowUpState = brace;
        brace.FollowUpState = crush;
        return new MonsterMoveStateMachine([drones, blast, crush, brace, check, afterDrones], drones);
    }

    public override async Task AfterCurrentHpChanged(Creature creature, decimal delta)
    {
        if (_landed || creature != Creature || !creature.IsAlive || delta >= 0 ||
            creature.CurrentHp * 2 > creature.MaxHp) return;
        _landed = true;
        await PowerCmd.Remove<FlightPower>(creature);
        (creature.GetCreatureNode()?.Visuals.Body as EnemyBody)?.SetForm("Ground_");
        if (!IsPerformingMove && NextMove.Id is "DRONES_MOVE" or "BLAST_MOVE" &&
            MoveStateMachine?.States["CRUSH_MOVE"] is MoveState crush)
            SetMoveImmediate(crush, forceTransition: true);
    }
}
