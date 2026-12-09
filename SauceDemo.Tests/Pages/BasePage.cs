using OpenQA.Selenium;
using OpenQA.Selenium.Support.UI;
using SauceDemo.Tests.Configuration;

namespace SauceDemo.Tests.Pages;

/// <summary>
/// Lớp cơ sở cho mọi Page. Mọi thao tác tìm/chờ phần tử đều đi qua WebDriverWait
/// (không dùng bất kỳ lệnh ngủ cố định nào).
/// </summary>
public abstract class BasePage
{
    protected readonly IWebDriver Driver;
    private readonly WebDriverWait _wait;

    protected BasePage(IWebDriver driver, TestSettings settings)
    {
        Driver = driver;
        _wait = new WebDriverWait(driver, TimeSpan.FromSeconds(settings.TimeoutSeconds))
        {
            PollingInterval = TimeSpan.FromMilliseconds(250)
        };
        _wait.IgnoreExceptionTypes(typeof(NoSuchElementException), typeof(StaleElementReferenceException));
    }

    protected IWebElement Find(By locator) => _wait.Until(d =>
    {
        var element = d.FindElement(locator);
        return element.Displayed ? element : null;
    });

    protected void Click(By locator) => _wait.Until(d =>
    {
        var element = d.FindElement(locator);
        return element.Displayed && element.Enabled ? element : null;
    }).Click();

    protected void Type(By locator, string value)
    {
        var element = _wait.Until(d =>
        {
            var found = d.FindElement(locator);
            return found.Displayed && found.Enabled ? found : null;
        });
        element.Clear();
        element.SendKeys(value);
    }

    protected string TextOf(By locator) => Find(locator).Text;

    /// <summary>Chờ phần tử xuất hiện; trả về false nếu hết timeout (không ném lỗi).</summary>
    protected bool IsVisible(By locator)
    {
        try { return _wait.Until(d => d.FindElement(locator).Displayed); }
        catch (WebDriverTimeoutException) { return false; }
    }

    /// <summary>Chờ URL chứa một đoạn (dùng cho tình huống chuyển trang chậm).</summary>
    protected bool WaitForUrlContains(string fragment)
    {
        try { return _wait.Until(d => d.Url.Contains(fragment, StringComparison.OrdinalIgnoreCase)); }
        catch (WebDriverTimeoutException) { return false; }
    }
}
