using BlackFlowSpire.Abstract.Combat;
using BlackFlowSpire.Powers;
using BlackFlowSpire.Ui.Common;
using MegaCrit.Sts2.Core.Commands.Builders;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.MonsterMoves.Intents;
using MegaCrit.Sts2.Core.MonsterMoves.MonsterMoveStateMachine;
using STS2RitsuLib.Interop.AutoRegistration;

namespace BlackFlowSpire.Enemies.Definitions;

[RegisterMonster]
public sealed class CarrionStalker : BlackFlowSpireEnemyModel
{
    public override string SourceEnemyId => "enemy_1270_nhstlk";
    public override EnemyRank Rank => EnemyRank.Elite;
    public override LocString Title => ModLocalization.CreateLocString("ENEMIES.CARRION_STALKER.name");
    public override int MinInitialHp => 36;
    public override int MaxInitialHp => MinInitialHp;
    public override bool HasDeathSfx => false;

    protected override MonsterMoveStateMachine GenerateMoveStateMachine()
    {
        var bite = SingleTargetAttack("BITE_MOVE", () => 8,
            presentation: attack => attack.WithAttackerAnim("Attack", 23f / 30f),
            additionalIntents: [new BiteIntent()]);
        bite.FollowUpState = bite;
        return new MonsterMoveStateMachine([bite], bite);
    }

    public override async Task AfterAttack(PlayerChoiceContext choiceContext, AttackCommand command)
    {
        if (command.Attacker != Creature || !IsPerformingMove) return;
        foreach (var hit in command.Results.SelectMany(results => results))
        {
            if (hit.UnblockedDamage <= 0 || !hit.Receiver.IsAlive) continue;
            await PowerCmd.Apply<CarrionRotPower>(choiceContext, hit.Receiver, 3, Creature, null);
        }
    }

    private sealed class BiteIntent : DebuffIntent
    {
        protected override LocString GetIntentDescription(IEnumerable<Creature> targets, Creature owner) =>
            ModLocalization.CreateLocString("ENEMIES.CARRION_STALKER.bite");
    }
}
