using BlackFlowSpire.Abstract.Combat;
using BlackFlowSpire.Powers;
using BlackFlowSpire.Ui.Common;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.MonsterMoves.Intents;
using MegaCrit.Sts2.Core.MonsterMoves.MonsterMoveStateMachine;
using MegaCrit.Sts2.Core.Nodes.Combat;

namespace BlackFlowSpire.Enemies.Definitions;

public abstract class DeLeonBase : BlackFlowSpireEnemyModel
{
    protected const string Launch = "TAKE_OFF_MOVE";
    protected const string Bomb = "BOMB_MOVE";
    protected bool Airborne { get; private set; }
    private protected EnemyBody? Body => Creature.GetCreatureNode()?.Visuals.Body as EnemyBody;

    protected (MoveState LaunchMove, MoveState BombMove) AirMoves(int damage, int hits)
    {
        var launch = new MoveState(Launch, _ => TakeOff(), new LaunchIntent());
        var bomb = new MoveState(Bomb, async _ =>
        {
            await DamageCmd.Attack(damage).WithHitCount(hits).FromMonster(this).WithAttackerAnim("Attack", 14f / 30f).Execute(null);
            if (!Creature.IsAlive) return;
            Airborne = false;
            Body?.SetForm("", "Land");
            await PowerCmd.Remove<FlightPower>(Creature);
        }, hits == 1 ? new SingleAttackIntent(damage) : new MultiAttackIntent(damage, hits));
        launch.FollowUpState = bomb;
        return (launch, bomb);
    }

    protected async Task TakeOff()
    {
        Airborne = true;
        Body?.SetForm("Air_", "TakeOff");
        await PowerCmd.Apply<FlightPower>(new ThrowingPlayerChoiceContext(), Creature, 1, Creature, null);
        await Cmd.CustomScaledWait(0.3f, 24f / 30f);
    }

    private sealed class LaunchIntent : BuffIntent
    {
        protected override LocString GetIntentDescription(IEnumerable<Creature> targets, Creature owner) =>
            ModLocalization.CreateLocString("ENEMIES.DE_LEON.launch");
    }
}
