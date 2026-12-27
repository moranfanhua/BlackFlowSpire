using BlackFlowSpire.Abstract.Combat;
using BlackFlowSpire.Ui.Common;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.MonsterMoves.Intents;
using MegaCrit.Sts2.Core.MonsterMoves.MonsterMoveStateMachine;
using MegaCrit.Sts2.Core.Nodes.Combat;
using MegaCrit.Sts2.Core.ValueProps;
using STS2RitsuLib.Interop.AutoRegistration;

namespace BlackFlowSpire.Enemies.Definitions;

[RegisterMonster]
public class AntiArmorInfantry : BlackFlowSpireEnemyModel
{
    public override string SourceEnemyId => "enemy_1143_merrpg";
    public override EnemyRank Rank => EnemyRank.Normal;
    public override LocString Title => ModLocalization.CreateLocString("ENEMIES.ANTI_ARMOR_INFANTRY.name");
    public override int MinInitialHp => 42;
    public override int MaxInitialHp => MinInitialHp;
    public override bool HasDeathSfx => false;

    public override float DeathAnimLengthOverride => 31f / 30f;
    protected virtual int GrenadeDamage => 14;
    protected virtual int MeleeDamage => 9;
    protected virtual bool IsLeader => false;

    protected override MonsterMoveStateMachine GenerateMoveStateMachine()
    {
        var grenade = new MoveState("GRENADE_MOVE", async _ =>
        {
            await DamageCmd.Attack(GrenadeDamage).FromMonster(this).WithAttackerAnim("Attack", 15f / 30f).Execute(null);
            if (Creature.IsAlive)
                (Creature.GetCreatureNode()?.Visuals.Body as EnemyBody)?.SetForm("Melee_");
        }, new SingleAttackIntent(GrenadeDamage));
        var melee = SingleTargetAttack("MELEE_MOVE", () => MeleeDamage,
            presentation: a => a.WithAttackerAnim("Attack", 12f / 30f));
        if (IsLeader)
        {
            var guard = new MoveState("GUARD_MOVE", _ => CreatureCmd.GainBlock(Creature, 12, ValueProp.Unpowered, null),
                new DefendIntent());
            grenade.FollowUpState = melee;
            melee.FollowUpState = guard;
            guard.FollowUpState = melee;
            return new MonsterMoveStateMachine([grenade, melee, guard], grenade);
        }

        var reload = new MoveState("RELOAD_MOVE", _ => Task.CompletedTask, new SleepIntent());
        grenade.FollowUpState = reload;
        reload.FollowUpState = melee;
        melee.FollowUpState = melee;
        return new MonsterMoveStateMachine([grenade, reload, melee], grenade);
    }
}
