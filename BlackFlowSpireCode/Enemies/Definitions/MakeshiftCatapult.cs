using BlackFlowSpire.Abstract.Combat;
using BlackFlowSpire.Combat;
using BlackFlowSpire.Ui.Common;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.MonsterMoves.Intents;
using MegaCrit.Sts2.Core.MonsterMoves.MonsterMoveStateMachine;
using STS2RitsuLib.Interop.AutoRegistration;

namespace BlackFlowSpire.Enemies.Definitions;

[RegisterMonster]
public sealed class MakeshiftCatapult : BlackFlowSpireDisguiseTarget
{
    public override string SourceEnemyId => "enemy_10162_mnctpt";
    public override EnemyRank Rank => EnemyRank.Elite;
    public override LocString Title => ModLocalization.CreateLocString("ENEMIES.MAKESHIFT_CATAPULT.name");
    public override int MinInitialHp => 64;
    public override int MaxInitialHp => MinInitialHp;
    public override bool HasDeathSfx => false;

    protected internal override MonsterMoveStateMachine BuildDisguiseMoves(BlackFlowSpireEnemyModel actor)
    {
        var rock = new TargetedAttack(actor, "ROCK_MOVE", () => 5, BlackFlowSpireEnemyTargetRule.RandomPlayer, 3,
            a => a.WithAttackerAnim("Attack", 0.45f).OnlyPlayAnimOnce(), splashDamage: () => 2);
        var reload = new MoveState("RELOAD_MOVE", _ => Task.CompletedTask, new BuffIntent());
        rock.FollowUpState = reload;
        reload.FollowUpState = rock;
        return new MonsterMoveStateMachine([rock, reload], rock);
    }
}
