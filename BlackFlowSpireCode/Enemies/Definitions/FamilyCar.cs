using BlackFlowSpire.Abstract.Combat;
using BlackFlowSpire.Ui.Common;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Commands.Builders;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.MonsterMoves.Intents;
using MegaCrit.Sts2.Core.MonsterMoves.MonsterMoveStateMachine;
using MegaCrit.Sts2.Core.ValueProps;
using STS2RitsuLib.Interop.AutoRegistration;

namespace BlackFlowSpire.Enemies.Definitions;

[RegisterMonster]
public sealed class FamilyCar : BlackFlowSpireEnemyModel
{
    public override string SourceEnemyId => "enemy_1281_sgcar";
    public override EnemyRank Rank => EnemyRank.Elite;
    public override LocString Title => ModLocalization.CreateLocString("ENEMIES.FAMILY_CAR.name");
    public override int MinInitialHp => 65;
    public override int MaxInitialHp => MinInitialHp;
    public override bool HasDeathSfx => false;

    private const string Charge = "CHARGE_MOVE";
    private bool _blocked;
    private bool _unloaded;

    internal override string DeathAnimation => _blocked ? "Die_2" : "Die";
    internal override string? DeathEffect => FamilyVisuals.Directory + (_blocked ? "Unload.tscn" : "Explosion.tscn");

    protected override MonsterMoveStateMachine GenerateMoveStateMachine()
    {
        var charge = SingleTargetAttack(Charge, () => 14,
            presentation: attack => EnemyVisuals.Attack(attack, FamilyVisuals.Directory, 19, "Crash", "Charge"));
        var guard = new MoveState("GUARD_MOVE", _ => CreatureCmd.GainBlock(Creature, 10, ValueProp.Unpowered, null),
            new DefendIntent());
        charge.FollowUpState = guard;
        guard.FollowUpState = charge;
        return new MonsterMoveStateMachine([charge, guard], charge);
    }

    public override Task AfterAttack(PlayerChoiceContext choiceContext, AttackCommand command)
    {
        if (command.Attacker == Creature && IsPerformingMove && NextMove.Id == Charge && FullyBlocked(command))
            _blocked = true;
        return Task.CompletedTask;
    }

    public override async Task AfterDeath(PlayerChoiceContext choiceContext, Creature creature, CardModel? source,
        bool wasRemovalPrevented, float deathAnimLength)
    {
        if (creature != Creature || wasRemovalPrevented || !_blocked || _unloaded) return;
        _unloaded = true;
        // Die_2 emits OnAttack at frame 20. Finish deploying before the last enemy is removed.
        await Cmd.CustomScaledWait(20f / 30f, 20f / 30f);
        var soldier = ModelDb.Monster<FamilySoldier>();
        await DeployOnDeath(soldier, soldier, soldier);
    }
}
