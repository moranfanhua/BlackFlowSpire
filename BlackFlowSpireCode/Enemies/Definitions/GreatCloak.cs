using BlackFlowSpire.Abstract.Combat;
using BlackFlowSpire.Integration.Patches.Combat;
using BlackFlowSpire.Powers;
using BlackFlowSpire.Ui.Common;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.MonsterMoves.Intents;
using MegaCrit.Sts2.Core.MonsterMoves.MonsterMoveStateMachine;
using STS2RitsuLib.Interop.AutoRegistration;

namespace BlackFlowSpire.Enemies.Definitions;

[RegisterMonster]
public sealed class GreatCloak : BlackFlowSpireEnemyModel
{
    public override string SourceEnemyId => "enemy_10224_agmess_2";
    public override LocString Title => ModLocalization.CreateLocString("ENEMIES.GREAT_CLOAK.name");
    public override int MinInitialHp => 28;
    public override int MaxInitialHp => MinInitialHp;
    public override bool HasDeathSfx => false;

    internal override bool RetreatWhenAlone => true;

    private static async Task Replace(ICombatState combat)
    {
        if (!combat.PlayerCreatures.Any(c => c.IsAlive) ||
            combat.Enemies.Any(c => c.IsAlive && c.Monster is GreatCloak))
            return;
        if (!BattleWaves.HasStageReinforcements(combat) &&
            !combat.Enemies.Any(c => c.IsAlive && c.IsPrimaryEnemy &&
                c.Monster is not BlackFlowSpireEnemyModel { RetreatWhenAlone: true } && !HollowPlant.IsCivilian(c)))
            return;

        // ExecuteEnemyTurn snapshots the roster, so the replacement shows its intent without acting twice.
        await CreatureCmd.Add(ModelDb.Monster<GreatCloak>().ToMutable(), combat);
        BlackFlowSpireBattleWaveLayoutPatch.ArrangeAfterSummon(combat);
    }

    public override Task AfterAddedToRoom() =>
        PowerCmd.Apply<FlightPower>(new ThrowingPlayerChoiceContext(), Creature, 1, Creature, null);

    protected override MonsterMoveStateMachine GenerateMoveStateMachine()
    {
        const int damage = 6;
        var volley = new MoveState("VOLLEY_MOVE", async _ =>
        {
            var combat = CombatState;
            await DamageCmd.Attack(damage).FromMonster(this).WithAttackerAnim("Attack", 12f / 30f).Execute(null);
            if (!Creature.IsAlive || !combat.Enemies.Contains(Creature)) return;
            await CreatureCmd.Escape(Creature);
            await Replace(combat);
        }, new SingleAttackIntent(damage));
        volley.FollowUpState = volley;
        return new MonsterMoveStateMachine([volley], volley);
    }

    public override Task AfterDeath(PlayerChoiceContext choiceContext, Creature creature, CardModel? source,
        bool wasRemovalPrevented, float deathAnimLength) =>
        creature == Creature && !wasRemovalPrevented ? Replace(CombatState) : Task.CompletedTask;
}
