using BlackFlowSpire.RecruitSets;
using static BlackFlowSpire.Parts.BlackFlowSpireShopOfferKind;

namespace BlackFlowSpire.Tests;

public sealed class RecruitSetTests
{
    [Fact]
    public void FixedSetsNeverRollOrGrantATemporarySlot()
    {
        var sets = RecruitSetRegistry.All;
        Assert.Equal(6, sets.Count);
        Assert.Equal([AttackPack, AttackPack, ColorlessPack], sets[1].Tickets);
        Assert.Equal([AttackPack, AttackPack, SkillPack], sets[2].Tickets);
        Assert.Equal([AttackPack, SkillPack, PowerPack], sets[3].Tickets);
        Assert.Equal([AttackPack, PowerPack, ColorlessPack], sets[4].Tickets);
        Assert.Equal([SkillPack, SkillPack, PowerPack], sets[5].Tickets);
        foreach (var set in sets.Values.Where(s => !s.Random))
        {
            var roll = RecruitSetRegistry.Roll(set, [], [], _ => throw new InvalidOperationException());
            Assert.Equal(set.Tickets, roll.Tickets);
            Assert.Equal(-1, roll.TemporarySlot);
        }
    }

    [Fact]
    public void FreeChoiceAllowsDuplicatesAndGuaranteesAnEligibleVoucherInAnySlot()
    {
        var set = RecruitSetRegistry.All[6];
        Assert.True(set.Random);
        for (int slot = 0; slot < 3; slot++)
        {
            var roll = RecruitSetRegistry.Roll(set, [AttackPack, PowerPack], [PowerPack], count => count == 3 ? slot : 0);
            Assert.Equal(slot, roll.TemporarySlot);
            Assert.Equal(PowerPack, roll.Tickets[slot]);
            Assert.Equal(2, roll.Tickets.Count(k => k == AttackPack));
        }
    }
}
