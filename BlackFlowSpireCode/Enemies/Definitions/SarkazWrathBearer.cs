using BlackFlowSpire.Abstract.Combat;
using BlackFlowSpire.Ui.Common;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.MonsterMoves.Intents;
using MegaCrit.Sts2.Core.MonsterMoves.MonsterMoveStateMachine;
using MegaCrit.Sts2.Core.Nodes.Combat;
using STS2RitsuLib.Interop.AutoRegistration;

namespace BlackFlowSpire.Enemies.Definitions;

[RegisterMonster]
public sealed class SarkazWrathBearer : BlackFlowSpireEnemyModel
{
    public override string SourceEnemyId => "enemy_1226_dklord_2";
    public override EnemyRank Rank => EnemyRank.Elite;
    public override LocString Title => ModLocalization.CreateLocString("ENEMIES.SARKAZ_WRATH_BEARER.name");
    public override int MinInitialHp => 64;
    public override int MaxInitialHp => MinInitialHp;
    public override bool HasDeathSfx => false;

    public override float DeathAnimLengthOverride => 40f / 30f;

    protected override MonsterMoveStateMachine GenerateMoveStateMachine()
    {
        var rage = SingleTargetAttack("RAGE_MOVE", () => 12 + 4 * CombatState.Enemies.Count(MercifulTouch.IsReborn),
            presentation: a => a.WithAttackerAnim("Attack", 31f / 30f));
        var sweep = AllTargetAttack("SWEEP_MOVE", 8, a => a.WithAttackerAnim("Attack", 31f / 30f));
        rage.FollowUpState = sweep;
        sweep.FollowUpState = rage;
        return new MonsterMoveStateMachine([rage, sweep], rage);
    }

    public override Task AfterCreatureAddedToCombat(Creature creature) =>
        MercifulTouch.IsReborn(creature) ? RefreshRage() : Task.CompletedTask;

    private Task RefreshRage() => Creature.IsAlive && NextMove?.Id == "RAGE_MOVE"
        ? Creature.GetCreatureNode()?.RefreshIntents() ?? Task.CompletedTask : Task.CompletedTask;

    private bool _reborn;

    public override async Task AfterDeath(PlayerChoiceContext choiceContext, Creature creature, CardModel? source,
        bool wasRemovalPrevented, float deathAnimLength)
    {
        if (!wasRemovalPrevented && creature.Monster is MercifulTouch) await RefreshRage();
        if (creature != Creature || wasRemovalPrevented || _reborn) return;
        _reborn = true;
        await DeployOnDeath(ModelDb.Monster<GenerousGift>());
    }
}
