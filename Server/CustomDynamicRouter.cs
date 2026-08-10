namespace Scorpion;

using Models;
using SPTarkov.Common.Models.Logging;
using SPTarkov.DI.Annotations;
using SPTarkov.Server.Core.Callbacks;
using SPTarkov.Server.Core.DI;
using SPTarkov.Server.Core.Generators.Ragfair;
using SPTarkov.Server.Core.Models.Eft.Common;
using SPTarkov.Server.Core.Models.Eft.Common.Tables;
using SPTarkov.Server.Core.Models.Spt.Tables;
using SPTarkov.Server.Core.Utils;

[Injectable(TypePriority = OnLoadOrder.Routers - 1)]
public class CustomDynamicRouter : DynamicRouter
{
    private static TraderCallbacks _traderCallbacks = null!;
    private static TradersTable _tradersTable = null!;
    private static RagfairOfferGenerator _ragfairOfferGenerator = null!;
    private static RandomUtil _randomUtil = null!;
    private static ScorpionModConfig _modConfig = null!;

    public CustomDynamicRouter(
        JsonUtil jsonUtil,
        TraderCallbacks traderCallbacks,
        ISptLogger<CustomDynamicRouter> logger,
        TradersTable tradersTable,
        RagfairOfferGenerator ragfairOfferGenerator,
        RandomUtil randomUtil,
        ScorpionModConfig modConfig) : base(
        jsonUtil,
        GetCustomRoutes()
    )
    {
        _traderCallbacks = traderCallbacks;
        _tradersTable = tradersTable;
        _ragfairOfferGenerator = ragfairOfferGenerator;
        _randomUtil = randomUtil;
        _modConfig = modConfig;
    }

    private static List<RouteAction> GetCustomRoutes()
    {
        return
        [
            new RouteAction<EmptyRequestData>(
                "/client/trading/api/getTraderAssort/6688d464bc40c867f60e7d7e",
                async (url, info, sessionId, output, token) =>
                {
                    var traderAssortItems = _tradersTable.GetTrader("6688d464bc40c867f60e7d7e")?.Assort.Items;
                    var updateFleaOffers = _modConfig.AddTraderToFlea;
                    
                    if (_modConfig.RandomizeBuyRestriction)
                        if (traderAssortItems != null)
                            RandomizeBuyRestriction(traderAssortItems);
                    
                    if (_modConfig.RandomizeStockAvailable)
                        if (traderAssortItems != null)
                            RandomizeStockAvailable(traderAssortItems);
                    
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
            item.Upd ??= new Upd();
            item.Upd.BuyRestrictionMax = newMax;
        }
    }
    
    private static void RandomizeStockAvailable(List<Item> assortItems)
    {
        foreach (var item in assortItems)
        {
            item.Upd ??= new Upd();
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