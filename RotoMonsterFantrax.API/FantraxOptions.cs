namespace RotoMonsterFantrax.API;

public class FantraxOptions
{
    public const string SectionName = "Fantrax";

    public string ApiKey { get; set; } = "";

    public string LocalIp { get; set; } = "";

    public List<string> FantraxHosts { get; set; } = new() { "www.fantrax.com", "fantrax.com" };

    public string IpCheckUrl { get; set; } = "https://checkip.amazonaws.com";

    public int TimeoutSeconds { get; set; } = 60;

    public string UserAgent { get; set; } = "Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/131.0.0.0 Safari/537.36";
}
