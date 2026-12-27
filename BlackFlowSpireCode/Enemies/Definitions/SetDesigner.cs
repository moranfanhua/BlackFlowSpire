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
public sealed class SetDesigner : BlackFlowSpireEnemyModel
{
    public override string SourceEnemyId => "enemy_10104_mjcbln_2";
    public override EnemyRank Rank => EnemyRank.Normal;
    public override LocString Title => ModLocalization.CreateLocString("ENEMIES.SET_DESIGNER.name");
    public override int MinInitialHp => 52;
    public override int MaxInitialHp => MinInitialHp;
    public override bool HasDeathSfx => false;

    private int _balloon;

    protected override MonsterMoveStateMachine GenerateMoveStateMachine()
    {
        var prepare = new MoveState("PREPARE_MOVE", _ => Task.CompletedTask, new BuffIntent());
        var inflate = new MoveState("INFLATE_MOVE", async _ =>
        {
            var before = Creature.Block;
            await CreatureCmd.GainBlock(Creature, 20, ValueProp.Unpowered, null);
            _balloon = Math.Max(0, Creature.Block - before);
            if (_balloon == 0) return;
            await PowerCmd.Apply<FlightPower>(new ThrowingPlayerChoiceContext(), Creature, 1, Creature, null);
            (Creature.GetCreatureNode()?.Visuals.Body as EnemyBody)?.SetForm("Air_");
        }, new DefendIntent());
        var blast = new MoveState("BLAST_MOVE", async _ =>
        {
            await DamageCmd.Attack(14).FromMonster(this).WithAttackerAnim("Attack", 0.5f).Execute(null);
            if (Creature.IsAlive) await Land();
        }, new SingleAttackIntent(14));
        prepare.FollowUpState = inflate;
        inflate.FollowUpState = blast;
        blast.FollowUpState = prepare;
        return new MonsterMoveStateMachine([prepare, inflate, blast], prepare);
    }

    private Task Land()
    {
        if (_balloon <= 0) return Task.CompletedTask;
        _balloon = 0;
        (Creature.GetCreatureNode()?.Visuals.Body as EnemyBody)?.SetForm("", "Down");
        return PowerCmd.Remove<FlightPower>(Creature);
    }

    // Natural expiry is not a burst. Keep the aerial attack animation for an uninterrupted blast.
    public override Task AfterSideTurnStart(CombatSide side, IReadOnlyList<Creature> participants, ICombatState combatState) =>
        side == CombatSide.Enemy && NextMove?.Id != "BLAST_MOVE" ? LandIfExpired() : Task.CompletedTask;

    public override Task AfterSideTurnEnd(PlayerChoiceContext choiceContext, CombatSide side, IEnumerable<Creature> participants) =>
        side == CombatSide.Enemy ? LandIfExpired() : Task.CompletedTask;

    private Task LandIfExpired() =>
        _balloon > 0 && Creature.IsAlive && Creature.Block == 0 ? Land() : Task.CompletedTask;

    // Direct block removal has no damage callback. A breaking hit invokes both hooks.
    public override Task AfterBlockBroken(PlayerChoiceContext choiceContext, Creature target, Creature? breaker) =>
        target == Creature ? Burst(choiceContext) : Task.CompletedTask;

    public override Task AfterDamageReceived(PlayerChoiceContext context, Creature target,
        DamageResult result, ValueProp props, Creature? dealer, CardModel? cardSource)
    {
        if (target != Creature || !Creature.IsAlive || _balloon <= 0) return Task.CompletedTask;
        if (result.BlockedDamage >= _balloon) return Burst(context);
        _balloon -= result.BlockedDamage;
        return Task.CompletedTask;
    }

    private async Task Burst(PlayerChoiceContext context)
    {
        if (_balloon <= 0 || !Creature.IsAlive) return;
        await Land();
        await CreatureCmd.Damage(context, Creature, 8, ValueProp.Unpowered | ValueProp.Unblockable, null, null);
    }
}
