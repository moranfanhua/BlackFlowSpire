using BlackFlowSpire.Abstract.Combat;
using BlackFlowSpire.Ui.Common;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Models;
using STS2RitsuLib.Interop.AutoRegistration;

namespace BlackFlowSpire.Enemies.Definitions;

[RegisterMonster]
public sealed class WitheredAbsorber : WitheredDevourer
{
    public override string SourceEnemyId => "enemy_1271_nhkodo_2";
    public override EnemyRank Rank => EnemyRank.Elite;
    public override LocString Title => ModLocalization.CreateLocString("ENEMIES.WITHERED_ABSORBER.name");
    public override int MinInitialHp => 76;

    protected override int Armor => 20;
    protected override int Damage => 16;
    protected override PileType ReturnPile => PileType.Discard;

    protected override IEnumerable<CardModel> Candidates(Player player) =>
        player.PlayerCombatState!.DiscardPile.Cards.Where(c => c.Type == CardType.Attack).TakeLast(2);
}
