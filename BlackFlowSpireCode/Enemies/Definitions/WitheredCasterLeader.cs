using BlackFlowSpire.Abstract.Combat;
using BlackFlowSpire.Ui.Common;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.MonsterMoves.Intents;
using MegaCrit.Sts2.Core.MonsterMoves.MonsterMoveStateMachine;
using MegaCrit.Sts2.Core.Nodes.Combat;
using STS2RitsuLib.Interop.AutoRegistration;

namespace BlackFlowSpire.Enemies.Definitions;

[RegisterMonster]
public sealed class WitheredCasterLeader : BlackFlowSpireEnemyModel
{
    public override string SourceEnemyId => "enemy_1268_nhnrs_2";
    public override EnemyRank Rank => EnemyRank.Normal;
    public override LocString Title => ModLocalization.CreateLocString("ENEMIES.WITHERED_CASTER_LEADER.name");
    public override int MinInitialHp => 48;
    public override int MaxInitialHp => MinInitialHp;
    public override bool HasDeathSfx => false;

    protected override MonsterMoveStateMachine GenerateMoveStateMachine()
    {
        var heal = new MoveState("NOURISH_MOVE", async _ =>
        {
            var body = Creature.GetCreatureNode()?.Visuals.Body as EnemyBody;
            body?.SetForm("Skill_", "Skill_Begin");
            await Cmd.CustomScaledWait(0.4f, 25f / 30f);
            body?.SetForm("", "Skill_End");

            var allies = CombatState.Enemies.Where(c => c.IsAlive && c != Creature)
                .OrderBy(c => c.CurrentHp).ThenBy(c => c.CombatId).ToArray();
            var branch = allies.FirstOrDefault(c => c.Monster is BlackFlowSpireEnemyModel
                { SourceEnemyId: "trap_086_larva" });
            var target = branch ?? allies.FirstOrDefault(c => c.CurrentHp < c.MaxHp) ?? Creature;
            await CreatureCmd.Heal(target, branch == null ? 6 : 10);
        }, new HealIntent());
        var bolt = SingleTargetAttack("BOLT_MOVE", () => 11, presentation: a => a.WithAttackerAnim("Attack", 16f / 30f));
        heal.FollowUpState = bolt;
        bolt.FollowUpState = heal;
        return new MonsterMoveStateMachine([heal, bolt], heal);
    }
}
