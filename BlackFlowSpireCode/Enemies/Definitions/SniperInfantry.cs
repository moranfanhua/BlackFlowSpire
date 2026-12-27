using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Models.Cards;
using BlackFlowSpire.BattleGauges.Definitions;
using BlackFlowSpire.BattleEnvironments.Definitions;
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
public sealed class SniperInfantry : BlackFlowSpireEnemyModel
{
    public override string SourceEnemyId => "enemy_1047_sagent";
    public override EnemyRank Rank => EnemyRank.Normal;
    public override LocString Title => ModLocalization.CreateLocString("ENEMIES.SNIPER_INFANTRY.name");
    public override int MinInitialHp => 36;
    public override int MaxInitialHp => MinInitialHp;
    public override bool HasDeathSfx => false;

    protected override MonsterMoveStateMachine GenerateMoveStateMachine()
    {
        var shot = SingleTargetAttack("SHOT_MOVE", () => 7, hits: 1, presentation: a => a.WithAttackerAnim("Attack", 0.35f));
        var second = SingleTargetAttack("SECOND_MOVE", () => 7, hits: 1, presentation: a => a.WithAttackerAnim("Attack", 0.35f));
        var snipe = SingleTargetAttack("SNIPE_MOVE", () => 11, hits: 1, presentation: a => a.WithAttackerAnim("Skill", 0.35f), additionalIntents: [new StatusIntent(1)]);
        shot.FollowUpState = second;
        second.FollowUpState = snipe;
        snipe.FollowUpState = shot;
        return new MonsterMoveStateMachine([shot, second, snipe], shot);
    }

    public override async Task AfterAttack(PlayerChoiceContext context, AttackCommand command)
    {
        if (command.Attacker == Creature && NextMove.Id == "SNIPE_MOVE" && command.SingleTarget is { IsPlayer: true, IsAlive: true } target)
            await CardPileCmd.AddToCombatAndPreview<Dazed>(target, PileType.Draw, 1, null, CardPilePosition.Random);
    }
}
