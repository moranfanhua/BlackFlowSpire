using BlackFlowSpire.Abstract.Combat;
using BlackFlowSpire.Powers;
using BlackFlowSpire.Ui.Common;
using Godot;
using MegaCrit.Sts2.Core.Commands;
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
public class StreetPilot : BlackFlowSpireEnemyModel
{
    internal const float FlightHeight = 53;
    private const string Bomb = "BOMB_MOVE", Join = "JOIN_MOVE", Volley = "VOLLEY_MOVE";
    private Creature? _partner;

    internal static Creature? PartnerOf(Creature groundUnit) => groundUnit.CombatState?.Enemies
        .FirstOrDefault(c => c.IsAlive && c.Monster is StreetPilot pilot && pilot._partner == groundUnit);

    public override string SourceEnemyId => "enemy_1347_fyshp_2";
    public override EnemyRank Rank => EnemyRank.Elite;
    public override LocString Title => ModLocalization.CreateLocString("ENEMIES.STREET_PILOT.name");
    public override int MinInitialHp => 32;
    public override int MaxInitialHp => MinInitialHp;
    public override bool HasDeathSfx => false;

    public override Task AfterAddedToRoom() => TakeOff();

    protected Task TakeOff() =>
        PowerCmd.Apply<FlightPower>(new ThrowingPlayerChoiceContext(), Creature, 1, Creature, null);

    protected void SetForm(string prefix, float offset)
    {
        if (Creature.GetCreatureNode() is not { } node || node.Visuals.Body is not EnemyBody body) return;
        body.SetForm(prefix);
        EnemyVisuals.SetAnchorOffset(node, Vector2.Up * offset);
    }

    private Creature? AvailablePartner => CombatState.Enemies
        .Where(c => c is { IsHittable: true, Monster: FitnessOperator } && PartnerOf(c) == null)
        .OrderBy(c => c.CombatId).FirstOrDefault();

    protected override MonsterMoveStateMachine GenerateMoveStateMachine()
    {
        var bomb = SingleTargetAttack(Bomb, () => 8,
            presentation: attack => attack.WithAttackerAnim("Attack", 15f / 30f));
        var join = new MoveState(Join, _ =>
        {
            _partner = AvailablePartner;
            if (_partner != null) SetForm("C_", 155);
            return Task.CompletedTask;
        }, new BuffIntent());
        var volley = SingleTargetAttack(Volley, () => 6, hits: 2,
            presentation: attack => attack.WithAttackerAnim("Attack", 16f / 30f).OnlyPlayAnimOnce());
        var find = new ConditionalBranchState("FIND_OPERATOR");
        find.AddState(join, () => AvailablePartner != null);
        find.AddState(bomb, () => true);
        var paired = new ConditionalBranchState("CHECK_OPERATOR");
        paired.AddState(volley, () => _partner?.IsAlive == true);
        paired.AddState(bomb, () => true);
        bomb.FollowUpState = find;
        join.FollowUpState = volley.FollowUpState = paired;
        return new MonsterMoveStateMachine([bomb, join, volley, find, paired], bomb);
    }

    public override Task AfterDeath(PlayerChoiceContext choiceContext, Creature creature, CardModel? source,
        bool wasRemovalPrevented, float deathAnimLength)
    {
        if (wasRemovalPrevented || !Creature.IsAlive || creature.Monster is not FitnessOperator)
            return Task.CompletedTask;
        if (_partner == creature)
        {
            _partner = null;
            SetForm("", 0);
        }
        if ((NextMove.Id == Volley && _partner == null || NextMove.Id == Join && AvailablePartner == null)
            && MoveStateMachine?.States.GetValueOrDefault(Bomb) is MoveState bomb)
            SetMoveImmediate(bomb, forceTransition: true);
        return Task.CompletedTask;
    }
}
