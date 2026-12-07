using Microsoft.Extensions.Caching.Memory;
using System.Security.Claims;

namespace ReplicaWebApp;

public class LoginSessions(IMemoryCache cache)
{
    private const string ClaimName = "replica_session";
    public static readonly TimeSpan Lifetime = TimeSpan.FromDays(7);

    public Claim Create()
    {
        var key = Guid.NewGuid().ToString("N");
        cache.Set("session:" + key, true, Lifetime);
        return new Claim(ClaimName, key);
    }

    public bool Active(ClaimsPrincipal? principal)
        => principal?.FindFirstValue(ClaimName) is string key
            && cache.TryGetValue("session:" + key, out _);

    public void End(ClaimsPrincipal principal)
    {
        if (principal.FindFirstValue(ClaimName) is string key)
            cache.Remove("session:" + key);
    }
}
