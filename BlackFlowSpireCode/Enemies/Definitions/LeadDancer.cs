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
public sealed class LeadDancer : HiddenPerformer
{
    public override string SourceEnemyId => "enemy_10035_cnvdnc_2";
    public override EnemyRank Rank => EnemyRank.Elite;
    public override LocString Title => ModLocalization.CreateLocString("ENEMIES.LEAD_DANCER.name");
    public override int MinInitialHp => 58;
    public override int MaxInitialHp => MinInitialHp;
    public override bool HasDeathSfx => false;

    protected override int Burn => 350;
    protected override MoveState HiddenMove() =>
        SingleTargetAttack("DANCE_MOVE", () => 6, presentation: a => a.WithAttackerAnim("Attack", 0.4f));
    protected override MoveState Counter() =>
        AllTargetAttack("COUNTER_MOVE", 9, a => a.WithAttackerAnim("Attack", 0.4f), additionalIntents: [new DebuffIntent()]);
}
