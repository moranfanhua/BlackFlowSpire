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
public sealed class OmenFin : BlackFlowSpireEnemyModel
{
    public override string SourceEnemyId => "enemy_10045_parrot_2";
    public override EnemyRank Rank => EnemyRank.Normal;
    public override LocString Title => ModLocalization.CreateLocString("ENEMIES.OMEN_FIN.name");
    public override int MinInitialHp => 45;
    public override int MaxInitialHp => MinInitialHp;
    public override bool HasDeathSfx => false;

    private bool _provoked;
    public override Task AfterAddedToRoom() =>
        PowerCmd.Apply<FlightPower>(new ThrowingPlayerChoiceContext(), Creature, 1, Creature, null);

    protected override MonsterMoveStateMachine GenerateMoveStateMachine()
    {
        var bite = SingleTargetAttack("BITE_MOVE", () => 11, presentation: a => a.WithAttackerAnim("Attack", 16f / 30f));
        bite.FollowUpState = bite;
        return new MonsterMoveStateMachine([bite], bite);
    }

    public override async Task AfterDamageReceived(PlayerChoiceContext context, Creature target,
        DamageResult result, ValueProp props, Creature? dealer, CardModel? cardSource)
    {
        if (target != Creature || !Creature.IsAlive || !props.IsPoweredAttack()) return;
        if (!_provoked)
        {
            _provoked = true;
            await PowerCmd.Apply<StrengthPower>(context, Creature, 2, Creature, null);
        }
        if (result.UnblockedDamage <= 0 || !Creature.HasPower<FlightPower>()) return;
        await PowerCmd.Remove<FlightPower>(Creature);
        (Creature.GetCreatureNode()?.Visuals.Body as EnemyBody)?.SetForm("Ground_", "Land");
        await CreatureCmd.Stun(Creature, async _ =>
        {
            (Creature.GetCreatureNode()?.Visuals.Body as EnemyBody)?.SetForm("", "Rise");
            await AfterAddedToRoom();
        }, "BITE_MOVE");
    }
}
