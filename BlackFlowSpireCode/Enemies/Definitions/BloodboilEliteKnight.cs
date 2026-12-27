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
public sealed class BloodboilEliteKnight : BlackFlowSpireEnemyModel
{
    public override string SourceEnemyId => "enemy_1103_wdkght_2";
    public override EnemyRank Rank => EnemyRank.Elite;
    public override LocString Title => ModLocalization.CreateLocString("ENEMIES.BLOODBOIL_ELITE_KNIGHT.name");
    public override int MinInitialHp => 56;
    public override int MaxInitialHp => MinInitialHp;
    public override bool HasDeathSfx => false;

    private int _stacks;

    protected override MonsterMoveStateMachine GenerateMoveStateMachine()
    {
        var cut = SingleTargetAttack("CUT_MOVE", () => 10, presentation: a => a.WithAttackerAnim("Attack", 1f));
        var pierce = SingleTargetAttack("PIERCE_MOVE", () => 6, hits: 2,
            presentation: a => a.WithAttackerAnim("Skill", 1f));
        cut.FollowUpState = pierce;
        pierce.FollowUpState = cut;
        return new MonsterMoveStateMachine([cut, pierce], cut);
    }

    public override Task AfterDeath(PlayerChoiceContext choiceContext, Creature creature, CardModel? source,
        bool wasRemovalPrevented, float deathAnimLength)
    {
        if (wasRemovalPrevented || creature == Creature || !Creature.IsAlive ||
            creature.Side != Creature.Side || _stacks >= 10) return Task.CompletedTask;
        _stacks++;
        return PowerCmd.Apply<StrengthPower>(choiceContext, Creature, 1, Creature, null);
    }
}
