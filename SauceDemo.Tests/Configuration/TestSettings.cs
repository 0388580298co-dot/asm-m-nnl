using Microsoft.Extensions.Configuration;
namespace SauceDemo.Tests.Configuration;
public sealed class TestSettings
{
    public string BaseUrl { get; init; } = "https://www.saucedemo.com/";
    public string Browser { get; init; } = "Chrome";
    public bool Headless { get; init; } = true;
    public int TimeoutSeconds { get; init; } = 12;
    public int PageLoadTimeoutSeconds { get; init; } = 30;
    public static TestSettings Load()
    {
        var configuration = new ConfigurationBuilder().SetBasePath(AppContext.BaseDirectory)
            .AddJsonFile("appsettings.json", optional: false, reloadOnChange: false)
            .AddEnvironmentVariables().Build();
        return configuration.GetSection("TestSettings").Get<TestSettings>()
            ?? throw new InvalidOperationException("Missing TestSettings configuration.");
    }
}