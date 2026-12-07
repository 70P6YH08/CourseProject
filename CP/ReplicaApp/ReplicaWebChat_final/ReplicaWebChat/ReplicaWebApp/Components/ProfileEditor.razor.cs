using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;
using ReplicaLibrary.DTOs.Read;
using ReplicaLibrary.DTOs.Update;
using ReplicaLibrary.Services.Interfaces.DbInterfaces;
using ReplicaLibrary.Services.Interfaces.HelperInterfaces;

namespace ReplicaWebApp.Components
{
    public partial class ProfileEditor
    {

        [Parameter, EditorRequired]
        public CurrentUserDto User { get; set; } = default!;

        [Parameter]
        public EventCallback Saved { get; set; }

        UpdateUserDto edit = new();
        string oldPassword = "";
        string newPassword = "";
        string status = "";

        protected override void OnInitialized()
            => edit = new()
            {
                UserId = User.UserId,
                Login = User.Login,
                Email = User.Email,
                Name = User.Name ?? User.Login,
                ProfileDescription = User.ProfileDescription,
                BirthdayDate = User.BirthdayDate
            };

        Task Save()
            => Run(async (users, validator) =>
            {
                var login = validator.IsValidLogin(edit.Login);
                var email = validator.IsValidEmail(edit.Email);

                if (!login.isValid || !email.isValid)
                    throw new ArgumentException(login.error ?? email.error);

                await users.UpdateUserInfoAsync(edit);
                await Saved.InvokeAsync();
            });

        Task Password()
            => Run(async (users, validator) =>
            {
                var check = validator.IsValidPassword(newPassword);

                if (!check.isValid)
                    throw new ArgumentException(check.error);

                await users.UpdateUserPasswordAsync(User.UserId, oldPassword, newPassword);
                oldPassword = newPassword = "";
            });

        async Task Delete()
        {
            if (await JS.InvokeAsync<bool>("confirm", "Удалить ваш аккаунт?"))
                await Run(async (users, _)
                    =>
                {
                    await users.DeleteUserAsync(User.UserId);
                    await JS.InvokeVoidAsync("replica.logout");
                });
        }

        async Task Run(Func<IUserService, IDataValidator, Task> action)
        {
            try
            {
                using var scope = Scopes.CreateScope();
                await action(
                    scope.ServiceProvider.GetRequiredService<IUserService>(),
                    scope.ServiceProvider.GetRequiredService<IDataValidator>());

                status = "Сохранено";
            }
            catch (Exception ex)
            {
                status = ex is ArgumentException or InvalidOperationException
                    && ex.Message.Any(c => c >= 'А' && c <= 'я')
                    ? ex.Message
                    : "Не удалось сохранить изменения.";
            }
        }
    }
}
