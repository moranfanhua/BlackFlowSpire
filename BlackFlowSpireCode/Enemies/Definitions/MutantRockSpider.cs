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
public sealed class MutantRockSpider : SplittingMutant
{
    public override string SourceEnemyId => "enemy_1132_sarchn";
    public override EnemyRank Rank => EnemyRank.Normal;
    public override LocString Title => ModLocalization.CreateLocString("ENEMIES.MUTANT_ROCK_SPIDER.name");
    public override int MinInitialHp => 46;
    public override int MaxInitialHp => MinInitialHp;
    public override bool HasDeathSfx => false;

    protected override int Offspring => 3;

    protected override MonsterMoveStateMachine GenerateMoveStateMachine()
    {
        var web = new MoveState("WEB_MOVE", targets =>
            PowerCmd.Apply<WeakPower>(new ThrowingPlayerChoiceContext(), targets, 1, Creature, null),
            new DebuffIntent());
        var bite = SingleTargetAttack("BITE_MOVE", () => 12, presentation: a => a.WithAttackerAnim("Attack", 14f / 30f));
        web.FollowUpState = bite;
        bite.FollowUpState = web;
        return new MonsterMoveStateMachine([web, bite], web);
    }
}
