using BlackFlowSpire.Collectibles.Runtime;
using BlackFlowSpire.Collectibles;
using BlackFlowSpire.Map.Generation;
using BlackFlowSpire.Multiplayer;
using BlackFlowSpire.Parts;
using BlackFlowSpire.Persistence;
using BlackFlowSpire.Ui.Common;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Rewards;
using MegaCrit.Sts2.Core.Rooms;
using MegaCrit.Sts2.Core.Runs;
using STS2RitsuLib.Combat.Rewards;

namespace BlackFlowSpire.Combat;

internal sealed class BlackFlowSpireCollectibleReward(Player player, BlackFlowSpireCollectible item, bool isCursed = false,
    ExtraDropSource source = ExtraDropSource.None) : ModCustomReward(player)
{
    internal ExtraDropSource Source => source;
    private static ModRewardDefinition _definition = null!;

    private static ModRewardDefinition _cursedDefinition = null!;
    internal bool IsCursed => isCursed;
    private string CollectibleId => item.Id;
    internal string EffectText => item.Description;
    public override RewardType ModRewardType => (IsCursed ? _cursedDefinition : _definition).RewardType;
    public override int RewardsSetIndex => 3;
    public override LocString Description => ModLocalization.CreateLocString(item.TextKey + ".name");
    protected override string RewardIconPath => item.IconPath;
    protected override IEnumerable<IHoverTip> ExtraHoverTips =>
        [new HoverTip(Description, ModLocalization.CreateLocString(item.TextKey + ".desc"))];

    internal static void Register()
    {
        _definition = RegisterStyle(":Collectible", false);
        _cursedDefinition = RegisterStyle(":CursedCollectible", true);
    }

    private static ModRewardDefinition RegisterStyle(string suffix, bool isCursed) =>
        ModRewardRegistry.Register(Entry.ModId + suffix,
            (_, owner, json) =>
            {
                var data = BattleRewardData.Read(json);
                var item = BlackFlowSpireCollectibleCatalog.Find(data.Id)
                    ?? throw new InvalidDataException("Missing forest collectible reward.");
                return new BlackFlowSpireCollectibleReward(owner, item, isCursed, data.Source);
            });

    public override string ToModRewardJson() => new BattleRewardData(item.Id, Source).Serialize();
    public override void MarkContentAsSeen() { }

    protected override async Task<bool> OnSelect()
    {
        var run = (RunState)Player.RunState;
        var map = BlackFlowSpireGenerationService.GetOrGenerate(run);
        BlackFlowSpireGenerationService.GrantCollectible(run, map, item);
        await BlackFlowSpireCollectibleService.SettleGold(run, map, replicated: TeamSync.IsOnline);
        TeamSync.Publish(run);
        return true;
    }

    internal static HashSet<string> Excluded(BlackFlowSpireEngineInventory inventory, IEnumerable<Reward> rewards) =>
        inventory.Collectibles.OwnedIds
            .Concat(inventory.PendingConceptRewards.SelectMany(reward => reward.CollectibleIds))
            .Concat(rewards.SelectMany(reward => reward is LinkedRewardSet linked ? linked.Rewards : [reward])
                .OfType<BlackFlowSpireCollectibleReward>().Select(reward => reward.CollectibleId))
            .ToHashSet(StringComparer.Ordinal);

    internal static void ReplaceRelics(RunState run, Player player, List<Reward> rewards, AbstractRoom? room)
    {
        if (!rewards.Any(reward => reward is RelicReward)) return;
        // Combat rewards pay into the team inventory once, through the exploration leader's reward set.
        if (room is CombatRoom && TeamSync.IsOnline && player != TeamSync.Owner(run))
        {
            rewards.RemoveAll(reward => reward is RelicReward);
            return;
        }
        var map = BlackFlowSpireGenerationService.GetOrGenerate(run);
        var progress = BlackFlowSpireGenerationService.GetProgress(run);
        var inventory = BlackFlowSpireGenerationService.GetEngine(run);
        var excluded = Excluded(inventory, rewards);
        var random = new StableRandom(map.Seed, map.ActIndex, $"reward-collectibles/{progress.StepsTaken}/{player.NetId}");
        for (var index = 0; index < rewards.Count; index++)
        {
            if (rewards[index] is not RelicReward) continue;
            if (BlackFlowSpireCollectibleRules.Draw(random, excluded, rare: false, battleReward: room is CombatRoom)
                is not { } collectible)
            {
                rewards.RemoveAt(index--);
                continue;
            }
            excluded.Add(collectible.Id);
            rewards[index] = new BlackFlowSpireCollectibleReward(player, collectible);
        }
    }
}
