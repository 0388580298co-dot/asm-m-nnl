using OpenQA.Selenium;
using SauceDemo.Tests.Configuration;
namespace SauceDemo.Tests.Pages;
public sealed class InventoryPage : BasePage
{
    private readonly By _title = By.CssSelector("[data-test='title']");
    private readonly By _firstAddButton = By.CssSelector("[data-test^='add-to-cart-']");
    private readonly By _cartLink = By.ClassName("shopping_cart_link");
    private readonly By _cartBadge = By.ClassName("shopping_cart_badge");
    public InventoryPage(IWebDriver driver, TestSettings settings) : base(driver, settings) { }
    private readonly By _inventoryItem = By.CssSelector("[data-test='inventory-item']");

    public bool HasProducts => IsVisible(_inventoryItem);
    public bool IsLoaded => IsVisible(_title) && TextOf(_title) == "Products";
    public void AddFirstProductToCart() => Click(_firstAddButton);
    public string CartCount => TextOf(_cartBadge);
    public void OpenCart() => Click(_cartLink);
}