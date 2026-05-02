using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace SchoolTimetable.Data;

public sealed class SchoolTimetableDesignTimeDbContextFactory : IDesignTimeDbContextFactory<SchoolTimetableDbContext>
{
    public SchoolTimetableDbContext CreateDbContext(string[] args)
    {
        var connectionString =
            Environment.GetEnvironmentVariable("SCHOOL_TIMETABLE_CONNECTION")
            ?? "Host=localhost;Port=5432;Database=school_timetable;Username=school_admin;Password=change_this_password";

        var optionsBuilder = new DbContextOptionsBuilder<SchoolTimetableDbContext>();
        optionsBuilder.UseNpgsql(connectionString, npgsql =>
        {
            npgsql.MigrationsHistoryTable("__ef_migrations_history", "public");
        });

        return new SchoolTimetableDbContext(optionsBuilder.Options);
    }
}
