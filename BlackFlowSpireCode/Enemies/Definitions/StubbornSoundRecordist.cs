using BlackFlowSpire.Abstract.Combat;
using BlackFlowSpire.Powers;
using BlackFlowSpire.Ui.Common;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Commands.Builders;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.MonsterMoves.MonsterMoveStateMachine;
using STS2RitsuLib.Interop.AutoRegistration;

namespace BlackFlowSpire.Enemies.Definitions;

[RegisterMonster]
public sealed class StubbornSoundRecordist : BlackFlowSpireEnemyModel
{
    public override string SourceEnemyId => "enemy_10094_crstf_2";
    public override EnemyRank Rank => EnemyRank.Normal;
    public override LocString Title => ModLocalization.CreateLocString("ENEMIES.STUBBORN_SOUND_RECORDIST.name");
    public override int MinInitialHp => 40;
    public override int MaxInitialHp => MinInitialHp;
    public override bool HasDeathSfx => false;
    public override float DeathAnimLengthOverride => 1f;

    public override Task AfterAddedToRoom() =>
        PowerCmd.Apply<CameraFocusPower>(new ThrowingPlayerChoiceContext(), Creature, 1, Creature, null);

    protected override MonsterMoveStateMachine GenerateMoveStateMachine()
    {
        static void Animate(AttackCommand attack) => attack.WithAttackerAnim("Attack", 11f / 30f);
        var record = SingleTargetAttack("RECORD_MOVE", () => 7, presentation: Animate);
        var amplify = AllTargetAttack("AMPLIFY_MOVE", 9, Animate);
        record.FollowUpState = amplify;
        amplify.FollowUpState = record;
        return new MonsterMoveStateMachine([record, amplify], record);
    }

    public override async Task AfterAttack(PlayerChoiceContext choiceContext, AttackCommand command)
    {
        if (command.Attacker != Creature || !IsPerformingMove || CameraFocusPower.InFrame(Creature)) return;
        var players = command.Results.SelectMany(hit => hit).Where(r => r.UnblockedDamage > 0)
            .Select(r => r.Receiver).Where(c => c.IsPlayer && c.IsAlive).Distinct().OrderBy(c => c.CombatId);
        foreach (var player in players)
            await BlackFlowSpireElementalInjuryPower.Inflict<NervousInjuryPower>(choiceContext, player, 1, Creature);
    }
}
