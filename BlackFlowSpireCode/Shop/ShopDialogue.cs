namespace BlackFlowSpire.Shop;

internal enum ShopDialogueGroup
{
    Browse, RecruitTicket, Relic, ActiveTool, Scrap,
    BankEntry, BankInvest, BankFaulty, BankWithdrawal, BankRewardUnlock,
    OuterNormal, OuterReward, FightBoss,
    Processed, Natural, Concept, SeedEntry, SeedConfirm,
    Purchase, SaleMode, SaleSelection, SaleComplete
}

// Original shopDialogData groups. Unimplemented shop systems keep their own
// groups so their dialogue can be connected without mixing unrelated lines.
internal sealed class ShopDialogue
{
    private readonly Dictionary<ShopDialogueGroup, Queue<int>> _remaining = [];
    private readonly Dictionary<ShopDialogueGroup, int> _last = [];

    public string Next(ShopDialogueGroup group, bool secret = false)
    {
        var (key, count) = secret ? group switch
        {
            ShopDialogueGroup.Processed => ("BUY_SELECT_SCRAP_MOVE", 5),
            ShopDialogueGroup.Natural => ("BUY_SELECT_SCRAP_GOODS", 5),
            ShopDialogueGroup.Concept => ("BUY_SELECT_SCRAP_PASSIVE", 3),
            ShopDialogueGroup.Purchase => ("BUY_CONFIRM", 3),
            ShopDialogueGroup.SaleMode => ("RECYCLE_CHANGE", 3),
            ShopDialogueGroup.SaleSelection => ("RECYCLE_SELECT", 3),
            ShopDialogueGroup.SaleComplete => ("RECYCLE_CONFIRM", 3),
            ShopDialogueGroup.SeedEntry => ("SEED_ENTRY", 3),
            ShopDialogueGroup.SeedConfirm => ("SEED_CONFIRM", 3),
            _ => ("BUY_SELECT", 8)
        } : group switch
        {
            ShopDialogueGroup.Browse => ("BUY_SELECT.NONE", 11),
            ShopDialogueGroup.RecruitTicket => ("BUY_SELECT.RECRUIT_TICKET", 11),
            ShopDialogueGroup.Relic => ("BUY_SELECT.RELIC", 11),
            ShopDialogueGroup.ActiveTool => ("BUY_SELECT.ACTIVE_TOOL", 3),
            ShopDialogueGroup.Scrap => ("BUY_SELECT.SCRAP", 3),
            ShopDialogueGroup.BankEntry => ("BANK_ENTRY.NONE", 3),
            ShopDialogueGroup.BankInvest => ("BANK_INVEST.NONE", 2),
            ShopDialogueGroup.BankFaulty => ("BANK_FAULTY.NONE", 4),
            ShopDialogueGroup.BankWithdrawal => ("BANK_WITHDRAWAL.NONE", 3),
            ShopDialogueGroup.BankRewardUnlock => ("BANK_REWARD_UNLOCK.NONE", 4),
            ShopDialogueGroup.OuterNormal => ("OUTER_NORMAL.NONE", 4),
            ShopDialogueGroup.OuterReward => ("OUTER_REWARD.NONE", 1),
            ShopDialogueGroup.FightBoss => ("FIGHT_BOSS.NONE", 4),
            ShopDialogueGroup.Purchase => ("BUY_CONFIRM.NONE", 3),
            ShopDialogueGroup.SaleMode => ("RECYCLE_CHANGE.NONE", 3),
            ShopDialogueGroup.SaleSelection => ("RECYCLE_SELECT.NONE", 3),
            ShopDialogueGroup.SaleComplete => ("RECYCLE_CONFIRM.NONE", 3),
            _ => throw new ArgumentOutOfRangeException(nameof(group), group, null)
        };
        if (!_remaining.TryGetValue(group, out var remaining) || remaining.Count == 0)
        {
            var indices = Enumerable.Range(0, count).ToArray();
            // Cosmetic randomness must not advance the shop/card/part RNG streams.
            Random.Shared.Shuffle(indices);
            if (count > 1 && _last.TryGetValue(group, out var last) && indices[0] == last)
                (indices[0], indices[1]) = (indices[1], indices[0]);
            _remaining[group] = remaining = new Queue<int>(indices);
        }
        var index = remaining.Dequeue();
        _last[group] = index;
        return (secret ? "UI.SECRET_SHOP.DIALOGUE." : "UI.SHOP.DIALOGUE.") + key + "." + index.ToString("D2", System.Globalization.CultureInfo.InvariantCulture);
    }
}
