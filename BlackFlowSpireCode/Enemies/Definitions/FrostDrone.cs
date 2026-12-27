using BlackFlowSpire.Abstract.Combat;
using BlackFlowSpire.Powers;
using BlackFlowSpire.Ui.Common;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.MonsterMoves.Intents;
using MegaCrit.Sts2.Core.MonsterMoves.MonsterMoveStateMachine;
using STS2RitsuLib.Interop.AutoRegistration;

namespace BlackFlowSpire.Enemies.Definitions;

[RegisterMonster]
public sealed class FrostDrone : BlackFlowSpireEnemyModel
{
    public override string SourceEnemyId => "enemy_1042_frostd";
    public override EnemyRank Rank => EnemyRank.Elite;
    public override LocString Title => ModLocalization.CreateLocString("ENEMIES.FROST_DRONE.name");
    public override int MinInitialHp => 27;
    public override int MaxInitialHp => MinInitialHp;
    public override bool HasDeathSfx => false;
    public override float DeathAnimLengthOverride => 1f;

    private const float Windup = 10f / 30f;

    public override Task AfterAddedToRoom() =>
        PowerCmd.Apply<FlightPower>(new ThrowingPlayerChoiceContext(), Creature, 1, Creature, null);

    protected override MonsterMoveStateMachine GenerateMoveStateMachine()
    {
        var chill = new MoveState("CHILL_MOVE", async targets =>
        {
            await CreatureCmd.TriggerAnim(Creature, "Move_Begin", Windup);
            await CreatureCmd.TriggerAnim(Creature, "Move_End", 0f);
            var players = targets.Where(c => c.IsPlayer && c.IsAlive && !c.HasPower<FrozenPower>())
                .OrderBy(c => c.CombatId).ToArray();
            await PowerCmd.Apply<ColdPower>(new ThrowingPlayerChoiceContext(), players, 1, Creature, null);
        }, new ChillIntent());
        var icicle = SingleTargetAttack("ICICLE_MOVE", () => 7, presentation: attack =>
            attack.WithAttackerAnim("Move_Begin", Windup)
                .AfterAttackerAnim(() => CreatureCmd.TriggerAnim(Creature, "Move_End", 0f)));
        chill.FollowUpState = icicle;
        icicle.FollowUpState = chill;
        return new MonsterMoveStateMachine([chill, icicle], chill);
    }

    private sealed class ChillIntent : DebuffIntent
    {
        protected override LocString GetIntentDescription(IEnumerable<Creature> targets, Creature owner) =>
            ModLocalization.CreateLocString("ENEMIES.FROST_DRONE.chill");
    }
}
