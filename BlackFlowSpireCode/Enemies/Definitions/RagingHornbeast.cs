using BlackFlowSpire.Abstract.Combat;
using BlackFlowSpire.Combat;
using BlackFlowSpire.Ui.Common;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.MonsterMoves.Intents;
using MegaCrit.Sts2.Core.MonsterMoves.MonsterMoveStateMachine;
using MegaCrit.Sts2.Core.ValueProps;
using STS2RitsuLib.Interop.AutoRegistration;

namespace BlackFlowSpire.Enemies.Definitions;

[RegisterMonster]
public sealed class RagingHornbeast : BlackFlowSpireEnemyModel
{
    public override string SourceEnemyId => "enemy_1303_mhshep_2b";
    public override EnemyRank Rank => EnemyRank.Normal;
    internal override string PrefabKey => "enemy_1303_mhshep_2";
    public override LocString Title => ModLocalization.CreateLocString("ENEMIES.RAGING_HORNBEAST.name");
    public override int MinInitialHp => 52;
    public override int MaxInitialHp => MinInitialHp;
    public override bool HasDeathSfx => false;

    protected override MonsterMoveStateMachine GenerateMoveStateMachine()
    {
        var ram = SingleTargetAttack("RAM_MOVE", () => 12,
            presentation: attack => attack.WithAttackerAnim("Attack", 11f / 30f));
        var brace = new TargetedAttack(this, "BRACE_MOVE", () => 8, BlackFlowSpireEnemyTargetRule.RandomPlayer, 1,
            attack => attack.WithAttackerAnim("Attack", 11f / 30f),
            afterSequence: () => Creature.IsAlive
                ? CreatureCmd.GainBlock(Creature, 10, ValueProp.Unpowered, null) : Task.CompletedTask,
            additionalIntents: [new DefendIntent()]);
        ram.FollowUpState = brace;
        brace.FollowUpState = ram;
        return new MonsterMoveStateMachine([ram, brace], ram);
    }
}
