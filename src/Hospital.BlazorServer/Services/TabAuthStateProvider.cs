using System.Security.Claims;
using Hospital.BlazorServer.Components.Pages;
using Hospital.BlazorServer.Models;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.AspNetCore.Components.Server.ProtectedBrowserStorage;
using Microsoft.AspNetCore.Identity.Data;

namespace Hospital.BlazorServer.Services;

public sealed class TabAuthStateProvider(ProtectedSessionStorage sessionStorage)
    : AuthenticationStateProvider
{
    private const string StorageKey = "clinic_tab_auth_session";
    private ClaimsPrincipal _currentUser = new(new ClaimsIdentity());

    public override async Task<AuthenticationState> GetAuthenticationStateAsync()
    {
        try
        {
            var stored = await sessionStorage.GetAsync<TabSessionData>(StorageKey);
            if (stored.Success && stored.Value is { } data &&
                data.ExpiresAtUtc > DateTimeOffset.UtcNow &&
                !string.IsNullOrWhiteSpace(data.Token))
            {
                _currentUser = BuildPrincipal(data);
                return new AuthenticationState(_currentUser);
            }
        }
        catch
        {
            // Trong lúc prerender tĩnh lần đầu, JS interop chưa sẵn sàng nên trả về chưa đăng nhập
        }

        _currentUser = new ClaimsPrincipal(new ClaimsIdentity());
        return new AuthenticationState(_currentUser);
    }

    public async Task SignInAsync(
    int userId,
    string userName,
    string token,
    DateTimeOffset expiresAtUtc,
    IEnumerable<string> roles,
    IEnumerable<string> permissions)
    {
        var data = new TabSessionData
        {
            UserId = userId,
            UserName = userName,
            Token = token,
            ExpiresAtUtc = expiresAtUtc,
            Roles = roles.ToList(),
            Permissions = permissions.ToList()
        };

        await sessionStorage.SetAsync(StorageKey, data);
        _currentUser = BuildPrincipal(data);
        NotifyAuthenticationStateChanged(
            Task.FromResult(new AuthenticationState(_currentUser)));
    }


    public async Task SignOutAsync()
    {
        try
        {
            await sessionStorage.DeleteAsync(StorageKey);
        }
        catch { }

        _currentUser = new ClaimsPrincipal(new ClaimsIdentity());
        NotifyAuthenticationStateChanged(Task.FromResult(new AuthenticationState(_currentUser)));
    }

    private static ClaimsPrincipal BuildPrincipal(TabSessionData data)
    {
        var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, data.UserId.ToString()),
            new(ClaimTypes.Name, data.UserName),
            new("access_token", data.Token),
            new("jwt_expires_at", data.ExpiresAtUtc.ToString("O"))
        };

        foreach (var role in data.Roles)
            claims.Add(new Claim(ClaimTypes.Role, role));

        foreach (var perm in data.Permissions)
            claims.Add(new Claim("permission", perm));

        return new ClaimsPrincipal(new ClaimsIdentity(claims, "TabSessionAuth"));
    }

    public sealed class TabSessionData
    {
        public int UserId { get; set; }
        public string UserName { get; set; } = "";
        public string Token { get; set; } = "";
        public DateTimeOffset ExpiresAtUtc { get; set; }
        public List<string> Roles { get; set; } = [];
        public List<string> Permissions { get; set; } = [];
    }
}
