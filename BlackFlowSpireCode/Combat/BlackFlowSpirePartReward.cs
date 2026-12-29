using BlackFlowSpire.Map.Presentation;
using BlackFlowSpire.Parts.Runtime;
using BlackFlowSpire.Parts;
using BlackFlowSpire.Persistence;
using BlackFlowSpire.Ui.Common;
using BlackFlowSpire.Ui.Parts;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Rewards;
using MegaCrit.Sts2.Core.Runs;
using STS2RitsuLib.Combat.Rewards;

namespace BlackFlowSpire.Combat;

internal sealed class BlackFlowSpirePartReward(Player player, BlackFlowSpireShopPartDefinition part,
    ExtraDropSource source = ExtraDropSource.None) : ModCustomReward(player)
{
    internal ExtraDropSource Source => source;
    private static ModRewardDefinition _definition = null!;

    public override RewardType ModRewardType => _definition.RewardType;
    public override int RewardsSetIndex => 4;
    public override LocString Description => ModLocalization.CreateLocString(BlackFlowSpireText.PartKey(part.Id) + ".name");
    protected override string RewardIconPath => $"res://BlackFlowSpire/Images/Parts/{part.Id}.png";
    internal string ArtPath => RewardIconPath;
    internal string Category => part.Processed.HasValue ? "processed" : part.Natural.HasValue ? "natural" : "concept";
    internal int InitialUses => part.Processed is { } processed ? BlackFlowSpireProcessedParts.Get(processed).Uses : 0;
    internal int Appraisal => part.Natural is { } natural ? BlackFlowSpireNaturalParts.Get(natural).BaseAppraisal : BlackFlowSpirePartService.FixedSaleOriginium;
    internal string EffectText => part.Processed is { } processed ? PartsUi.Description(processed)
        : part.Natural is { } natural ? PartsUi.NaturalDescription(natural)
        : PartsUi.ConceptDescription(part.Concept!.Value);
    protected override IEnumerable<IHoverTip> ExtraHoverTips => [new HoverTip(Description, EffectText)];

    internal static void Register() => _definition = ModRewardRegistry.Register(Entry.ModId + ":EnginePart",
        (_, owner, json) =>
        {
            var data = BattleRewardData.Read(json);
            return new BlackFlowSpirePartReward(owner, BlackFlowSpireShopParts.Get(data.Id), data.Source);
        });

    public override string ToModRewardJson() => new BattleRewardData(part.Id, Source).Serialize();
    public override void MarkContentAsSeen() { }

    protected override Task<bool> OnSelect()
    {
        var run = (RunState)Player.RunState;
        BlackFlowSpireGenerationService.ModifyEngine(run, part.Grant);
        return Task.FromResult(true);
    }
}
