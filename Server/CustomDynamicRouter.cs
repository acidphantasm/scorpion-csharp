using SPTarkov.DI.Annotations;
using SPTarkov.Server.Core.Callbacks;
using SPTarkov.Server.Core.DI;
using SPTarkov.Server.Core.Generators;
using SPTarkov.Server.Core.Models.Eft.Common;
using SPTarkov.Server.Core.Models.Eft.Common.Tables;
using SPTarkov.Server.Core.Models.Utils;
using SPTarkov.Server.Core.Services;
using SPTarkov.Server.Core.Utils;

namespace _scorpion;

[Injectable(TypePriority = OnLoadOrder.PostDBModLoader + 2)]
public class CustomDynamicRouter : DynamicRouter
{
    private static TraderCallbacks _traderCallbacks;
    private static DatabaseService _databaseService;
    private static RagfairOfferGenerator _ragfairOfferGenerator;
    private static RandomUtil _randomUtil;
    private static ModConfig _modConfig;

    public CustomDynamicRouter(
        JsonUtil jsonUtil,
        TraderCallbacks traderCallbacks,
        ISptLogger<CustomDynamicRouter> logger,
        DatabaseService databaseService,
        RagfairOfferGenerator ragfairOfferGenerator,
        RandomUtil randomUtil) : base(
        jsonUtil,
        GetCustomRoutes()
    )
    {
        _traderCallbacks = traderCallbacks;
        _databaseService = databaseService;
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
                async (url, info, sessionId, output) =>
                {
                    var traderAssortItems = _databaseService.GetTrader("6688d464bc40c867f60e7d7e").Assort.Items;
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