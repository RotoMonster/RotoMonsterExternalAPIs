namespace RotoMonsterFantrax.API;

public class ApiKeyOptions
{
    public const string SectionName = "ApiKeys";

    public string HeaderName { get; set; } = "X-API-Key";

    public Dictionary<string, string> Clients { get; set; } = new();

    public List<string> AnonymousPaths { get; set; } = new() { "/health" };
}
