using NUnit.Framework;
using SauceDemo.Tests.Infrastructure;
using SauceDemo.Tests.Pages;
namespace SauceDemo.Tests.Tests;
[TestFixture]
public sealed class SmokeTests : BaseTest
{
    [Test]
    public void HomePage_ShouldHaveExpectedTitle()
    {
        new LoginPage(Driver, Settings).Open(Settings.BaseUrl);
        Assert.That(Driver.Title, Is.EqualTo("Swag Labs"));
    }
}