using NUnit.Framework;
using SauceDemo.Tests.Configuration;
using SauceDemo.Tests.Infrastructure;
using SauceDemo.Tests.Pages;

namespace SauceDemo.Tests.Tests;

/// <summary>
/// Y3 — tình huống thực tế: performance_glitch_user bị trễ vài giây khi đăng nhập / chuyển trang.
/// Test chỉ ổn định nhờ chờ tường minh (WebDriverWait), không cần ngủ cố định.
/// </summary>
[TestFixture]
public sealed class PerformanceGlitchTests : BaseTest
{
    [Test]
    public void SlowUser_LoginStillReachesProductsAndCanAddToCart()
    {
        var login = new LoginPage(Driver, Settings);
        login.Open(Settings.BaseUrl);

        Assert.That(login.LoginAndWaitForInventory(TestUsers.PerformanceGlitchUser, TestUsers.SharedPassword), Is.True,
            "Page transition is delayed but must complete within the explicit wait timeout.");

        var inventory = new InventoryPage(Driver, Settings);
        Assert.That(inventory.IsLoaded, Is.True);
        inventory.AddFirstProductToCart();
        Assert.That(inventory.CartCount, Is.EqualTo("1"));
    }
}
