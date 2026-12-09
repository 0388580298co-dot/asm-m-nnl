using System.Text.Json;
using NUnit.Framework;
using SauceDemo.Tests.Infrastructure;
using SauceDemo.Tests.Pages;
using SauceDemo.Tests.TestData;

namespace SauceDemo.Tests.Tests;

[TestFixture]
public sealed class LoginDataDrivenTests : BaseTest
{
    private static List<LoginCase> LoadAll()
    {
        var path = Path.Combine(AppContext.BaseDirectory, "TestData", "login-cases.json");
        return JsonSerializer.Deserialize<List<LoginCase>>(File.ReadAllText(path),
            new JsonSerializerOptions { PropertyNameCaseInsensitive = true }) ?? [];
    }

    private static IEnumerable<TestCaseData> Cases(bool success) =>
        LoadAll().Where(c => c.ExpectSuccess == success)
                 .Select(c => new TestCaseData(c).SetName($"Login_{c.Category}_{c.Description.Replace(' ', '_')}"));

    public static IEnumerable<TestCaseData> SuccessCases() => Cases(true);
    public static IEnumerable<TestCaseData> RejectedCases() => Cases(false);

    [TestCaseSource(nameof(SuccessCases))]
    public void ValidCredentials_ShouldReachProductsPage(LoginCase testCase)
    {
        var login = new LoginPage(Driver, Settings);
        login.Open(Settings.BaseUrl);

        Assert.That(login.LoginAndWaitForInventory(testCase.EffectiveUsername, testCase.Password), Is.True,
            "URL should change to the inventory page.");
        var inventory = new InventoryPage(Driver, Settings);
        Assert.That(inventory.IsLoaded, Is.True, "Products page title should be visible.");
        Assert.That(inventory.HasProducts, Is.True, "At least one product should be listed.");
    }

    [TestCaseSource(nameof(RejectedCases))]
    public void InvalidCredentials_ShouldShowExpectedError(LoginCase testCase)
    {
        var login = new LoginPage(Driver, Settings);
        login.Open(Settings.BaseUrl);
        login.Login(testCase.EffectiveUsername, testCase.Password);

        Assert.That(login.HasError, Is.True, "An error message should appear for invalid credentials.");
        Assert.That(login.ErrorMessage, Does.Contain(testCase.ExpectedMessage));
    }
}
