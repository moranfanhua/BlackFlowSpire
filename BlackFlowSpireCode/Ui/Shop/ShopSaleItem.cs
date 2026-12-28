using BlackFlowSpire.Map.Presentation;
using BlackFlowSpire.Parts.Runtime;
using BlackFlowSpire.Parts;
using BlackFlowSpire.Persistence;
using BlackFlowSpire.Ui.Common;
using BlackFlowSpire.Ui.Parts;
using Godot;
using MegaCrit.Sts2.Core.Runs;

namespace BlackFlowSpire.Ui.Shop;

internal sealed record ShopSaleItem(int Id, string Title, string Description, string IconId,
    string Category, int Gold, int Uses = 0, int MaxUses = 0, bool Loaded = false, int? Activations = null, int OriginalAppraisal = BlackFlowSpirePartService.FixedSaleOriginium)
{
    public int Appraisal => Gold / BlackFlowSpirePartService.GoldPerOriginium;

    public string BatchDescription => MaxUses > 0
        ? BlackFlowSpireText.Get("UI.SHOP.batch_movement_description", ("Description", Description), ("Count", Uses))
        : Activations.HasValue ? BlackFlowSpireText.Get("UI.SHOP.batch_activation_description", ("Description", Description), ("Count", Activations.Value))
        : Description;
    public static IReadOnlyList<ShopSaleItem> Get(RunState state)
    {
        var engine = BlackFlowSpireGenerationService.GetEngine(state);
        var map = BlackFlowSpireGenerationService.GetActiveMap(state);
        var fixedPrice = BlackFlowSpirePartService.SaleGold(map);
        return engine.Parts.Select(part => new ShopSaleItem(part.Id, PartsUi.Title(part.Kind),
                PartsUi.Description(part.Kind), BlackFlowSpireShopParts.IconId(part.Kind), "processed",
                fixedPrice, part.RemainingUses, BlackFlowSpireProcessedParts.Get(part.Kind).Uses, engine.LoadedPartId == part.Id))
            .Concat(engine.NaturalParts.Select(part => new ShopSaleItem(part.Id, PartsUi.NaturalTitle(part.Kind),
                PartsUi.NaturalDescription(part.Kind), BlackFlowSpireShopParts.IconId(part.Kind), "natural", BlackFlowSpireNaturalService.SaleGold(part, map),
                OriginalAppraisal: BlackFlowSpireNaturalParts.Get(part.Kind).BaseAppraisal)))
            .Concat(engine.ConceptParts.Select(part => new ShopSaleItem(part.Id, PartsUi.ConceptTitle(part.Kind),
                PartsUi.ConceptDescription(part.Kind), BlackFlowSpireShopParts.IconId(part.Kind), "concept", fixedPrice,
                Activations: part.RemainingActivations)))
            .OrderBy(part => part.Id).ToArray();
    }

    public void Bind(Button button)
    {
        ModLocalization.BindStaticText(button);
        button.GetNode<TextureRect>("Artwork").Texture = ResourceLoader.Load<Texture2D>($"res://BlackFlowSpire/Images/Parts/{IconId}.png");
        button.Call("bind_item", Title, Gold, true, true, false, true);
        button.Call("bind_part", Category, Uses, MaxUses, Loaded);
    }
}
