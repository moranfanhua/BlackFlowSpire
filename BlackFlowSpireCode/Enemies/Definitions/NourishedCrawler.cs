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
public sealed class NourishedCrawler : BlackFlowSpireEnemyModel
{
    public override string SourceEnemyId => "enemy_1152_dsurch_2";
    public override EnemyRank Rank => EnemyRank.Elite;
    public override LocString Title => ModLocalization.CreateLocString("ENEMIES.NOURISHED_CRAWLER.name");
    public override int MinInitialHp => 48;
    public override int MaxInitialHp => MinInitialHp;
    public override bool HasDeathSfx => false;

    private int _quarter = 3;
    private int _lastBurst = -1;

    protected override MonsterMoveStateMachine GenerateMoveStateMachine()
    {
        var crawl = new MoveState("CRAWL_MOVE", _ => Task.CompletedTask, new SleepIntent());
        var bite = SingleTargetAttack("BITE_MOVE", () => 9, presentation: a => a.WithAttackerAnim("Attack", 0.2f));
        crawl.FollowUpState = bite;
        bite.FollowUpState = crawl;
        return new MonsterMoveStateMachine([crawl, bite], crawl);
    }

    public override async Task AfterCurrentHpChanged(Creature creature, decimal delta)
    {
        if (creature != Creature || delta >= 0 || !Creature.IsAlive || _quarter == 0 ||
            creature.CurrentHp * 4 > creature.MaxHp * _quarter) return;
        while (_quarter > 0 && creature.CurrentHp * 4 <= creature.MaxHp * _quarter) _quarter--;
        if (_lastBurst == CombatState.RoundNumber) return;
        _lastBurst = CombatState.RoundNumber;
        var context = new ThrowingPlayerChoiceContext();
        var targets = CombatState.PlayerCreatures.Where(c => c.IsHittable).OrderBy(c => c.CombatId).ToArray();
        foreach (var player in targets)
        {
            var results = await CreatureCmd.Damage(context, player, 4, ValueProp.Unpowered, Creature, null, null);
            if (player.IsAlive && results.Any(r => r.UnblockedDamage > 0))
                await BlackFlowSpireElementalInjuryPower.Inflict<NervousInjuryPower>(context, player, 1, Creature);
        }
    }
}
