using NUnit.Framework;
using NUnit.Framework.Interfaces;
using OpenQA.Selenium;
using SauceDemo.Tests.Configuration;
namespace SauceDemo.Tests.Infrastructure;
[Parallelizable(ParallelScope.Fixtures)]
public abstract class BaseTest
{
    protected IWebDriver Driver { get; private set; } = null!;
    protected TestSettings Settings { get; private set; } = null!;
    [SetUp]
    public void SetUp()
    {
        Settings = TestSettings.Load();
        Driver = DriverFactory.Create(Settings);
        TestContext.Progress.WriteLine($"[{DateTime.Now:HH:mm:ss.fff}] START {TestContext.CurrentContext.Test.Name}");
    }
    [TearDown]
    public void TearDown()
    {
        try
        {
            if (TestContext.CurrentContext.Result.Outcome.Status == TestStatus.Failed && Driver is not null)
            {
                var directory = Path.Combine(TestContext.CurrentContext.WorkDirectory, "screenshots");
                Directory.CreateDirectory(directory);
                var safeName = string.Concat(TestContext.CurrentContext.Test.Name.Select(c =>
                    Path.GetInvalidFileNameChars().Contains(c) ? '_' : c));
                var path = Path.Combine(directory, $"{safeName}_{DateTime.UtcNow:yyyyMMdd_HHmmss}.png");
                if (Driver is ITakesScreenshot screenshotDriver) screenshotDriver.GetScreenshot().SaveAsFile(path);
                TestContext.AddTestAttachment(path, "Failure screenshot");
                TestContext.Progress.WriteLine($"Failure screenshot: {path}");
            }
        }
        finally
        {
            Driver?.Quit();
            Driver?.Dispose();
            TestContext.Progress.WriteLine($"[{DateTime.Now:HH:mm:ss.fff}] END   {TestContext.CurrentContext.Test.Name} => {TestContext.CurrentContext.Result.Outcome.Status}");
        }
    }
}