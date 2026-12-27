using BlackFlowSpire.Abstract.Combat;
using BlackFlowSpire.Powers;
using BlackFlowSpire.Ui.Common;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.MonsterMoves.Intents;
using MegaCrit.Sts2.Core.MonsterMoves.MonsterMoveStateMachine;
using MegaCrit.Sts2.Core.ValueProps;
using STS2RitsuLib.Interop.AutoRegistration;

namespace BlackFlowSpire.Enemies.Definitions;

[RegisterMonster]
public sealed class AnvilDrone : BlackFlowSpireEnemyModel
{
    public override string SourceEnemyId => "enemy_1146_defspd";
    public override EnemyRank Rank => EnemyRank.Normal;
    public override LocString Title => ModLocalization.CreateLocString("ENEMIES.ANVIL_DRONE.name");
    public override int MinInitialHp => 26;
    public override int MaxInitialHp => MinInitialHp;
    public override bool HasDeathSfx => false;

    internal override bool RetreatWhenAlone => true;

    public override Task AfterAddedToRoom() =>
        PowerCmd.Apply<FlightPower>(new ThrowingPlayerChoiceContext(), Creature, 1, Creature, null);

    protected override MonsterMoveStateMachine GenerateMoveStateMachine()
    {
        var support = new MoveState("SUPPORT_MOVE", async _ =>
        {
            var allies = CombatState.Enemies.Where(c => c != Creature && c.IsHittable)
                .OrderByDescending(c => c.MaxHp - c.CurrentHp).ThenBy(c => c.CombatId).Take(2).ToArray();
            foreach (var ally in allies)
            {
                if (ally.CurrentHp < ally.MaxHp) await CreatureCmd.Heal(ally, 4);
                await CreatureCmd.GainBlock(ally, 6, ValueProp.Unpowered, null);
            }
        }, new HealIntent(), new DefendIntent());
        support.FollowUpState = support;
        return new MonsterMoveStateMachine([support], support);
    }
}
