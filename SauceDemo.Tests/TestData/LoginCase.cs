namespace SauceDemo.Tests.TestData;

public sealed class LoginCase
{
    /// <summary>normal | boundary | error</summary>
    public string Category { get; set; } = "";
    public string Description { get; set; } = "";
    public string Username { get; set; } = "";
    public string Password { get; set; } = "";
    public bool ExpectSuccess { get; set; }
    public string ExpectedMessage { get; set; } = "";
    /// <summary>Nếu > 0 thì Username được lặp 'a' đúng số ký tự này (ca biên độ dài).</summary>
    public int GenerateUsernameLength { get; set; }

    public string EffectiveUsername => GenerateUsernameLength > 0 ? new string('a', GenerateUsernameLength) : Username;
}
