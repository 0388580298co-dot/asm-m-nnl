using OpenQA.Selenium;
using SauceDemo.Tests.Configuration;
namespace SauceDemo.Tests.Pages;
public sealed class CheckoutPage : BasePage
{
    private readonly By _checkoutButton = By.Id("checkout");
    private readonly By _firstName = By.Id("first-name");
    private readonly By _lastName = By.Id("last-name");
    private readonly By _postalCode = By.Id("postal-code");
    private readonly By _continueButton = By.Id("continue");
    private readonly By _finishButton = By.Id("finish");
    private readonly By _completeHeader = By.CssSelector("[data-test='complete-header']");
    public CheckoutPage(IWebDriver driver, TestSettings settings) : base(driver, settings) { }
    public void StartCheckout() => Click(_checkoutButton);
    public void EnterCustomerInformation(string firstName, string lastName, string postalCode)
    {
        Type(_firstName, firstName);
        Type(_lastName, lastName);
        Type(_postalCode, postalCode);
        Click(_continueButton);
    }
    public void FinishOrder() => Click(_finishButton);
    public string Confirmation => TextOf(_completeHeader);
}