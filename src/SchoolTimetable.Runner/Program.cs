using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using SchoolTimetable.Data;
using SchoolTimetable.Scheduling;
using SchoolTimetable.Scheduling.Abstractions;

var options = ParseArguments(args);
var connectionString =
    Environment.GetEnvironmentVariable("SCHOOL_TIMETABLE_CONNECTION")
    ?? "Host=127.0.0.1;Port=5432;Database=school_timetable;Username=postgres;Password=root";

var dbOptions = new DbContextOptionsBuilder<SchoolTimetableDbContext>()
    .UseNpgsql(connectionString, npgsql =>
    {
        npgsql.MigrationsHistoryTable("__ef_migrations_history", "public");
    })
    .Options;

await using var dbContext = new SchoolTimetableDbContext(dbOptions);
var generator = new TimetableGenerationService(dbContext, NullLogger<TimetableGenerationService>.Instance);

var result = await generator.GenerateAsync(new TimetableGenerationRequest
{
    TermId = options.TermId,
    TimetableName = options.TimetableName,
    LockedSourceTimetableId = options.LockedSourceTimetableId,
    CreatedBy = options.CreatedBy
});

Console.WriteLine($"TimetableId: {result.TimetableId}");
Console.WriteLine($"Score: {result.Score}");
Console.WriteLine($"PlacedEntries: {result.PlacedEntryCount}");
Console.WriteLine($"Conflicts: {result.ConflictCount}");

if (result.Warnings.Count > 0)
{
    Console.WriteLine("Warnings:");
    foreach (var warning in result.Warnings)
    {
        Console.WriteLine($"- {warning}");
    }
}

return;

static RunnerOptions ParseArguments(string[] args)
{
    var parsed = new RunnerOptions();
    for (var index = 0; index < args.Length; index++)
    {
        switch (args[index])
        {
            case "--term-id":
                parsed.TermId = int.Parse(ReadValue(args, ++index, "--term-id"));
                break;
            case "--name":
                parsed.TimetableName = ReadValue(args, ++index, "--name");
                break;
            case "--locked-source":
                parsed.LockedSourceTimetableId = int.Parse(ReadValue(args, ++index, "--locked-source"));
                break;
            case "--created-by":
                parsed.CreatedBy = int.Parse(ReadValue(args, ++index, "--created-by"));
                break;
            case "--help":
            case "-h":
                PrintUsage();
                Environment.Exit(0);
                break;
        }
    }

    if (parsed.TermId <= 0)
    {
        PrintUsage();
        throw new ArgumentException("A positive --term-id value is required.");
    }

    return parsed;
}

static string ReadValue(string[] args, int index, string switchName)
{
    if (index >= args.Length || string.IsNullOrWhiteSpace(args[index]))
    {
        throw new ArgumentException($"Missing value for {switchName}.");
    }

    return args[index];
}

static void PrintUsage()
{
    Console.WriteLine("Usage:");
    Console.WriteLine("  dotnet run --project .\\src\\SchoolTimetable.Runner -- --term-id 1 [--name \"Term 1 Draft 1\"] [--locked-source 3] [--created-by 1]");
}

sealed class RunnerOptions
{
    public int TermId { get; set; }
    public string TimetableName { get; set; } = "Generated Timetable";
    public int? LockedSourceTimetableId { get; set; }
    public int? CreatedBy { get; set; }
}
