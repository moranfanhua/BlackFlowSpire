using BlackFlowSpire.Abstract.Combat;
using BlackFlowSpire.Ui.Common;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.MonsterMoves.Intents;
using MegaCrit.Sts2.Core.MonsterMoves.MonsterMoveStateMachine;
using MegaCrit.Sts2.Core.ValueProps;
using STS2RitsuLib.Interop.AutoRegistration;

namespace BlackFlowSpire.Enemies.Definitions;

[RegisterMonster]
public sealed class ImperialStriker : BlackFlowSpireEnemyModel
{
    private bool _empowered;

    public override string SourceEnemyId => "enemy_1113_empace";
    public override EnemyRank Rank => EnemyRank.Elite;
    public override LocString Title => ModLocalization.CreateLocString("ENEMIES.IMPERIAL_STRIKER.name");
    public override int MinInitialHp => 84;
    public override int MaxInitialHp => MinInitialHp;
    public override bool HasDeathSfx => false;

    protected override MonsterMoveStateMachine GenerateMoveStateMachine()
    {
        var strike = SingleTargetAttack("STRIKE_MOVE", () => 12,
            presentation: attack => attack.WithAttackerAnim("Attack_01", 15f / 30f));
        var guard = SingleTargetAttack("GUARDED_STRIKE_MOVE", () => 8,
            presentation: attack => attack.WithAttackerAnim("Attack_02", 31f / 30f)
                .BeforeDamage(() => CreatureCmd.GainBlock(Creature, 12, ValueProp.Unpowered, null)),
            additionalIntents: [new DefendIntent()]);
        strike.FollowUpState = guard;
        guard.FollowUpState = strike;
        return new MonsterMoveStateMachine([strike, guard], strike);
    }

    public override Task AfterCurrentHpChanged(Creature creature, decimal delta)
    {
        if (creature != Creature || delta >= 0 || !creature.IsAlive || _empowered ||
            creature.CurrentHp * 2 >= creature.MaxHp) return Task.CompletedTask;
        _empowered = true;
        return PowerCmd.Apply<StrengthPower>(new ThrowingPlayerChoiceContext(), creature, 5, creature, null);
    }
}
