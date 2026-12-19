using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace Waybill.Infrastructure.Notifications.Persistence;

/// <summary>Lets <c>dotnet ef</c> build the model for migrations; it never connects.</summary>
internal sealed class DesignTimeDbContextFactory
    : IDesignTimeDbContextFactory<NotificationsDbContext>
{
    public NotificationsDbContext CreateDbContext(string[] args) =>
        new(
            NotificationsDatabase
                .Configure(
                    new DbContextOptionsBuilder<NotificationsDbContext>(),
                    "Host=localhost;Database=notifications;Username=postgres"
                )
                .Options
        );
}
