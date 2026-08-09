namespace Scorpion.Models;

public class ScorpionModConfig 
{
    public double PriceMultiplier { get; set; } = 1.25f;
    public int TraderRefreshMin { get; set; } = 3600;
    public int TraderRefreshMax { get; set; } = 10800;
    public bool AddTraderToFlea { get; set; } = true;
    public bool RemoveLoyaltyRestriction { get; set; } = false;
    public bool RandomizeBuyRestriction { get; set; } = false;
    public bool RandomizeStockAvailable { get; set; } = false;
    public int OutOfStockChance { get; set; } = 25;
    public bool EventQuestsAlwaysActive { get; set; } = false;
}
