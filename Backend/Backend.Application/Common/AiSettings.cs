namespace Backend.Application.Common;

public class AiSettings
{
    public bool Enabled { get; set; } = true;
    public string DefaultModel { get; set; } = "gemini-2.0-flash";
    public int TimeoutSeconds { get; set; } = 20;
    public int MaxRetries { get; set; } = 2;
    public int UserDailyLimit { get; set; } = 60;
    public decimal GlobalDailyCostLimitUsd { get; set; } = 50m;
}
