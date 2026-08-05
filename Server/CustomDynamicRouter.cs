using SPTarkov.Common.Models.Logging;
using SPTarkov.DI.Annotations;
using SPTarkov.Server.Core.Callbacks;
using SPTarkov.Server.Core.DI;
using SPTarkov.Server.Core.Generators.Ragfair;
using SPTarkov.Server.Core.Models.Eft.Common;
using SPTarkov.Server.Core.Models.Eft.Common.Tables;
using SPTarkov.Server.Core.Models.Spt.Tables;
using SPTarkov.Server.Core.Utils;

namespace _scorpion;

[Injectable(TypePriority = OnLoadOrder.Routers)]
public class CustomDynamicRouter : DynamicRouter
{
    private static TraderCallbacks _traderCallbacks = null!;
    private static TradersTable _tradersTable = null!;
    private static RagfairOfferGenerator _ragfairOfferGenerator = null!;
    private static RandomUtil _randomUtil = null!;
    private static ModConfig _modConfig = null!;

    public CustomDynamicRouter(
        JsonUtil jsonUtil,
        TraderCallbacks traderCallbacks,
        ISptLogger<CustomDynamicRouter> logger,
        TradersTable tradersTable,
        RagfairOfferGenerator ragfairOfferGenerator,
        RandomUtil randomUtil) : base(
        jsonUtil,
        GetCustomRoutes()
    )
    {
        _traderCallbacks = traderCallbacks;
        _tradersTable = tradersTable;
        _ragfairOfferGenerator = ragfairOfferGenerator;
        _randomUtil = randomUtil;
    }

    public void PassConfig(ModConfig config)
    {
        _modConfig = config;
    }

    private static List<RouteAction> GetCustomRoutes()
    {
        return
        [
            new RouteAction<EmptyRequestData>(
                "/client/trading/api/getTraderAssort/6688d464bc40c867f60e7d7e",
                async (url, info, sessionId, output, cancellationToken) =>
                {
                    var traderAssortItems = _tradersTable.GetTrader("6688d464bc40c867f60e7d7e").Assort.Items;
                    var updateFleaOffers = _modConfig.AddTraderToFlea;
                    
                    if (_modConfig.RandomizeBuyRestriction) RandomizeBuyRestriction(traderAssortItems);
                    if (_modConfig.RandomizeStockAvailable) RandomizeStockAvailable(traderAssortItems);
                    if (updateFleaOffers) _ragfairOfferGenerator.GenerateFleaOffersForTrader("6688d464bc40c867f60e7d7e");
                    
                    return await _traderCallbacks.GetAssort(url, info, sessionId);
                })
        ];
    }

    private static void RandomizeBuyRestriction(List<Item> assortItems)
    {
        foreach (var item in assortItems)
        {
            var newMax = _randomUtil.RandInt(1, 10);
            item.Upd.BuyRestrictionMax = newMax;
        }
    }
    
    private static void RandomizeStockAvailable(List<Item> assortItems)
    {
        foreach (var item in assortItems)
        {
            item.Upd.UnlimitedCount = false;
            item.Upd.StackObjectsCount = 25;

            var isOutOfStock = _randomUtil.GetChance100(_modConfig.OutOfStockChance);
            if (isOutOfStock)
            {
                item.Upd.StackObjectsCount = 0;
            }
            else
            {
                var newStockCount = _randomUtil.RandInt(1, 25);
                item.Upd.StackObjectsCount = newStockCount;
            }
        }
    }
}
