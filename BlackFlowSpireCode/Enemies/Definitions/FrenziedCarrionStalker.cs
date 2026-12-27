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
public sealed class FrenziedCarrionStalker : BlackFlowSpireEnemyModel
{
    public override string SourceEnemyId => "enemy_1270_nhstlk_2";
    public override EnemyRank Rank => EnemyRank.Elite;
    public override LocString Title => ModLocalization.CreateLocString("ENEMIES.FRENZIED_CARRION_STALKER.name");
    public override int MinInitialHp => 46;
    public override int MaxInitialHp => MinInitialHp;
    public override bool HasDeathSfx => false;

    protected override MonsterMoveStateMachine GenerateMoveStateMachine()
    {
        var bite = SingleTargetAttack("BITE_MOVE", () => 10,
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
            if (hit.UnblockedDamage <= 0) continue;
            if (hit.Receiver.IsAlive)
                await PowerCmd.Apply<CarrionRotPower>(choiceContext, hit.Receiver, 3, Creature, null);
            if (Creature.IsAlive) await CreatureCmd.Heal(Creature, Math.Min(4, hit.UnblockedDamage));
        }
    }

    private sealed class BiteIntent : DebuffIntent
    {
        protected override LocString GetIntentDescription(IEnumerable<Creature> targets, Creature owner) =>
            ModLocalization.CreateLocString("ENEMIES.FRENZIED_CARRION_STALKER.bite");
    }
}
