using Microsoft.JSInterop;
using RPGEconomy.UI.Models;

namespace RPGEconomy.UI.Services;

public sealed class AuthState
{
    private const string TokenKey = "rpgeconomy.accessToken";
    private const string EmailKey = "rpgeconomy.email";
    private const string ExpiresKey = "rpgeconomy.expiresAtUtc";
    private readonly IJSRuntime _jsRuntime;

    public AuthState(IJSRuntime jsRuntime)
        => _jsRuntime = jsRuntime;

    public event Action? Changed;

    public string? AccessToken { get; private set; }
    public string? Email { get; private set; }
    public DateTime? ExpiresAtUtc { get; private set; }

    public bool IsAuthenticated =>
        !string.IsNullOrWhiteSpace(AccessToken) &&
        ExpiresAtUtc is { } expiresAtUtc &&
        expiresAtUtc > DateTime.UtcNow;

    public async Task InitializeAsync()
    {
        AccessToken = await _jsRuntime.InvokeAsync<string?>("localStorage.getItem", TokenKey);
        Email = await _jsRuntime.InvokeAsync<string?>("localStorage.getItem", EmailKey);

        var expires = await _jsRuntime.InvokeAsync<string?>("localStorage.getItem", ExpiresKey);
        ExpiresAtUtc = DateTime.TryParse(expires, out var parsed) ? parsed : null;

        if (!IsAuthenticated)
            await ClearAsync(notify: false);

        Changed?.Invoke();
    }

    public async Task SignInAsync(string email, AuthTokenResponse token)
    {
        AccessToken = token.AccessToken;
        Email = email;
        ExpiresAtUtc = token.ExpiresAtUtc;

        await _jsRuntime.InvokeVoidAsync("localStorage.setItem", TokenKey, token.AccessToken);
        await _jsRuntime.InvokeVoidAsync("localStorage.setItem", EmailKey, email);
        await _jsRuntime.InvokeVoidAsync("localStorage.setItem", ExpiresKey, token.ExpiresAtUtc.ToString("O"));

        Changed?.Invoke();
    }

    public Task SignOutAsync() => ClearAsync(notify: true);

    private async Task ClearAsync(bool notify)
    {
        AccessToken = null;
        Email = null;
        ExpiresAtUtc = null;

        await _jsRuntime.InvokeVoidAsync("localStorage.removeItem", TokenKey);
        await _jsRuntime.InvokeVoidAsync("localStorage.removeItem", EmailKey);
        await _jsRuntime.InvokeVoidAsync("localStorage.removeItem", ExpiresKey);

        if (notify)
            Changed?.Invoke();
    }
}
