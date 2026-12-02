using OpenQA.Selenium;
using SauceDemo.Tests.Configuration;
namespace SauceDemo.Tests.Pages;
public sealed class CartPage : BasePage
{
    private readonly By _title = By.CssSelector("[data-test='title']");
    private readonly By _cartItem = By.CssSelector("[data-test='inventory-item']");
    public CartPage(IWebDriver driver, TestSettings settings) : base(driver, settings) { }
    public bool IsLoaded => IsVisible(_title) && TextOf(_title) == "Your Cart";
    public bool HasAtLeastOneItem => IsVisible(_cartItem);
}