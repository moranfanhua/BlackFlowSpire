using BlackFlowSpire.Abstract.Combat;
using BlackFlowSpire.Combat;
using BlackFlowSpire.Powers;
using BlackFlowSpire.Ui.Common;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.MonsterMoves.MonsterMoveStateMachine;
using STS2RitsuLib.Interop.AutoRegistration;

namespace BlackFlowSpire.Enemies.Definitions;

[RegisterMonster]
public sealed class AdventureSailor : BlackFlowSpireDisguiseTarget
{
    public override string SourceEnemyId => "enemy_10043_sailor";
    public override EnemyRank Rank => EnemyRank.Normal;
    public override LocString Title => ModLocalization.CreateLocString("ENEMIES.ADVENTURE_SAILOR.name");
    public override int MinInitialHp => 50;
    public override int MaxInitialHp => MinInitialHp;
    public override bool HasDeathSfx => false;

    // A bridge or launcher can call this for the real sailor or its disguised counterpart.
    internal static Task OnTeleported(Creature unit)
    {
        if (!unit.IsAlive || unit.Monster is not (AdventureSailor or HollowPlant { ActiveDisguise: AdventureSailor }) ||
            unit.HasPower<SailorMomentumPower>()) return Task.CompletedTask;
        return PowerCmd.Apply<SailorMomentumPower>(new ThrowingPlayerChoiceContext(), unit, 1, unit, null);
    }

    protected internal override Task LeaveDisguise(BlackFlowSpireEnemyModel actor) =>
        PowerCmd.Remove<SailorMomentumPower>(actor.Creature);

    protected internal override MonsterMoveStateMachine BuildDisguiseMoves(BlackFlowSpireEnemyModel actor)
    {
        TargetedAttack Strike(string id, int damage) => new(actor, id, () => damage,
            BlackFlowSpireEnemyTargetRule.RandomPlayer, 1, a => a.WithAttackerAnim("Attack", 15f / 30f),
            pursuit: () => actor.Creature.HasPower<SailorMomentumPower>() ? 6 : 0,
            afterSequence: () => PowerCmd.Remove<SailorMomentumPower>(actor.Creature));
        var cut = Strike("CUT_MOVE", 12);
        var dash = Strike("DASH_MOVE", 15);
        cut.FollowUpState = dash;
        dash.FollowUpState = cut;
        return new MonsterMoveStateMachine([cut, dash], cut);
    }
}
