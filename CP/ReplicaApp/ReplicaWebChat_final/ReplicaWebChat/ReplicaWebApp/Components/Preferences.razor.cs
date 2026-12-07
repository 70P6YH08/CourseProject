using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;
using ReplicaLibrary.Appearance;
using ReplicaLibrary.Services.Interfaces.DbInterfaces;

namespace ReplicaWebApp.Components
{
    public partial class Preferences
    {
        [Parameter]
        public bool Inline { get; set; }

        [Parameter]
        public Guid UserId { get; set; }

        [Parameter]
        public string? AccountTheme { get; set; }

        [Parameter]
        public EventCallback<string> ThemeChanged { get; set; }

        bool open;
        string theme = "base";
        string size = "100";
        string? error;

        protected override async Task OnAfterRenderAsync(bool first)
        {
            if (!first)
                return;

            var saved = await JS.InvokeAsync<string[]>("replica.preferences");
            theme = AccountTheme ?? saved[0];
            size = saved[1];

            StateHasChanged();
        }

        async Task ChangeTheme(ChangeEventArgs args)
        {
            var next = args.Value?.ToString() ?? "base";

            if (!Appearance.Themes.ContainsKey(next))
                return;

            try
            {
                if (UserId != Guid.Empty)
                {
                    using var scope = Scopes.CreateScope();
                    await scope.ServiceProvider
                        .GetRequiredService<IUserService>()
                        .UpdateThemeAsync(UserId, next);
                }

                await JS.InvokeVoidAsync("replica.theme", next, UserId == Guid.Empty);

                theme = next;
                await ThemeChanged.InvokeAsync(next);

                error = null;
            }
            catch
            {
                error = "Не удалось сохранить тему.";
            }
        }

        async Task ChangeSize(ChangeEventArgs args)
        {
            size = args.Value?.ToString() ?? "100";
            await JS.InvokeVoidAsync("replica.size", size);
        }
    }
}
