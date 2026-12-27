using BlackFlowSpire.Abstract.Combat;
using BlackFlowSpire.Ui.Common;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.MonsterMoves.Intents;
using MegaCrit.Sts2.Core.MonsterMoves.MonsterMoveStateMachine;
using MegaCrit.Sts2.Core.ValueProps;
using STS2RitsuLib.Interop.AutoRegistration;

namespace BlackFlowSpire.Enemies.Definitions;

[RegisterMonster]
public sealed class TreeShield : BlackFlowSpireEnemyModel
{
    public override string SourceEnemyId => "enemy_10069_ftlsj";
    public override EnemyRank Rank => EnemyRank.Elite;
    public override LocString Title => ModLocalization.CreateLocString("ENEMIES.TREE_SHIELD.name");
    public override int MinInitialHp => 30;
    public override int MaxInitialHp => MinInitialHp;
    public override bool HasDeathSfx => false;

    private bool _enraged;
    internal override bool RetreatWhenAlone => !_enraged;

    protected override MonsterMoveStateMachine GenerateMoveStateMachine()
    {
        var protect = new MoveState("PROTECT_MOVE", async _ =>
        {
            foreach (var ally in CombatState.Enemies.OrderBy(c => c.CombatId).ToArray())
                if (ally != Creature && ally.IsAlive)
                    await CreatureCmd.GainBlock(ally, 6, ValueProp.Unpowered, null);
        }, new ProtectIntent());
        var strike = SingleTargetAttack("ENRAGED_MOVE", () => 9,
            presentation: cmd => cmd.WithAttackerAnim("Attack", 17f / 30f));
        protect.FollowUpState = protect;
        strike.FollowUpState = strike;
        return new MonsterMoveStateMachine([protect, strike], protect);
    }

    public override Task AfterCurrentHpChanged(Creature creature, decimal delta)
    {
        if (creature == Creature && !_enraged && Creature.IsAlive && delta < 0 &&
            MoveStateMachine?.States["ENRAGED_MOVE"] is MoveState strike)
        {
            _enraged = true;
            SetMoveImmediate(strike, forceTransition: true);
        }
        return Task.CompletedTask;
    }

    private sealed class ProtectIntent : DefendIntent
    {
        protected override LocString GetIntentDescription(IEnumerable<Creature> targets, Creature owner) =>
            ModLocalization.CreateLocString("ENEMIES.TREE_SHIELD.protect");
    }
}
