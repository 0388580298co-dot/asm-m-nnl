using NUnit.Framework;
using SauceDemo.Tests.Configuration;
using SauceDemo.Tests.Infrastructure;
using SauceDemo.Tests.Pages;
namespace SauceDemo.Tests.Tests;
[TestFixture]
public sealed class CheckoutFlowTests : BaseTest
{
    [Test]
    public void StandardUser_CanCompleteCheckout()
    {
        var login = new LoginPage(Driver, Settings);
        login.Open(Settings.BaseUrl);
        login.Login(TestUsers.StandardUser, TestUsers.SharedPassword);
        var inventory = new InventoryPage(Driver, Settings);
        Assert.That(inventory.IsLoaded, Is.True);
        inventory.AddFirstProductToCart();
        inventory.OpenCart();
        var cart = new CartPage(Driver, Settings);
        Assert.That(cart.HasAtLeastOneItem, Is.True);
        var checkout = new CheckoutPage(Driver, Settings);
        checkout.StartCheckout();
        checkout.EnterCustomerInformation("Test", "Student", "700000");
        checkout.FinishOrder();
        Assert.That(checkout.Confirmation, Is.EqualTo("Thank you for your order!"));
    }
}