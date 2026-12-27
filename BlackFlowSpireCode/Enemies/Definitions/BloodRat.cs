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
public sealed class BloodRat : BlackFlowSpireEnemyModel
{
    public override string SourceEnemyId => "enemy_1335_bldrat";
    public override EnemyRank Rank => EnemyRank.Normal;
    public override LocString Title => ModLocalization.CreateLocString("ENEMIES.BLOOD_RAT.name");
    public override int MinInitialHp => 32;
    public override int MaxInitialHp => MinInitialHp;
    public override bool HasDeathSfx => false;

    protected override MonsterMoveStateMachine GenerateMoveStateMachine()
    {
        var bite = SingleTargetAttack("BITE_MOVE", () => 5, hits: 2,
            presentation: attack => attack.WithAttackerAnim("Attack", 13f / 30f),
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
            var tear = await PowerCmd.Apply<RendingPower>(choiceContext, hit.Receiver, 1, Creature, null);
            if (tear is not { Amount: >= 3 }) continue;
            await PowerCmd.Remove(tear);
            await PowerCmd.Apply<BloodLossPower>(choiceContext, hit.Receiver, 3, Creature, null);
        }
    }

    private sealed class BiteIntent : DebuffIntent
    {
        protected override LocString GetIntentDescription(IEnumerable<Creature> targets, Creature owner) =>
            ModLocalization.CreateLocString("ENEMIES.BLOOD_RAT.bite");
    }
}
