namespace Scorpion;

using System.Globalization;
using System.Reflection;
using _scorpion;
using _scorpion.Models;
using Models;
using SPTarkov.DI.Annotations;
using SPTarkov.Server.Core.DI;
using SPTarkov.Server.Core.Helpers.Server;
using SPTarkov.Server.Core.Models.Common;
using SPTarkov.Server.Core.Models.Eft.Common.Tables;
using SPTarkov.Server.Core.Models.Eft.Hideout;
using SPTarkov.Server.Core.Models.Enums;
using SPTarkov.Server.Core.Models.Spt.Config;
using SPTarkov.Server.Core.Models.Spt.Tables;
using SPTarkov.Server.Core.Routers;
using SPTarkov.Server.Core.Utils;
using Path=System.IO.Path;

[Injectable(TypePriority = OnLoadOrder.PostLoad)]
public class Scorpion(
    ModHelper modHelper,
    ImageRouter imageRouter,
    TraderConfig traderConfig,
    RagfairConfig ragfairConfig,
    AddCustomTraderHelper addCustomTraderHelper,
    TemplateTable templateTable,
    LocaleTable localeTable,
    CustomDynamicRouter dynamicRouter,
    JsonUtil jsonUtil,
    ScorpionModConfig config,
    WTTServerCommonLib.WTTServerCommonLib wttCommon) : IOnLoad
{
    public string ScorpionId = "6688d464bc40c867f60e7d7e";
    private string _modPath = string.Empty;

    private static readonly Random _random = new Random();
    
    private List<string> _loadMessage = new List<string>
    {
        "Scorpion has brought his crew into Tarkov",
        "One of us..one of us..one of us",
        "Welcome to the team, you're one of us meow ♡",
        "Call Kenny Loggins because you're in the danger zone",
        "Can I offer you a nice egg in this trying time?",
        "Good news everyone! We have over 100 quests!",
        "Never half-ass two things. Whole-ass one thing.",
        "Thanks for signing up for Cat Facts! You will now receive fun daily facts about CATS!",
        "Thanks for signing up for Dog Facts! You will now receive fun daily facts about DOGS!",
        "A big ball of wibbly wobbly, timey wimey stuff",
        "(╯°□°)╯︵ ┻━┻ ",
        "┬─┬ノ( º _ ºノ)",
        "Treat others how you want to be treated",
        "No act of kindness, no matter how small, is ever wasted",
        "Reticulating Splines...",
        "Unfolding Foldy Chairs...",
        "Pressurizing Fruit Punch Barrel Hydraulics...",
        "Fabricating Imaginary Infrastructure...",
        "We apologize again for the fault in the subtitles. Those responsible for sacking the people who have just been sacked, have been sacked.",
        "Are you suggesting coconuts migrate?",
        "We are now the knights who say ekki-ekki-ekki-pitang-zoom-boing!",
        "Knight jumps queen! Bishop jumps queen! Pawns jump queen!",
        "Hello. My name is Inigo Montoya. You killed my father. Prepare to die.",
        "I spent the last few years building up an immunity to iocane powder.",
        "Rodents Of Unusual Size? I don't think they exist.",
        "Always try to be nice, but never fail to be kind",
        "Never be cruel, never be cowardly",
        "Who do I need to ban? (◣_◢)",
        "This loading message is sponsored by Raid: Shadow Legends"
    };

    public async Task OnLoadAsync(CancellationToken cancellationToken)
    {
        var assembly = Assembly.GetExecutingAssembly();
        _modPath = modHelper.GetAbsolutePathToModFolder(assembly);
        
        BuildTraderAndAssort();
        AddQuestsToDatabase();
        ModdedWeaponCompatibility();

        await wttCommon.CustomQuestZoneService.CreateCustomQuestZones(assembly, Path.Combine("data", "zones"));
        
        var message = _loadMessage[_random.Next(_loadMessage.Count)];
        Console.WriteLine($"[SCORPION] {message}");
    }

    private void BuildTraderAndAssort()
    {
        var traderImagePath = Path.Combine(_modPath, "data", $"{ScorpionId}.jpg");
        var traderBase = jsonUtil.DeserializeFromFile<TraderBase>(Path.Combine(_modPath, "data", "base.json"));
        var traderAssort = jsonUtil.DeserializeFromFile<TraderAssort>(Path.Combine(_modPath, "data", "assort.json"));
        var traderQuestAssort = jsonUtil.DeserializeFromFile<Dictionary<string, Dictionary<MongoId, MongoId>>>(Path.Combine(_modPath, "data","questassort.json"));
        var traderProduction = jsonUtil.DeserializeFromFile<List<HideoutProduction>>(Path.Combine(_modPath, "data", "production.json"));
        var traderQuestImage = Path.Combine(_modPath, "data", "scorpion_questpic.png");
        
        var currentDate = new DateTime(DateTime.Now.Year, DateTime.Now.Month, DateTime.Now.Day);
        if (currentDate is { Month: 3, Day: 1 })
        {
            traderImagePath = Path.Combine(_modPath, "data", $"{ScorpionId}_aprilfools.jpg");
            traderBase.Nickname = "ScorpionXYZ";
            traderBase.Name = "ScorpionXYZ";
        }
        
        traderAssort = AdjustTraderAssort(traderAssort);
        
        imageRouter.AddRoute(traderBase.Avatar.Replace(".jpg", ""), traderImagePath);
        imageRouter.AddRoute($"/files/quest/icon/{Path.GetFileNameWithoutExtension(traderQuestImage)}", traderQuestImage);
        
        addCustomTraderHelper.SetTraderUpdateTime(traderConfig, traderBase, config.TraderRefreshMin, config.TraderRefreshMax);
        ragfairConfig.Traders.TryAdd(traderBase.Id, config.AddTraderToFlea);
        addCustomTraderHelper.AddTraderWithEmptyAssortToDb(traderBase);
        addCustomTraderHelper.OverwriteTraderAssort(traderBase.Id, traderAssort);
        addCustomTraderHelper.OverwriteTraderQuestAssort(traderBase.Id, traderQuestAssort);
        addCustomTraderHelper.AddTraderProductions(traderBase.Id, traderProduction);
        addCustomTraderHelper.AddTraderToLocales(traderBase, "Scorpion", "I'm sellin', what are you buyin'?");
    }

    private TraderAssort AdjustTraderAssort(TraderAssort traderAssort)
    {
        foreach (var kvp in traderAssort.BarterScheme)
        {
            foreach (var barter in kvp.Value)
            {
                foreach (var item in barter)
                {
                    if (item.Template == ItemTpl.MONEY_ROUBLES || 
                        item.Template == ItemTpl.MONEY_DOLLARS ||
                        item.Template == ItemTpl.MONEY_EUROS)
                    {
                        item.Count = Math.Round(item.Count.Value * config.PriceMultiplier);
                    }
                }
            }
        }
        

        if (config.RemoveLoyaltyRestriction)
        {
            foreach (var (item, _) in traderAssort.LoyalLevelItems)
            {
                traderAssort.LoyalLevelItems[item] = 1;
            }
        }
        
        
        return traderAssort;
    }
    private void AddQuestsToDatabase()
    {
        var quests = modHelper.GetJsonDataFromFile<Dictionary<MongoId, Quest>>(Path.Combine(_modPath, "data", "quests"), "Scorpion_quests.json");
        var eventDates = modHelper.GetJsonDataFromFile<Dictionary<MongoId, StartEndDate>>(Path.Combine(_modPath, "data", "eventdates"), "Scorpion_events.json");
        var questDatabase = templateTable.Quests;

        // Add Quests
        foreach (var (questId, questData) in quests)
        {
            var currentDate =  new DateTime(DateTime.Now.Year, DateTime.Now.Month, DateTime.Now.Day);
            if (eventDates.TryGetValue(questId, out var eventDate))
            {
                var startDate = new DateTime(
                    currentDate.Year,
                    eventDate.StartMonth,
                    eventDate.StartDay
                );

                var endDate = new DateTime(
                    currentDate.Year,
                    eventDate.EndMonth,
                    eventDate.EndDay
                );

                var isInRange = false;
                if (endDate < startDate)
                {
                    isInRange = currentDate >= startDate || currentDate <= endDate;
                }
                else
                {
                    isInRange = currentDate >= startDate && currentDate <= endDate;
                }

                if (!config.EventQuestsAlwaysActive && !isInRange)
                {
                    continue;
                }
            }
            questDatabase[questId] = questData;
        }

        // Add Locales
        var localesDirectory = Directory.GetDirectories(Path.Combine(_modPath, "data", "locales"));
        var addedLocales = new List<string>();
        var enFallBack = new Dictionary<string, string>();
        var culture = CultureInfo.CurrentUICulture.Name.ToLowerInvariant();

        foreach (var folder in localesDirectory)
        {
            var locale = Path.GetFileName(folder);
            addedLocales.Add(locale);

            foreach (var file in Directory.GetFiles(folder))
            {
                var questLocaleData = jsonUtil.DeserializeFromFile<Dictionary<string, string>>(file) ?? new Dictionary<string, string>();

                if (locale is "es-mx")
                {
                    addedLocales.Add("es");
                    AddToLocales(questLocaleData, "es");
                }
                if (locale is "zh-CN" or "zh-TW")
                {
                    if (MatchesCulture(culture, locale))
                        AddToLocales(questLocaleData, "ch");
                    continue;
                }
                AddToLocales(questLocaleData, locale);
                
                if (locale == "en")
                {
                    enFallBack = questLocaleData;
                }
            }
        }

        foreach (var (key, value) in localeTable.Global)
        {
            if (!addedLocales.Contains(key))
            {
                AddToLocales(enFallBack, key);
            }
        }
    }

    private bool MatchesCulture(string culture, string localeFile)
    {
        if (culture.StartsWith("zh-cn") || culture.StartsWith("zh-sg") || culture.Contains("hans", StringComparison.OrdinalIgnoreCase))
        {
            if (localeFile == "zh-CN") return true;
        }

        if (culture.StartsWith("zh-tw") || culture.StartsWith("zh-hk") || culture.StartsWith("zh-mo") || culture.Contains("hant", StringComparison.OrdinalIgnoreCase))
        {
            if (localeFile == "zh-TW") return true;
        }

        return false;
    }

    private void AddToLocales(Dictionary<string, string> questLocaleData, string locale)
    {
        var localeDb = localeTable.Global;
        
        if (localeDb.TryGetValue(locale, out var localeDictionary))
        {
            localeDictionary.AddTransformer(localeData =>
            {
                if (localeData is null) return localeData;
                foreach (var (key, value) in questLocaleData)
                {
                    localeData[key] = value;
                }

                return localeData;
            });
        }
    }

    private void ModdedWeaponCompatibility()
    {

        var weaponCompatibility = modHelper.GetJsonDataFromFile<ModdedWeaponCompatibility>(_modPath, "ModdedWeaponCompatibility.json");
        var questTable = templateTable.Quests;
        var quests = questTable.Values.ToList();

        List<Quest> questType;
        List<string> weaponType;

        if (weaponCompatibility.AssaultRifles.Count >= 1)
        {
            weaponType = weaponCompatibility.AssaultRifles;
            questType = quests.Where(x => x.QuestName != null && x.QuestName.Contains("Weapon Proficiency - ARs")).ToList();
            ModdedWeaponPushToArray(questType, weaponType);
        }

        if (weaponCompatibility.SubmachineGuns.Count >= 1)
        {
            weaponType = weaponCompatibility.SubmachineGuns;
            questType = quests.Where(x => x.QuestName != null && x.QuestName.Contains("Weapon Proficiency - SMGs")).ToList();
            ModdedWeaponPushToArray(questType, weaponType);
        }

        if (weaponCompatibility.Snipers.Count >= 1)
        {
            weaponType = weaponCompatibility.Snipers;
            questType = quests.Where(x => x.QuestName != null && x.QuestName.Contains("Weapon Proficiency - Snipers")).ToList();
            ModdedWeaponPushToArray(questType, weaponType);
        }

        if (weaponCompatibility.Marksman.Count >= 1)
        {
            weaponType = weaponCompatibility.Marksman;
            questType = quests.Where(x => x.QuestName != null && x.QuestName.Contains("Weapon Proficiency - Marksman")).ToList();
            ModdedWeaponPushToArray(questType, weaponType);
        }

        if (weaponCompatibility.Shotguns.Count >= 1)
        {
            weaponType = weaponCompatibility.Shotguns;
            questType = quests.Where(x => x.QuestName != null && x.QuestName.Contains("Weapon Proficiency - Shotguns")).ToList();
            ModdedWeaponPushToArray(questType, weaponType);
        }

        if (weaponCompatibility.Pistols.Count >= 1)
        {
            weaponType = weaponCompatibility.Pistols;
            questType = quests.Where(x => x.QuestName != null && x.QuestName.Contains("Weapon Proficiency - Pistols")).ToList();
            ModdedWeaponPushToArray(questType, weaponType);
        }

        if (weaponCompatibility.LargeMachineGuns.Count >= 1)
        {
            weaponType = weaponCompatibility.LargeMachineGuns;
            questType = quests.Where(x => x.QuestName != null && x.QuestName.Contains("Weapon Proficiency - LMGs")).ToList();
            ModdedWeaponPushToArray(questType, weaponType);
        }

        if (weaponCompatibility.Carbines.Count >= 1)
        {
            weaponType = weaponCompatibility.Carbines;
            questType = quests.Where(x => x.QuestName != null && x.QuestName.Contains("Weapon Proficiency - Carbines")).ToList();
            ModdedWeaponPushToArray(questType, weaponType);
        }

        if (weaponCompatibility.Melee.Count >= 1)
        {
            weaponType = weaponCompatibility.Melee;
            questType = quests.Where(x => x.QuestName != null && x.QuestName.Contains("Weapon Proficiency - Melee")).ToList();
            ModdedWeaponPushToArray(questType, weaponType);
        }

        if (weaponCompatibility.Explosives.Count >= 1)
        {
            weaponType = weaponCompatibility.Explosives;
            questType = quests.Where(x => x.QuestName != null && x.QuestName.Contains("Weapon Proficiency - Explosives")).ToList();
            ModdedWeaponPushToArray(questType, weaponType);
        }
    }
    
    private void ModdedWeaponPushToArray(List<Quest> questTable, List<string> weaponType)
    {
        foreach (var quest in questTable)
        {
            foreach (var condition in quest.Conditions.AvailableForFinish)
            {
                foreach (var counterCondition in condition.Counter.Conditions)
                {
                    foreach (var id in weaponType)
                    {
                        counterCondition.Weapon.Add(id);
                    }
                }
            }
        }
    }
}