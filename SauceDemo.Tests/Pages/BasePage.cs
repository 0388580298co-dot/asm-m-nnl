using OpenQA.Selenium;
using OpenQA.Selenium.Support.UI;
using SauceDemo.Tests.Configuration;
namespace SauceDemo.Tests.Pages;
public abstract class BasePage
{
    protected readonly IWebDriver Driver;
    private readonly WebDriverWait _wait;
    protected BasePage(IWebDriver driver, TestSettings settings)
    {
        Driver = driver;
        _wait = new WebDriverWait(driver, TimeSpan.FromSeconds(settings.TimeoutSeconds));
    }
    protected IWebElement Find(By locator) => _wait.Until(d =>
    {
        var element = d.FindElement(locator);
        return element.Displayed && element.Enabled ? element : null;
    });
    protected void Click(By locator) => Find(locator).Click();
    protected void Type(By locator, string value)
    {
        var element = Find(locator);
        element.Clear();
        element.SendKeys(value);
    }
    protected string TextOf(By locator) => Find(locator).Text;
    protected bool IsVisible(By locator)
    {
        try { return _wait.Until(d => d.FindElement(locator).Displayed); }
        catch (WebDriverTimeoutException) { return false; }
        catch (NoSuchElementException) { return false; }
    }
}