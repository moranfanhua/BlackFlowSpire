using BlackFlowSpire.Abstract.Combat;
using BlackFlowSpire.Combat;
using BlackFlowSpire.Powers;
using BlackFlowSpire.Ui.Common;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Commands.Builders;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.MonsterMoves.Intents;
using MegaCrit.Sts2.Core.MonsterMoves.MonsterMoveStateMachine;
using STS2RitsuLib.Interop.AutoRegistration;

namespace BlackFlowSpire.Enemies.Definitions;

[RegisterMonster]
public sealed class Earthshaker : BlackFlowSpireEnemyModel
{
    public override string SourceEnemyId => "enemy_2136_shcolo";
    public override EnemyRank Rank => EnemyRank.Elite;
    public override LocString Title => ModLocalization.CreateLocString("ENEMIES.EARTHSHAKER.name");
    public override int MinInitialHp => 90;
    public override int MaxInitialHp => MinInitialHp;
    public override bool HasDeathSfx => false;
    public override float DeathAnimLengthOverride => 75f / 30f;

    public override Task AfterAddedToRoom() =>
        PowerCmd.Apply<CollapsePower>(new ThrowingPlayerChoiceContext(), Creature, 1, Creature, null);

    protected override MonsterMoveStateMachine GenerateMoveStateMachine()
    {
        static void Slam(AttackCommand command) => command.WithAttackerAnim("Attack", 74f / 30f);
        MoveState Shockwave(string id, int damage) => new(id, _ =>
        {
            var attack = DamageCmd.Attack(damage).FromMonster(this);
            Slam(attack);
            var targets = CombatState.Creatures.Where(c => c != Creature && c.IsAlive)
                .OrderBy(c => c.CombatId).ToArray();
            BlackFlowSpireAttackTargetsPatch.LockedGroups.Set(attack, targets);
            return attack.Execute(null);
        }, new SingleAttackIntent(damage));

        var step = Shockwave("STEP_MOVE", 8);
        var hit = SingleTargetAttack("HEAVY_MOVE", () => 12, presentation: Slam);
        var quake = Shockwave("QUAKE_MOVE", 16);
        step.FollowUpState = hit;
        hit.FollowUpState = quake;
        quake.FollowUpState = step;
        return new MonsterMoveStateMachine([step, hit, quake], step);
    }
}
