using BlackFlowSpire.Abstract.Combat;
using BlackFlowSpire.Combat;
using BlackFlowSpire.Powers;
using BlackFlowSpire.Ui.Common;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.MonsterMoves.MonsterMoveStateMachine;
using STS2RitsuLib.Interop.AutoRegistration;

namespace BlackFlowSpire.Enemies.Definitions;

[RegisterMonster]
public sealed class SoloStreetPilot : StreetPilot
{
    public override string SourceEnemyId => "enemy_1347_fyshp_2_b";
    public override EnemyRank Rank => EnemyRank.Elite;
    internal override string PrefabKey => "enemy_1347_fyshp_2";
    public override LocString Title => ModLocalization.CreateLocString("ENEMIES.SOLO_STREET_PILOT.name");
    public override int MinInitialHp => 40;

    protected override MonsterMoveStateMachine GenerateMoveStateMachine()
    {
        var shot = new TargetedAttack(this, "SHOT_MOVE", () => 9, BlackFlowSpireEnemyTargetRule.RandomPlayer, 1,
            attack => attack.WithAttackerAnim("Attack", 15f / 30f), afterSequence: async () =>
            {
                if (!Creature.IsAlive || Creature.GetPower<FlightPower>() != null) return;
                await TakeOff();
                SetForm("", 0);
            });
        var dive = new TargetedAttack(this, "DIVE_MOVE", () => 14, BlackFlowSpireEnemyTargetRule.RandomPlayer, 1,
            attack => attack.WithAttackerAnim("Stun", 1f), afterSequence: async () =>
            {
                if (!Creature.IsAlive) return;
                await PowerCmd.Remove<FlightPower>(Creature);
                SetForm("B_", -FlightHeight);
            });
        shot.FollowUpState = dive;
        dive.FollowUpState = shot;
        return new MonsterMoveStateMachine([shot, dive], shot);
    }
}
