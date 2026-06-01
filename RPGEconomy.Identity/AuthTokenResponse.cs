namespace RPGEconomy.Identity;

public sealed record AuthTokenResponse(string AccessToken, string TokenType, DateTime ExpiresAtUtc);
