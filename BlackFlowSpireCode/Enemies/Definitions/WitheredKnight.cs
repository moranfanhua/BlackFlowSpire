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
public sealed class WitheredKnight : TwinKnight
{
    public override string SourceEnemyId => "enemy_1513_dekght_2";
    public override EnemyRank Rank => EnemyRank.Boss;
    public override LocString Title => ModLocalization.CreateLocString("ENEMIES.WITHERED_KNIGHT.name");
    public override int MinInitialHp => 110;
    public override int MaxInitialHp => MinInitialHp;
    public override bool HasDeathSfx => false;

    public override float DeathAnimLengthOverride => 2f;

    protected internal override MonsterMoveStateMachine BuildDisguiseMoves(BlackFlowSpireEnemyModel actor)
    {
        var shot = actor.MultiTargetAttack("SHOT_MOVE", () => 10, 2, a => a.WithAttackerAnim("Attack", 1f));
        Creature[] marked = [];
        var mark = new MoveState("MARK_MOVE", targets =>
        {
            marked = targets.Where(c => c.IsAlive).OrderBy(c => c.CombatId).Take(3).ToArray();
            return Task.CompletedTask;
        }, new MarkIntent());
        var explode = new MoveState("EXPLODE_MOVE", async _ =>
        {
            var victims = marked.Where(c => c.IsHittable && c.CombatState == actor.Creature.CombatState).ToArray();
            if (victims.Length > 0)
            {
                var attack = DamageCmd.Attack(16).FromMonster(actor).WithAttackerAnim("Skill", 1f);
                BlackFlowSpireAttackTargetsPatch.LockedGroups.Set(attack, victims);
                await attack.Execute(null);
            }
            marked = [];
        }, new SingleAttackIntent(16));
        shot.FollowUpState = mark;
        mark.FollowUpState = explode;
        explode.FollowUpState = shot;
        return new MonsterMoveStateMachine([shot, mark, explode], shot);
    }

    private sealed class MarkIntent : DebuffIntent
    {
        protected override LocString GetIntentDescription(IEnumerable<Creature> targets, Creature owner) =>
            ModLocalization.CreateLocString("ENEMIES.WITHERED_KNIGHT.mark");
    }
}
