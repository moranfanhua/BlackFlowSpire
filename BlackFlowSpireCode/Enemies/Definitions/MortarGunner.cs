using BlackFlowSpire.Abstract.Combat;
using BlackFlowSpire.Ui.Common;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.MonsterMoves.MonsterMoveStateMachine;
using STS2RitsuLib.Interop.AutoRegistration;

namespace BlackFlowSpire.Enemies.Definitions;

[RegisterMonster]
public class MortarGunner : BlackFlowSpireDisguiseTarget
{

    public override string SourceEnemyId => "enemy_1024_mortar";
    public override EnemyRank Rank => EnemyRank.Normal;
    public override LocString Title => ModLocalization.CreateLocString("ENEMIES.MORTAR_GUNNER.name");
    public override int MinInitialHp => 38;
    public override int MaxInitialHp => MinInitialHp;
    public override bool HasDeathSfx => false;

    protected virtual int DirectDamage => 12;
    protected virtual int SplashDamage => 4;

    protected internal override MonsterMoveStateMachine BuildDisguiseMoves(BlackFlowSpireEnemyModel actor)
    {
        var shell = actor.AdjacentSplashAttack("MORTAR_SHELL_MOVE", () => DirectDamage, () => SplashDamage,
            attack => attack.WithAttackerAnim("Attack", 16f / 30f).WithHitFx("vfx/vfx_attack_blunt"));
        shell.FollowUpState = shell;
        return new MonsterMoveStateMachine([shell], shell);
    }
}
