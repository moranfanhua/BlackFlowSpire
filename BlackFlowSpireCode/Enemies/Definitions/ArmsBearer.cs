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
public sealed class ArmsBearer : BlackFlowSpireEnemyModel
{
    public override string SourceEnemyId => "enemy_10164_tjgxb";
    public override EnemyRank Rank => EnemyRank.Normal;
    public override LocString Title => ModLocalization.CreateLocString("ENEMIES.ARMS_BEARER.name");
    public override int MinInitialHp => 22;
    public override int MaxInitialHp => MinInitialHp;
    public override bool HasDeathSfx => false;

    private static readonly System.Runtime.CompilerServices.ConditionalWeakTable<Creature, List<uint>> Merged = new();

    private Creature? Host() => CombatState.Enemies.Where(c => c != Creature && c.IsHittable &&
            c.Monster is not (ArmsBearer or HollowPlant or ElusivePrize) && Merged.GetOrCreateValue(c).Count < 3)
        .OrderByDescending(c => c.MaxHp).ThenBy(c => c.CombatId).FirstOrDefault();

    protected override MonsterMoveStateMachine GenerateMoveStateMachine()
    {
        var merge = new MoveState("MERGE_MOVE", async _ =>
        {
            if (Host() is not { } host || Creature.CombatId is not uint id) return;
            Merged.GetOrCreateValue(host).Add(id);
            await PowerCmd.Apply<StrengthPower>(new ThrowingPlayerChoiceContext(), host, 3, Creature, null);
            await CreatureCmd.GainBlock(host, 10, ValueProp.Unpowered, null);
            await CreatureCmd.Escape(Creature);
        }, new BuffIntent());
        var strike = SingleTargetAttack("STRIKE_MOVE", () => 7, hits: 1, presentation: a => a.WithAttackerAnim("Attack", 0.35f));
        var choose = new ConditionalBranchState("SELECT_HOST");
        choose.AddState(merge, () => Host() != null);
        choose.AddState(strike, () => true);
        merge.FollowUpState = strike.FollowUpState = choose;
        return new MonsterMoveStateMachine([merge, strike, choose], choose);
    }
}
