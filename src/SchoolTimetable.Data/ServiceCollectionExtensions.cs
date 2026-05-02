using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace SchoolTimetable.Data;

public static class ServiceCollectionExtensions
{
    public static IServiceCollection AddSchoolTimetableData(
        this IServiceCollection services,
        string connectionString,
        Action<DbContextOptionsBuilder>? configure = null)
    {
        services.AddDbContext<SchoolTimetableDbContext>(options =>
        {
            options.UseNpgsql(connectionString, npgsql =>
            {
                npgsql.MigrationsHistoryTable("__ef_migrations_history", "public");
            });

            configure?.Invoke(options);
        });

        return services;
    }
}
