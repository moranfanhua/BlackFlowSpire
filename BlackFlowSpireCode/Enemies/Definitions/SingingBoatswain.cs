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
using MegaCrit.Sts2.Core.MonsterMoves.Intents;
using MegaCrit.Sts2.Core.MonsterMoves.MonsterMoveStateMachine;
using MegaCrit.Sts2.Core.Nodes.Combat;
using MegaCrit.Sts2.Core.ValueProps;
using STS2RitsuLib.Interop.AutoRegistration;

namespace BlackFlowSpire.Enemies.Definitions;

[RegisterMonster]
public sealed class SingingBoatswain : BlackFlowSpireEnemyModel
{
    public override string SourceEnemyId => "enemy_10049_pcaptn_2";
    public override EnemyRank Rank => EnemyRank.Elite;
    public override LocString Title => ModLocalization.CreateLocString("ENEMIES.SINGING_BOATSWAIN.name");
    public override int MinInitialHp => 88;
    public override int MaxInitialHp => MinInitialHp;
    public override bool HasDeathSfx => false;

    protected override MonsterMoveStateMachine GenerateMoveStateMachine()
    {
        async Task Recruit(IReadOnlyList<Creature> _)
        {
            await CreatureCmd.TriggerAnim(Creature, "Skill", 0.5f);
            for (var i = 0; i < 2 && CombatState.Enemies.Count(c => c.IsAlive && c.Monster is VeteranSailor) < 4; i++)
                await Summon<VeteranSailor>();
        }

        var opening = new MoveState("OPEN_MOVE", Recruit, new SummonIntent());
        var recruit = new MoveState("RECRUIT_MOVE", Recruit, new SummonIntent());
        MoveState Song(string id) => AllTargetAttack(id, 8, a => a.WithAttackerAnim("Attack", 16f / 30f));
        var verse = Song("VERSE_MOVE");
        var chorus = Song("CHORUS_MOVE");
        var encore = Song("ENCORE_MOVE");
        opening.FollowUpState = chorus;
        recruit.FollowUpState = verse;
        verse.FollowUpState = chorus;
        chorus.FollowUpState = encore;
        encore.FollowUpState = recruit;
        return new MonsterMoveStateMachine([opening, recruit, verse, chorus, encore], opening);
    }

    public override async Task AfterAttack(PlayerChoiceContext context, AttackCommand command)
    {
        if (!Creature.IsAlive || command.Attacker?.Monster is not (VeteranSailor or AdventureSailor) ||
            CombatState.Enemies.FirstOrDefault(c => c.IsAlive && c.Monster is SingingBoatswain) != Creature) return;
        foreach (var victim in command.Results.SelectMany(h => h).Where(r => r.UnblockedDamage > 0)
                     .Select(r => r.Receiver).Where(c => c.Player != null && c.IsAlive).Distinct())
            await BlackFlowSpireElementalInjuryPower.Inflict<ErosionInjuryPower>(context, victim, 1, Creature);
    }
}
