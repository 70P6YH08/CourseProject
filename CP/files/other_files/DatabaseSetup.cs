using Microsoft.EntityFrameworkCore;
using ReplicaLibrary.Contexts;
using ReplicaLibrary.Models;

namespace ReplicaWebApp;

internal static class DatabaseSetup
{
    internal static async Task InitializeAsync(IServiceProvider services)
    {
        using var scope = services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ReplicaDbContext>();

        await db.Database.EnsureCreatedAsync();

        foreach (var type in new[] { "private", "group" })
            if (!await db.ChatTypes.AnyAsync(x => x.Name == type))
                db.ChatTypes.Add(new ChatType
                {
                    Name = type
                });

        foreach (var role in new[] { "member", "owner" })
            if (!await db.Roles.AnyAsync(x => x.Name == role))
                db.Roles.Add(new Role
                {
                    Name = role
                });

        await db.SaveChangesAsync();
    }
}


//if (args.Contains("--init-db"))
//{
//    await DatabaseSetup.InitializeAsync(app.Services);
//    return;
//}
