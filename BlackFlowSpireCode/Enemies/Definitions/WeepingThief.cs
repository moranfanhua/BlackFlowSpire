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
public sealed class WeepingThief : ElusivePrize
{
    public override string SourceEnemyId => "enemy_2034_sythef";
    public override EnemyRank Rank => EnemyRank.Elite;
    public override LocString Title => ModLocalization.CreateLocString("ENEMIES.WEEPING_THIEF.name");
    public override int MinInitialHp => 30;
    public override int MaxInitialHp => MinInitialHp;
    public override bool HasDeathSfx => false;

    internal override bool MimicInitialHp => true;
    internal override bool ConcealsActor(BlackFlowSpireEnemyModel actor) => actor.NextMove.Id == "HIDE_MOVE";

    private bool _hidden = true;

    internal bool Concealed => _hidden;
    public override bool ShouldAllowTargeting(Creature target) =>
        target != Creature || !_hidden || !Concealment.HasCover(CombatState);

    protected internal override MonsterMoveStateMachine BuildDisguiseMoves(BlackFlowSpireEnemyModel actor)
    {
        var hide = new MoveState("HIDE_MOVE", _ =>
        {
            if (actor is WeepingThief thief) thief._hidden = false;
            return Task.CompletedTask;
        }, new SleepIntent());
        Creature? victim = null;
        var ambush = new TargetedAttack(actor, "AMBUSH_MOVE", () => 6, BlackFlowSpireEnemyTargetRule.RandomPlayer, 1,
            attack =>
            {
                victim = attack.SingleTarget;
                attack.WithAttackerAnim("Attack", 0.4f);
            }, afterSequence: async () =>
            {
                if (victim is { IsPlayer: true, IsAlive: true })
                    await CardPileCmd.AddToCombatAndPreview<Dazed>(victim, PileType.Discard, 1, null);
            }, additionalIntents: [new StatusIntent(1)]);
        var leave = Leave(actor);
        hide.FollowUpState = ambush;
        ambush.FollowUpState = leave;
        leave.FollowUpState = hide;
        return new MonsterMoveStateMachine([hide, ambush, leave], hide);
    }
}

public abstract class ElusivePrize : BlackFlowSpireDisguiseTarget
{
    private static readonly System.Runtime.CompilerServices.ConditionalWeakTable<ICombatState, HashSet<uint>> Kills = new();

    internal static int Defeated(ICombatState combat) => Kills.TryGetValue(combat, out var ids) ? ids.Count : 0;

    public override Task AfterDeath(PlayerChoiceContext context, Creature creature, CardModel? source,
        bool wasRemovalPrevented, float deathAnimLength)
    {
        if (creature == Creature && !wasRemovalPrevented && creature.CombatId is uint id)
            Kills.GetOrCreateValue(CombatState).Add(id);
        return Task.CompletedTask;
    }

    protected static MoveState Leave(BlackFlowSpireEnemyModel actor) =>
        new("LEAVE_MOVE", _ => actor is HollowPlant plant ? plant.Reveal() : CreatureCmd.Escape(actor.Creature),
            new EscapeIntent());
}
