using OpenQA.Selenium;
using OpenQA.Selenium.Chrome;
using SauceDemo.Tests.Configuration;
namespace SauceDemo.Tests.Infrastructure;
public static class DriverFactory
{
    public static IWebDriver Create(TestSettings settings)
    {
        if (!settings.Browser.Equals("Chrome", StringComparison.OrdinalIgnoreCase))
            throw new NotSupportedException($"Browser '{settings.Browser}' is not supported. Use Chrome.");
        var options = new ChromeOptions();
        options.AddArgument("--window-size=1920,1080");
        options.AddArgument("--disable-notifications");
        options.AddArgument("--no-sandbox");
        options.AddArgument("--disable-dev-shm-usage");
        // Tắt popup "đổi mật khẩu / lưu mật khẩu" của Chrome có thể che phần tử.
        options.AddUserProfilePreference("credentials_enable_service", false);
        options.AddUserProfilePreference("profile.password_manager_enabled", false);
        options.AddUserProfilePreference("profile.password_manager_leak_detection", false);
        if (settings.Headless) options.AddArgument("--headless=new");
        var driver = new ChromeDriver(options);
        driver.Manage().Timeouts().PageLoad = TimeSpan.FromSeconds(settings.PageLoadTimeoutSeconds);
        driver.Manage().Window.Size = new System.Drawing.Size(1920, 1080);
        return driver;
    }
}