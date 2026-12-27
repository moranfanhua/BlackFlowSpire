using BlackFlowSpire.Abstract.Combat;
using BlackFlowSpire.Combat;
using BlackFlowSpire.Powers;
using BlackFlowSpire.Ui.Common;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.MonsterMoves.Intents;
using MegaCrit.Sts2.Core.MonsterMoves.MonsterMoveStateMachine;
using MegaCrit.Sts2.Core.ValueProps;
using STS2RitsuLib.Interop.AutoRegistration;

namespace BlackFlowSpire.Enemies.Definitions;

[RegisterMonster]
public class BloodyChef : BlackFlowSpireEnemyModel
{
    public override string SourceEnemyId => "enemy_10048_prtsld";
    public override EnemyRank Rank => EnemyRank.Elite;
    public override LocString Title => ModLocalization.CreateLocString("ENEMIES.BLOODY_CHEF.name");
    public override int MinInitialHp => 92;
    public override int MaxInitialHp => MinInitialHp;
    public override bool HasDeathSfx => false;

    protected virtual int Shield => 14;
    protected virtual int Damage => 7;
    private uint? _cutTarget;

    protected override MonsterMoveStateMachine GenerateMoveStateMachine()
    {
        var guard = new MoveState("GUARD_MOVE", async _ =>
        {
            foreach (var ally in CombatState.Enemies.Where(c => c.IsHittable && c.Monster is not GoldBarTarget)
                         .OrderBy(c => c.CombatId).ToArray())
                await CreatureCmd.GainBlock(ally, Shield, ValueProp.Unpowered, null);
            foreach (var player in CombatState.PlayerCreatures.Where(c => c.IsAlive).OrderBy(c => c.CombatId))
                await PowerCmd.Apply<TauntedPower>(new ThrowingPlayerChoiceContext(), player, 1, Creature, null);
        }, new DefendIntent(), new DebuffIntent());
        var cut = SingleTargetAttack("CUT_MOVE", () => Damage, hits: 3,
            presentation: a => a.WithAttackerAnim("Attack", 26f / 30f));
        var broken = new TargetedAttack(this, "BROKEN_CUT_MOVE", () => Damage, BlackFlowSpireEnemyTargetRule.RandomPlayer,
            2, a => a.WithAttackerAnim("Attack", 26f / 30f), fixedTarget: () => _cutTarget);
        guard.FollowUpState = cut;
        cut.FollowUpState = broken.FollowUpState = guard;
        return new MonsterMoveStateMachine([guard, cut, broken], guard);
    }

    public override Task AfterBlockBroken(PlayerChoiceContext choiceContext, Creature target, Creature? breaker)
    {
        if (target != Creature || !Creature.IsAlive || IsPerformingMove || NextMove?.Id != "CUT_MOVE")
            return Task.CompletedTask;
        // Preserve the advertised victim when replacing the three-hit intent.
        _cutTarget = NextMove.Intents.OfType<ILockedIntent>().First().LockedTarget?.CombatId;
        SetMoveImmediate((MoveState)MoveStateMachine!.States["BROKEN_CUT_MOVE"], forceTransition: true);
        return Task.CompletedTask;
    }
}
