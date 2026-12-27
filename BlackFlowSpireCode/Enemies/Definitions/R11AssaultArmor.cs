using BlackFlowSpire.Abstract.Combat;
using BlackFlowSpire.Ui.Common;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.MonsterMoves.Intents;
using MegaCrit.Sts2.Core.MonsterMoves.MonsterMoveStateMachine;
using STS2RitsuLib.Interop.AutoRegistration;

namespace BlackFlowSpire.Enemies.Definitions;

[RegisterMonster]
public sealed class R11AssaultArmor : BlackFlowSpireDisguiseTarget
{
    private const int HeavyAttackRound = 3;
    private const int BarrageDamage = 12;
    private const int BreachDamage = 24;
    private const string BarrageId = "BARRAGE_MOVE";
    private const string BreachId = "BREACH_MOVE";

    public override string SourceEnemyId => "enemy_1256_lyacpa";
    public override EnemyRank Rank => EnemyRank.Elite;
    public override LocString Title => ModLocalization.CreateLocString("ENEMIES.R11_ASSAULT_ARMOR.name");
    public override int MinInitialHp => 100;
    public override int MaxInitialHp => MinInitialHp;
    public override bool HasDeathSfx => false;

    protected internal override MonsterMoveStateMachine BuildDisguiseMoves(BlackFlowSpireEnemyModel actor)
    {
        var barrage = new MoveState(BarrageId, _ => DamageCmd.Attack(BarrageDamage).FromMonster(actor)
            .WithAttackerAnim("Attack", 25f / 30f).WithHitFx("vfx/vfx_attack_blunt").Execute(null), new SingleAttackIntent(BarrageDamage));
        var breach = actor.SingleTargetAttack(BreachId, () => BreachDamage, presentation: attack =>
            attack.WithAttackerAnim("Attack_2", 25f / 30f).WithHitFx("vfx/vfx_attack_blunt"));
        return actor.ChangeAttackAtRound(barrage, breach, HeavyAttackRound);
    }

    protected internal override Task UpdateDisguiseMoves(BlackFlowSpireEnemyModel actor, ICombatState combat) =>
        actor.UpdateRoundAttack(combat, HeavyAttackRound, BarrageId, BreachId);
}
