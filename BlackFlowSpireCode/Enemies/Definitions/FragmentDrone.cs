using BlackFlowSpire.Abstract.Combat;
using BlackFlowSpire.Combat;
using BlackFlowSpire.Powers;
using BlackFlowSpire.Ui.Common;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Commands.Builders;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.MonsterMoves.Intents;
using MegaCrit.Sts2.Core.MonsterMoves.MonsterMoveStateMachine;
using STS2RitsuLib.Interop.AutoRegistration;

namespace BlackFlowSpire.Enemies.Definitions;

[RegisterMonster]
public sealed class FragmentDrone : BlackFlowSpireEnemyModel
{
    public override string SourceEnemyId => "enemy_1145_atkspd";
    public override EnemyRank Rank => EnemyRank.Normal;
    public override LocString Title => ModLocalization.CreateLocString("ENEMIES.FRAGMENT_DRONE.name");
    public override int MinInitialHp => 20;
    public override int MaxInitialHp => MinInitialHp;
    public override bool HasDeathSfx => false;

    internal override bool RetreatWhenAlone => true;

    public override Task AfterAddedToRoom() =>
        PowerCmd.Apply<FlightPower>(new ThrowingPlayerChoiceContext(), Creature, 1, Creature, null);

    protected override MonsterMoveStateMachine GenerateMoveStateMachine()
    {
        var salvo = new TargetedAttack(this, "SALVO_MOVE", () => 4, BlackFlowSpireEnemyTargetRule.RandomPlayer, 2,
            a => a.WithAttackerAnim("Attack", 1f / 30f).OnlyPlayAnimOnce(), splashDamage: () => 2,
            additionalIntents: [new DebuffIntent()]);
        var reload = new MoveState("RELOAD_MOVE", _ => Task.CompletedTask, new SleepIntent());
        salvo.FollowUpState = reload;
        reload.FollowUpState = salvo;
        return new MonsterMoveStateMachine([salvo, reload], salvo);
    }

    public override async Task AfterAttack(PlayerChoiceContext choiceContext, AttackCommand command)
    {
        if (command.Attacker == Creature && IsPerformingMove && command.SingleTarget is { IsAlive: true } target)
            await PowerCmd.Apply<FrailPower>(choiceContext, target, 1, Creature, null);
    }
}
