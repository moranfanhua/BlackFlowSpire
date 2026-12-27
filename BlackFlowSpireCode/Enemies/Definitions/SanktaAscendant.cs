using BlackFlowSpire.Abstract.Combat;
using BlackFlowSpire.Combat;
using BlackFlowSpire.Powers;
using BlackFlowSpire.Ui.Common;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Commands.Builders;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.MonsterMoves.Intents;
using MegaCrit.Sts2.Core.MonsterMoves.MonsterMoveStateMachine;
using MegaCrit.Sts2.Core.Nodes.Combat;
using MegaCrit.Sts2.Core.ValueProps;
using STS2RitsuLib.Interop.AutoRegistration;

namespace BlackFlowSpire.Enemies.Definitions;

[RegisterMonster]
public sealed class SanktaAscendant : SanktaBeast
{
    public override string SourceEnemyId => "enemy_10085_hllevi_2";
    public override EnemyRank Rank => EnemyRank.Elite;
    public override LocString Title => ModLocalization.CreateLocString("ENEMIES.SANKTA_ASCENDANT.name");
    public override int MinInitialHp => 82;
    public override int MaxInitialHp => MinInitialHp;
    public override bool HasDeathSfx => false;

    protected override MonsterMoveStateMachine GenerateMoveStateMachine()
    {
        var pray = new MoveState("PRAY_MOVE", async _ =>
        {
            var allies = CombatState.Enemies.Where(c => c.IsAlive && c.Monster is IEnemyAmmoReceiver receiver &&
                c.GetPowerAmount<EnemyAmmoPower>() < receiver.AmmoCapacity).OrderBy(c => c.CombatId).Take(2).ToArray();
            foreach (var ally in allies)
                if (ally.Monster is IEnemyAmmoReceiver receiver) await receiver.SupplyAmmo(Creature);
        }, new PrayerIntent());
        var wave = AllTargetAttack("WAVE_MOVE", 12, a => a.WithAttackerAnim("Skill", 1f));
        pray.FollowUpState = wave;
        wave.FollowUpState = pray;
        return new MonsterMoveStateMachine([pray, wave], pray);
    }

    private sealed class PrayerIntent : BuffIntent
    {
        protected override LocString GetIntentDescription(IEnumerable<Creature> targets, Creature owner) =>
            ModLocalization.CreateLocString("ENEMIES.SANKTA_ASCENDANT.pray");
    }
}
