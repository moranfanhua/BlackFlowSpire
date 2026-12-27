using BlackFlowSpire.Abstract.Combat;
using BlackFlowSpire.Combat;
using BlackFlowSpire.Powers;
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
public sealed class DublinnGuardElite : BlackFlowSpireEnemyModel
{
    public override string SourceEnemyId => "enemy_1174_duholy_2";
    public override EnemyRank Rank => EnemyRank.Elite;
    public override LocString Title => ModLocalization.CreateLocString("ENEMIES.DUBLINN_GUARD_ELITE.name");
    public override int MinInitialHp => 54;
    public override int MaxInitialHp => MinInitialHp;
    public override bool HasDeathSfx => false;
    public override float DeathAnimLengthOverride => 1f;

    private bool _opened;
    private bool CanWeaken => !_opened && CombatState.Enemies.Any(c => c.IsAlive &&
        c.Monster is BlackFlowSpireEnemyModel { SourceEnemyId: "enemy_1175_dushdo_2" });

    protected override MonsterMoveStateMachine GenerateMoveStateMachine()
    {
        var guard = new MoveState("GUARD_MOVE", _ => Guard(), new DefendIntent(), new TauntIntent(this));
        var swing = new TargetedAttack(this, "SWING_MOVE", () => 10, BlackFlowSpireEnemyTargetRule.RandomPlayer,
            1, attack => attack.WithAttackerAnim("Attack", 18f / 30f)) { BeforeSequence = ReleaseTaunts };
        guard.FollowUpState = swing;
        swing.FollowUpState = guard;
        return new MonsterMoveStateMachine([guard, swing], guard);
    }

    private async Task Guard()
    {
        var weaken = CanWeaken;
        _opened = true;
        await CreatureCmd.GainBlock(Creature, 12, ValueProp.Unpowered, null);
        var context = new ThrowingPlayerChoiceContext();
        var players = CombatState.PlayerCreatures.Where(c => c.IsAlive).OrderBy(c => c.CombatId).ToArray();
        await PowerCmd.Apply<TauntedPower>(context, players, 1, Creature, null);
        if (weaken) await PowerCmd.Apply<WeakPower>(context, players, 1, Creature, null);
    }

    private async Task ReleaseTaunts()
    {
        var taunts = CombatState.PlayerCreatures.SelectMany(c => c.GetPowerInstances<TauntedPower>());
        foreach (var taunt in taunts.Where(power => power.Applier == Creature).ToArray())
            await PowerCmd.Remove(taunt);
    }

    private sealed class TauntIntent(DublinnGuardElite guard) : DebuffIntent
    {
        protected override LocString GetIntentDescription(IEnumerable<Creature> targets, Creature owner) =>
            ModLocalization.CreateLocString(guard.CanWeaken
                ? "ENEMIES.DUBLINN_GUARD_ELITE.opening" : "ENEMIES.DUBLINN_GUARD_ELITE.taunt");
    }
}
