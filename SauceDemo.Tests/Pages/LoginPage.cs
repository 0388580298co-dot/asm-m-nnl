using OpenQA.Selenium;
using SauceDemo.Tests.Configuration;
namespace SauceDemo.Tests.Pages;
public sealed class LoginPage : BasePage
{
    private readonly By _username = By.Id("user-name");
    private readonly By _password = By.Id("password");
    private readonly By _loginButton = By.Id("login-button");
    private readonly By _errorMessage = By.CssSelector("[data-test='error']");
    public LoginPage(IWebDriver driver, TestSettings settings) : base(driver, settings) { }
    public void Open(string baseUrl) => Driver.Navigate().GoToUrl(baseUrl);
    public void Login(string username, string password)
    {
        Type(_username, username);
        Type(_password, password);
        Click(_loginButton);
    }
    /// <summary>Đăng nhập và chờ (tường minh) tới khi URL chuyển sang trang inventory.</summary>
    public bool LoginAndWaitForInventory(string username, string password)
    {
        Login(username, password);
        return WaitForUrlContains("inventory.html");
    }

    public string ErrorMessage => TextOf(_errorMessage);
    public bool HasError => IsVisible(_errorMessage);
}