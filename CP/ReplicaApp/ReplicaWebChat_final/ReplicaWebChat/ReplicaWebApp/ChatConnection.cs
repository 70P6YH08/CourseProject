using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.AspNetCore.Components.Server.Circuits;
using System.Security.Claims;

namespace ReplicaWebApp
{
    public class ChatConnection(
    AuthenticationStateProvider authenticationProvider,
    LoginSessions sessions,
    NavigationManager navigationManager,
    ChatUpdates updates) : CircuitHandler
    {
        private Guid userId;
        public bool Connected { get; private set; } = true;
        public async Task<bool> IsCurrentAsync()
        {
            var principal = (await authenticationProvider.GetAuthenticationStateAsync()).User;

            if (principal.Identity?.IsAuthenticated != true || sessions.Active(principal))
                return true;

            navigationManager.NavigateTo("/login", forceLoad: true);
            return false;
        }

        public override Func<CircuitInboundActivityContext, Task> CreateInboundActivityHandler(Func<CircuitInboundActivityContext, Task> next)
            => async context =>
            {
                if (await IsCurrentAsync())
                    await next(context);
            };

        public override Task OnConnectionDownAsync(Circuit circuit, CancellationToken token)
        {
            updates.Disconnect(circuit.Id);
            Connected = false;
            return Task.CompletedTask;
        }

        public override async Task OnConnectionUpAsync(Circuit circuit, CancellationToken token)
        {
            Connected = true;

            var principal = (await authenticationProvider.GetAuthenticationStateAsync()).User;
            if (sessions.Active(principal)
                && Guid.TryParse(
                    principal.FindFirst(ClaimTypes.NameIdentifier)?.Value,
                    out userId))
                updates.Connect(circuit.Id, userId);
        }

        public override Task OnCircuitClosedAsync(Circuit circuit, CancellationToken token)
        {
            updates.Disconnect(circuit.Id);
            return Task.CompletedTask;
        }
    }
}
