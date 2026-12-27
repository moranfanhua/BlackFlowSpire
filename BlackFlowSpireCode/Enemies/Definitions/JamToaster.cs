using BlackFlowSpire.Abstract.Combat;
using BlackFlowSpire.Combat;
using BlackFlowSpire.Powers;
using BlackFlowSpire.Ui.Common;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Commands.Builders;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.MonsterMoves.MonsterMoveStateMachine;
using STS2RitsuLib.Interop.AutoRegistration;

namespace BlackFlowSpire.Enemies.Definitions;

[RegisterMonster]
public sealed class JamToaster : BlackFlowSpireEnemyModel
{
    public override string SourceEnemyId => "enemy_10147_nsbomb_2";
    public override EnemyRank Rank => EnemyRank.Normal;
    public override LocString Title => ModLocalization.CreateLocString("ENEMIES.JAM_TOASTER.name");
    public override int MinInitialHp => 44;
    public override int MaxInitialHp => MinInitialHp;
    public override bool HasDeathSfx => false;

    public override Task AfterAddedToRoom() =>
        PowerCmd.Apply<FlightPower>(new ThrowingPlayerChoiceContext(), Creature, 1, Creature, null);

    public override float DeathAnimLengthOverride => 25f / 30f;
    private bool _primaryFullyBlocked;

    protected override MonsterMoveStateMachine GenerateMoveStateMachine()
    {
        static void Fire(AttackCommand attack) => attack.WithAttackerAnim("Attack", 17f / 30f);
        TargetedAttack Shot(string id, Func<decimal>? splash = null) =>
            new(this, id, () => 10, BlackFlowSpireEnemyTargetRule.RandomPlayer, 1, Fire, splash)
            {
                // An invalid lock skips AfterAttack and must not carry over the previous block.
                BeforeSequence = () =>
                {
                    _primaryFullyBlocked = false;
                    return Task.CompletedTask;
                }
            };
        var spray = Shot("SPRAY_MOVE", () => 4);
        var direct = Shot("DIRECT_MOVE");
        var choose = new ConditionalBranchState("CHECK_BLOCK");
        choose.AddState(direct, () => _primaryFullyBlocked);
        choose.AddState(spray, () => true);
        spray.FollowUpState = direct.FollowUpState = choose;
        return new MonsterMoveStateMachine([spray, direct, choose], spray);
    }

    public override Task AfterAttack(PlayerChoiceContext choiceContext, AttackCommand command)
    {
        // The same command also contains the neighbors' splash results.
        if (command.Attacker == Creature && IsPerformingMove && command.SingleTarget is { } target)
            _primaryFullyBlocked = command.Results.SelectMany(hit => hit).Any(r => r.Receiver == target && r.WasFullyBlocked);
        return Task.CompletedTask;
    }
}
