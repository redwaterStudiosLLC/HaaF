namespace HaaF.Web.HaaS;

public sealed class HaaSOptions
{
    public const string SectionName = "HaaS";
    public string BaseUrl { get; set; } = "";
    public string BearerToken { get; set; } = "";
    public string Username { get; set; } = "";
    public string Password { get; set; } = "";
    public int TimeoutSeconds { get; set; } = 20;
    public int MaxEvents { get; set; } = 500;
    public int MaxResponseBytes { get; set; } = 2_000_000;
}
