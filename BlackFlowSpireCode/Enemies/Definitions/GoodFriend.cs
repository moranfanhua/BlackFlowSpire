using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Models.Cards;
using BlackFlowSpire.BattleGauges.Definitions;
using BlackFlowSpire.BattleEnvironments.Definitions;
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
public sealed class GoodFriend : BlackFlowSpireEnemyModel
{
    public override string SourceEnemyId => "enemy_1351_yhhshp";
    public override EnemyRank Rank => EnemyRank.Normal;
    public override LocString Title => ModLocalization.CreateLocString("ENEMIES.GOOD_FRIEND.name");
    public override int MinInitialHp => 20;
    public override int MaxInitialHp => MinInitialHp;
    public override bool HasDeathSfx => false;

    private bool _spent;
    internal override bool RetreatWhenAlone => true;
    public override bool ShouldAllowHitting(Creature creature) => creature != Creature;

    internal async Task Detonate(bool pure)
    {
        if (_spent || !Creature.IsAlive) return;
        _spent = true;
        var players = CombatState.PlayerCreatures.Where(c => c.IsAlive).OrderBy(c => c.CombatId).ToArray();
        if (pure)
        {
            foreach (var player in players) await CreatureCmd.Heal(player, 5);
        }
        else
        {
            MagentaSteam.Release(CombatState);
            await CreatureCmd.Damage(new ThrowingPlayerChoiceContext(), players, 6, ValueProp.Unpowered, Creature, null, null);
        }
        if (Creature.IsAlive) await CreatureCmd.Escape(Creature);
    }

    protected override MonsterMoveStateMachine GenerateMoveStateMachine()
    {
        var hidden = new MoveState("HIDDEN_MOVE", _ => MagentaSteam.IsActive(CombatState)
            ? Detonate(false) : Task.CompletedTask, new SleepIntent());
        hidden.FollowUpState = hidden;
        return new MonsterMoveStateMachine([hidden], hidden);
    }
}
