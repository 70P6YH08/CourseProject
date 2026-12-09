using ReplicaWebApp;
using Microsoft.AspNetCore.RateLimiting;
using System.Threading.RateLimiting;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Components.Server.Circuits;
using ReplicaLibrary.Extensions;
using ReplicaWebApp.Components;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddReplicaServices(builder.Configuration);

builder.Services.AddSingleton<LoginSessions>();
builder.Services.AddScoped<ChatConnection>();
builder.Services.AddScoped<CircuitHandler>(sp =>
    sp.GetRequiredService<ChatConnection>());
builder.Services.AddSingleton<ChatUpdates>();

builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(options =>
    {
        options.Cookie.Name = "__Host-ReplicaWebChat.Auth";
        options.Cookie.HttpOnly = true;
        options.Cookie.SecurePolicy = CookieSecurePolicy.Always;
        options.Cookie.SameSite = SameSiteMode.Lax;

        options.LoginPath = "/Login";
        options.LogoutPath = "/account/logout";
        options.ExpireTimeSpan = LoginSessions.Lifetime;
        options.SlidingExpiration = false;
        options.Events.OnValidatePrincipal = context =>
        {
            if (!context.HttpContext.RequestServices
                .GetRequiredService<LoginSessions>()
                .Active(context.Principal))
                context.RejectPrincipal();

            return Task.CompletedTask;
        };
        options.AccessDeniedPath = "/Forbidden/";
    });
builder.Services.AddAuthorization();
builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    options.AddPolicy("account", context => RateLimitPartition
        .GetFixedWindowLimiter(context.Connection.RemoteIpAddress?.ToString()
            ?? "local",
        _ => new FixedWindowRateLimiterOptions {
            PermitLimit = 20,
            Window = TimeSpan.FromMinutes(1)
        }));
});

builder.Services.AddCascadingAuthenticationState();

builder.Services.AddRazorComponents()
    .AddInteractiveServerComponents();

var app = builder.Build();

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error", createScopeForErrors: true);
    app.UseHsts();
}
app.UseStatusCodePagesWithReExecute("/not-found", createScopeForStatusCodePages: true);
app.UseHttpsRedirection();

app.UseRateLimiter();
app.UseAuthentication();
app.UseAuthorization();

app.UseAntiforgery();

app.MapAccount();
app.MapStaticAssets();
app.MapRazorComponents<App>()
    .AddInteractiveServerRenderMode();

app.Run();
