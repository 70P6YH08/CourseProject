using Microsoft.AspNetCore.Components;

namespace ReplicaWebApp.Components.Pages
{
    public partial class Home
    {
        [CascadingParameter]
        public HttpContext Context { get; set; } = default!;

        [SupplyParameterFromQuery]
        public string? Error { get; set; }

        [SupplyParameterFromQuery]
        public bool Registered { get; set; }

        [SupplyParameterFromQuery]
        public bool Expired { get; set; }

        string Path => new Uri(Nav.Uri).AbsolutePath.TrimEnd('/').ToLowerInvariant();
        bool Code => Path == "/code";
        bool Register => Path == "/register";
        string Title => Code
            ? "Введите код"
            : Register
                ? "Регистрация"
                : "Вход в аккаунт";
        protected override void OnInitialized()
        {
            if (Context.User.Identity?.IsAuthenticated == true)
                Nav.NavigateTo("/chat");

            else if (Code && !Context.Request.Cookies.ContainsKey("Host-ReplicaChallenge"))
                Nav.NavigateTo("/login?expired=true");
        }
    }
}
