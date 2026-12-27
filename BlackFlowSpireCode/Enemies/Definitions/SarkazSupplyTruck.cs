using BlackFlowSpire.Abstract.Combat;
using BlackFlowSpire.Powers;
using BlackFlowSpire.Ui.Common;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.MonsterMoves.Intents;
using MegaCrit.Sts2.Core.MonsterMoves.MonsterMoveStateMachine;
using MegaCrit.Sts2.Core.ValueProps;
using STS2RitsuLib.Interop.AutoRegistration;

namespace BlackFlowSpire.Enemies.Definitions;

[RegisterMonster]
public sealed class SarkazSupplyTruck : BlackFlowSpireEnemyModel
{
    public override string SourceEnemyId => "enemy_1224_dsuply_2";
    public override EnemyRank Rank => EnemyRank.Elite;
    public override LocString Title => ModLocalization.CreateLocString("ENEMIES.SARKAZ_SUPPLY_TRUCK.name");
    public override int MinInitialHp => 56;
    public override int MaxInitialHp => MinInitialHp;
    public override bool HasDeathSfx => false;

    public override float DeathAnimLengthOverride => 25f / 30f;

    public override Task AfterAddedToRoom() =>
        PowerCmd.Apply<RebirthSupportPower>(new ThrowingPlayerChoiceContext(), Creature, 1, Creature, null);

    protected override MonsterMoveStateMachine GenerateMoveStateMachine()
    {
        var support = new MoveState("SUPPORT_MOVE", async _ =>
        {
            foreach (var ally in CombatState.Enemies.Where(MercifulTouch.IsReborn).OrderBy(c => c.CombatId))
                await CreatureCmd.GainBlock(ally, 8, ValueProp.Unpowered, null);
        }, new DefendIntent());
        var ram = SingleTargetAttack("RAM_MOVE", () => 10, presentation: a => a.WithAttackerAnim("Attack", 13f / 30f));
        support.FollowUpState = ram;
        ram.FollowUpState = support;
        return new MonsterMoveStateMachine([support, ram], support);
    }
}
