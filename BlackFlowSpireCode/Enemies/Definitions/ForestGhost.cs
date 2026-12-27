using BlackFlowSpire.Abstract.Combat;
using BlackFlowSpire.Combat;
using BlackFlowSpire.Ui.Common;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.MonsterMoves.Intents;
using MegaCrit.Sts2.Core.MonsterMoves.MonsterMoveStateMachine;
using STS2RitsuLib.Interop.AutoRegistration;

namespace BlackFlowSpire.Enemies.Definitions;

[RegisterMonster]
public sealed class ForestGhost : BlackFlowSpireDisguiseTarget
{
    public override string SourceEnemyId => "enemy_1008_ghost";
    public override EnemyRank Rank => EnemyRank.Normal;
    public override LocString Title => ModLocalization.CreateLocString("ENEMIES.FOREST_GHOST.name");
    public override int MinInitialHp => 22;
    public override int MaxInitialHp => MinInitialHp;
    public override bool HasDeathSfx => false;

    public override float DeathAnimLengthOverride => 29f / 30f;

    protected internal override MonsterMoveStateMachine BuildDisguiseMoves(BlackFlowSpireEnemyModel actor)
    {
        var pass = new MoveState("PASS_MOVE", _ => Breakthrough.Advance(actor), new SleepIntent());
        var warning = Breakthrough.Warning(actor);
        var escape = Breakthrough.Exit(actor);
        pass.FollowUpState = warning;
        warning.FollowUpState = escape;
        return new MonsterMoveStateMachine([pass, warning, escape], pass);
    }
}
