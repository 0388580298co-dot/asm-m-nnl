using System.Text.Json;
using NUnit.Framework;
using SauceDemo.Tests.Infrastructure;
using SauceDemo.Tests.Pages;
using SauceDemo.Tests.TestData;
namespace SauceDemo.Tests.Tests;
[TestFixture]
public sealed class LoginDataDrivenTests : BaseTest
{
    public static IEnumerable<TestCaseData> LoginCases()
    {
        var path = Path.Combine(AppContext.BaseDirectory, "TestData", "login-cases.json");
        var json = File.ReadAllText(path);
        var cases = JsonSerializer.Deserialize<List<LoginCase>>(json,
            new JsonSerializerOptions { PropertyNameCaseInsensitive = true }) ?? [];
        foreach (var item in cases)
            yield return new TestCaseData(item).SetName($"Login_rejected_{(string.IsNullOrWhiteSpace(item.Username) ? "empty" : item.Username)}");
    }
    [TestCaseSource(nameof(LoginCases))]
    public void InvalidCredentials_ShouldShowExpectedError(LoginCase testCase)
    {
        var login = new LoginPage(Driver, Settings);
        login.Open(Settings.BaseUrl);
        login.Login(testCase.Username, testCase.Password);
        Assert.That(login.HasError, Is.True, "An error message should appear for invalid credentials.");
        Assert.That(login.ErrorMessage, Does.Contain(testCase.ExpectedMessage));
    }
}