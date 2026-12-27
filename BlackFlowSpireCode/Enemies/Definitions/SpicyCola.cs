using BlackFlowSpire.Abstract.Combat;
using BlackFlowSpire.Combat;
using BlackFlowSpire.Powers;
using BlackFlowSpire.Ui.Common;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.MonsterMoves.Intents;
using MegaCrit.Sts2.Core.MonsterMoves.MonsterMoveStateMachine;
using MegaCrit.Sts2.Core.ValueProps;
using STS2RitsuLib.Interop.AutoRegistration;

namespace BlackFlowSpire.Enemies.Definitions;

[RegisterMonster]
public sealed class SpicyCola : BlackFlowSpireEnemyModel
{
    public override string SourceEnemyId => "enemy_10146_nscola_2";
    public override EnemyRank Rank => EnemyRank.Normal;
    public override LocString Title => ModLocalization.CreateLocString("ENEMIES.SPICY_COLA.name");
    public override int MinInitialHp => 28;
    public override int MaxInitialHp => MinInitialHp;
    public override bool HasDeathSfx => false;

    public override Task AfterAddedToRoom() =>
        PowerCmd.Apply<FlightPower>(new ThrowingPlayerChoiceContext(), Creature, 1, Creature, null);

    public override float DeathAnimLengthOverride => 25f / 30f;

    protected override MonsterMoveStateMachine GenerateMoveStateMachine()
    {
        var spray = new TargetedAttack(this, "SPRAY_MOVE", () => 6, BlackFlowSpireEnemyTargetRule.RandomPlayer, 1,
            a => a.WithAttackerAnim("Attack", 17f / 30f), afterSequence: Accelerate,
            additionalIntents: [new BuffIntent()]);
        spray.FollowUpState = spray;
        return new MonsterMoveStateMachine([spray], spray);
    }

    private async Task Accelerate()
    {
        if (!Creature.IsAlive) return;
        var context = new ThrowingPlayerChoiceContext();
        await CreatureCmd.Damage(context, Creature, 6, ValueProp.Unpowered | ValueProp.Unblockable, null, null);
        if (Creature.IsAlive) await PowerCmd.Apply<StrengthPower>(context, Creature, 3, Creature, null);
    }
}
