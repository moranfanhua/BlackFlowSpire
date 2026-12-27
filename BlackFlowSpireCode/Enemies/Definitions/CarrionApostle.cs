using BlackFlowSpire.Abstract.Combat;
using BlackFlowSpire.Combat;
using BlackFlowSpire.Integration.Patches.Combat;
using BlackFlowSpire.Ui.Common;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.MonsterMoves.Intents;
using MegaCrit.Sts2.Core.MonsterMoves.MonsterMoveStateMachine;
using STS2RitsuLib.Interop.AutoRegistration;

namespace BlackFlowSpire.Enemies.Definitions;

[RegisterMonster]
public sealed class CarrionApostle : BlackFlowSpireEnemyModel
{
    public override string SourceEnemyId => "enemy_1266_nhapos";
    public override EnemyRank Rank => EnemyRank.Elite;
    public override LocString Title => ModLocalization.CreateLocString("ENEMIES.CARRION_APOSTLE.name");
    public override int MinInitialHp => 66;
    public override int MaxInitialHp => MinInitialHp;
    public override bool HasDeathSfx => false;

    public override float DeathAnimLengthOverride => 50f / 30f;

    public override async Task AfterAddedToRoom()
    {
        int stacks = Math.Min(4, BattleWaves.PriorDeaths(CombatState));
        if (stacks == 0) return;
        await CreatureCmd.GainMaxHp(Creature, 4 * stacks);
        await PowerCmd.Apply<StrengthPower>(new ThrowingPlayerChoiceContext(), Creature, stacks, Creature, null);
    }

    protected override MonsterMoveStateMachine GenerateMoveStateMachine()
    {
        var spray = AllTargetAttack("SPRAY_MOVE", 8, a => a.WithAttackerAnim("Attack", 29f / 30f));
        var bite = new TargetedAttack(this, "BITE_MOVE", () => 13, BlackFlowSpireEnemyTargetRule.RandomPlayer, 1,
            a => a.WithAttackerAnim("Attack", 29f / 30f),
            afterSequence: () => Creature.IsAlive ? CreatureCmd.Heal(Creature, 6) : Task.CompletedTask,
            additionalIntents: [new HealIntent()]);
        spray.FollowUpState = bite;
        bite.FollowUpState = spray;
        return new MonsterMoveStateMachine([spray, bite], spray);
    }
}
