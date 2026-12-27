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
public sealed class GiantMutantRockSpider : SplittingMutant
{
    public override string SourceEnemyId => "enemy_1133_harchn";
    public override EnemyRank Rank => EnemyRank.Elite;
    public override LocString Title => ModLocalization.CreateLocString("ENEMIES.GIANT_MUTANT_ROCK_SPIDER.name");
    public override int MinInitialHp => 76;
    public override int MaxInitialHp => MinInitialHp;
    public override bool HasDeathSfx => false;

    protected override int Offspring => 4;

    protected override MonsterMoveStateMachine GenerateMoveStateMachine()
    {
        var spawn = new MoveState("SPAWN_MOVE", async _ =>
        {
            await CreatureCmd.TriggerAnim(Creature, "Skill", 17f / 30f);
            await Summon<InfusedGrowth>();
        }, new SummonIntent());
        var bite = SingleTargetAttack("BITE_MOVE", () => 15, presentation: a => a.WithAttackerAnim("Attack", 0.7f));
        spawn.FollowUpState = bite;
        bite.FollowUpState = spawn;
        return new MonsterMoveStateMachine([spawn, bite], spawn);
    }
}
