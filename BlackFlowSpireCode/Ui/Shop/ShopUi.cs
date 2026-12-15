using BlackFlowSpire.Multiplayer;
using BlackFlowSpire.Parts.Runtime;
using BlackFlowSpire.Runtime;
using BlackFlowSpire.Shop;
using Godot;
using MegaCrit.Sts2.Core.Nodes.Rooms;
using MegaCrit.Sts2.Core.Nodes.Screens.ScreenContext;
using MegaCrit.Sts2.Core.Runs;

namespace BlackFlowSpire.Ui.Shop;

internal static class ShopUi
{
    private const string ControllerName = "BlackFlowSpireShop";
    public static BlackFlowSpireShopController? Find(NMerchantRoom room) => room.GetNodeOrNull<BlackFlowSpireShopController>(ControllerName);

    public static void Attach(NMerchantRoom room)
    {
        BlackFlowSpireNaturalService.TraderRefreshHandler ??= RefreshFromNaturalSale;
        if (Find(room) is { } existing)
        {
            existing.Show();
            return;
        }
        if (TeamSync.IsOnline && BlackFlowSpireRuntime.State is { } state)
            foreach (var player in state.Players)
                ShopInventory.Prepare(RunManager.Instance.MerchantSynchronizer.GetInventoryFor(player));
        foreach (var child in room.GetChildren().OfType<CanvasItem>()) child.Hide();
        room.AddChild(new BlackFlowSpireShopController(room) { Name = ControllerName });
        ActiveScreenContext.Instance.Update();
    }

    private static Task<bool> RefreshFromNaturalSale(RunState state) =>
        ReferenceEquals(BlackFlowSpireRuntime.State, state) && NMerchantRoom.Instance is { } room && Find(room) is { } shop
            ? shop.RefreshFromNaturalSale() : Task.FromResult(false);
}
