using NUnit.Framework;
using SauceDemo.Tests.Configuration;
using SauceDemo.Tests.Infrastructure;
using SauceDemo.Tests.Pages;
namespace SauceDemo.Tests.Tests;
[TestFixture]
public sealed class PurchaseFlowTests : BaseTest
{
    [Test]
    public void StandardUser_CanLoginAndAddProductToCart()
    {
        var login = new LoginPage(Driver, Settings);
        login.Open(Settings.BaseUrl);
        login.Login(TestUsers.StandardUser, TestUsers.SharedPassword);
        var inventory = new InventoryPage(Driver, Settings);
        Assert.That(inventory.IsLoaded, Is.True, "User should be redirected to Products page.");
        inventory.AddFirstProductToCart();
        Assert.That(inventory.CartCount, Is.EqualTo("1"));
        inventory.OpenCart();
        var cart = new CartPage(Driver, Settings);
        Assert.That(cart.IsLoaded, Is.True);
        Assert.That(cart.HasAtLeastOneItem, Is.True);
    }
}