using Microsoft.EntityFrameworkCore;
using System.Text.Json;
using System.Text.Json.Serialization;
using Scalar.AspNetCore;
using SchoolTimetable.Data;
using SchoolTimetable.Scheduling;
using SchoolTimetable.Scheduling.Abstractions;
using SchoolTimetable.Data.Entities;

var builder = WebApplication.CreateBuilder(args);

var connectionString =
    builder.Configuration.GetConnectionString("SchoolTimetable")
    ?? builder.Configuration["SCHOOL_TIMETABLE_CONNECTION"]
    ?? "Host=127.0.0.1;Port=5432;Database=school_timetable;Username=postgres;Password=root";

builder.Services.AddOpenApi();
builder.Services.AddSchoolTimetableData(connectionString);
builder.Services.AddSchoolTimetableScheduling();

var app = builder.Build();

app.MapOpenApi();
app.MapScalarApiReference("/scalar", options =>
{
    options
        .WithTitle("School Timetable API")
        .WithTheme(ScalarTheme.BluePlanet)
        .WithDefaultHttpClient(ScalarTarget.CSharp, ScalarClient.HttpClient);
});

var timetableGroup = app.MapGroup("/api/timetables").WithTags("Timetables");
var masterDataGroup = app.MapGroup("/api/master-data").WithTags("Master Data");

timetableGroup.MapPost("/generate", async (
    HttpRequest httpRequest,
    ITimetableGenerationService generator,
    CancellationToken cancellationToken) =>
{
    var request = await httpRequest.ReadFromJsonAsync<GenerateTimetableRequest>(cancellationToken);
    if (request is null)
    {
        return Results.BadRequest("Request body is required.");
    }

    var result = await generator.GenerateAsync(new TimetableGenerationRequest
    {
        TermId = request.TermId,
        TimetableName = request.Name,
        LockedSourceTimetableId = request.LockedSourceTimetableId,
        CreatedBy = request.CreatedBy
    }, cancellationToken);

    return Results.Ok(result);
})
.Accepts<GenerateTimetableRequest>("application/json")
.Produces<TimetableGenerationResult>(StatusCodes.Status200OK)
.ProducesProblem(StatusCodes.Status400BadRequest)
.WithName("GenerateTimetable");

timetableGroup.MapGet("/{id:int}", async (
    int id,
    SchoolTimetableDbContext dbContext,
    CancellationToken cancellationToken) =>
{
    var timetable = await dbContext.Timetables
        .AsNoTracking()
        .Where(x => x.TimetableId == id)
        .Select(x => new TimetableSummaryResponse(
            x.TimetableId,
            x.TermId,
            x.Name,
            x.Status,
            x.Score,
            x.GenerationNotes,
            x.CreatedAt,
            x.UpdatedAt))
        .SingleOrDefaultAsync(cancellationToken);

    return timetable is null ? Results.NotFound() : Results.Ok(timetable);
})
.Produces<TimetableSummaryResponse>(StatusCodes.Status200OK)
.Produces(StatusCodes.Status404NotFound)
.WithName("GetTimetable");

timetableGroup.MapGet("/{id:int}/sections/{sectionId:int}", async (
    int id,
    int sectionId,
    SchoolTimetableDbContext dbContext,
    CancellationToken cancellationToken) =>
{
    var entries = await dbContext.TimetableEntries
        .AsNoTracking()
        .Where(x => x.TimetableId == id && x.SectionId == sectionId && x.EntryType == "Lesson")
        .Join(
            dbContext.TermActiveSlots.AsNoTracking(),
            entry => new { entry.TermId, entry.SlotId },
            slot => new { slot.TermId, slot.SlotId },
            (entry, slot) => new { entry, slot })
        .OrderBy(x => x.slot.SlotOrder)
        .Select(x => new SectionTimetableEntryResponse(
            x.entry.SectionId,
            x.slot.DayName,
            x.slot.PeriodNumber,
            x.entry.Subject!.SubjectCode,
            x.entry.Subject.SubjectName,
            x.entry.Teacher!.TeacherCode,
            x.entry.Teacher.FullName,
            x.entry.BlockId))
        .ToListAsync(cancellationToken);

    return Results.Ok(entries);
})
.Produces<List<SectionTimetableEntryResponse>>(StatusCodes.Status200OK)
.WithName("GetSectionTimetable");

timetableGroup.MapGet("/{id:int}/teachers/{teacherId:int}", async (
    int id,
    int teacherId,
    SchoolTimetableDbContext dbContext,
    CancellationToken cancellationToken) =>
{
    var entries = await dbContext.TimetableEntries
        .AsNoTracking()
        .Where(x => x.TimetableId == id && x.TeacherId == teacherId && x.EntryType == "Lesson")
        .Join(
            dbContext.TermActiveSlots.AsNoTracking(),
            entry => new { entry.TermId, entry.SlotId },
            slot => new { slot.TermId, slot.SlotId },
            (entry, slot) => new { entry, slot })
        .OrderBy(x => x.slot.SlotOrder)
        .Select(x => new TeacherTimetableEntryResponse(
            x.entry.TeacherId!.Value,
            x.slot.DayName,
            x.slot.PeriodNumber,
            x.entry.Section!.SectionCode,
            x.entry.Subject!.SubjectCode,
            x.entry.Subject.SubjectName,
            x.entry.BlockId))
        .ToListAsync(cancellationToken);

    return Results.Ok(entries);
})
.Produces<List<TeacherTimetableEntryResponse>>(StatusCodes.Status200OK)
.WithName("GetTeacherTimetable");

timetableGroup.MapGet("/{id:int}/conflicts", async (
    int id,
    SchoolTimetableDbContext dbContext,
    CancellationToken cancellationToken) =>
{
    var conflicts = await dbContext.TimetableConflicts
        .AsNoTracking()
        .Where(x => x.TimetableId == id)
        .OrderByDescending(x => x.Severity)
        .ThenBy(x => x.ConflictCode)
        .Select(x => new TimetableConflictResponse(
            x.ConflictId,
            x.ConflictCode,
            x.Severity,
            x.Description,
            x.SectionId,
            x.TeacherId,
            x.SubjectId,
            x.SlotId,
            x.IsResolved))
        .ToListAsync(cancellationToken);

    return Results.Ok(conflicts);
})
.Produces<List<TimetableConflictResponse>>(StatusCodes.Status200OK)
.WithName("GetTimetableConflicts");

timetableGroup.MapPost("/{id:int}/publish", async (
    int id,
    SchoolTimetableDbContext dbContext,
    CancellationToken cancellationToken) =>
{
    var timetable = await dbContext.Timetables.FindAsync(new object[] { id }, cancellationToken);
    if (timetable is null)
    {
        return Results.NotFound();
    }

    // 1. Check for hard conflicts
    var hasHardConflicts = await dbContext.TimetableConflicts
        .AnyAsync(x => x.TimetableId == id && x.Severity == "Hard", cancellationToken);

    if (hasHardConflicts)
    {
        return Results.BadRequest(new { error = "Cannot publish a timetable with hard conflicts." });
    }

    // 2. Perform publication in a transaction
    using var transaction = await dbContext.Database.BeginTransactionAsync(cancellationToken);
    try
    {
        // Unpublish others for same term
        var others = await dbContext.Timetables
            .Where(x => x.TermId == timetable.TermId && x.Status == "Published" && x.TimetableId != id)
            .ToListAsync(cancellationToken);

        foreach (var other in others)
        {
            other.Status = "Draft";
            other.UpdatedAt = DateTime.UtcNow;
        }

        // Publish current
        timetable.Status = "Published";
        timetable.PublishedAt = DateTime.UtcNow;
        timetable.UpdatedAt = DateTime.UtcNow;

        // Audit log
        dbContext.TimetablePublishAudits.Add(new TimetablePublishAudit
        {
            TimetableId = id,
            TermId = timetable.TermId,
            ActionType = "Publish",
            ActionAt = DateTimeOffset.UtcNow,
            Notes = $"Timetable '{timetable.Name}' published."
        });

        await dbContext.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        return Results.Ok(new { message = "Timetable published successfully." });
    }
    catch (Exception ex)
    {
        await transaction.RollbackAsync(cancellationToken);
        return Results.Problem($"Failed to publish: {ex.Message}");
    }
})
.Produces(StatusCodes.Status200OK)
.ProducesProblem(StatusCodes.Status400BadRequest)
.Produces(StatusCodes.Status404NotFound)
.WithName("PublishTimetable");

timetableGroup.MapGet("/{id:int}/locked-entries", async (
    int id,
    SchoolTimetableDbContext dbContext,
    CancellationToken cancellationToken) =>
{
    var entries = await dbContext.TimetableEntries
        .AsNoTracking()
        .Where(x => x.TimetableId == id && x.IsLocked)
        .Join(
            dbContext.TermActiveSlots.AsNoTracking(),
            entry => new { entry.TermId, entry.SlotId },
            slot => new { slot.TermId, slot.SlotId },
            (entry, slot) => new { entry, slot })
        .OrderBy(x => x.slot.SlotOrder)
        .Select(x => new LockedTimetableEntryResponse(
            x.entry.EntryId,
            x.entry.SectionId,
            x.entry.Section.SectionCode,
            x.entry.SlotId,
            x.slot.DayName,
            x.slot.PeriodNumber,
            x.entry.SubjectId,
            x.entry.Subject != null ? x.entry.Subject.SubjectCode : null,
            x.entry.Subject != null ? x.entry.Subject.SubjectName : null,
            x.entry.TeacherId,
            x.entry.Teacher != null ? x.entry.Teacher.TeacherCode : null,
            x.entry.Teacher != null ? x.entry.Teacher.FullName : null,
            x.entry.EntryType,
            x.entry.BlockId,
            x.entry.IsLocked,
            x.entry.LockedByUserId,
            x.entry.LockedAt))
        .ToListAsync(cancellationToken);

    return Results.Ok(entries);
})
.Produces<List<LockedTimetableEntryResponse>>(StatusCodes.Status200OK)
.WithName("GetLockedEntries");

timetableGroup.MapPut("/{id:int}/entries/lock", async (
    int id,
    LockTimetableEntryRequest request,
    SchoolTimetableDbContext dbContext,
    CancellationToken cancellationToken) =>
{
    var timetable = await dbContext.Timetables
        .AsNoTracking()
        .SingleOrDefaultAsync(x => x.TimetableId == id, cancellationToken);

    if (timetable is null)
    {
        return Results.NotFound();
    }

    var allowedEntryTypes = new[] { "Lesson", "Free", "Break", "Activity", "Exam" };
    if (!allowedEntryTypes.Contains(request.EntryType, StringComparer.OrdinalIgnoreCase))
    {
        return Results.BadRequest("entryType must be Lesson, Free, Break, Activity, or Exam.");
    }

    if (string.Equals(request.EntryType, "Lesson", StringComparison.OrdinalIgnoreCase)
        && (request.SubjectId is null || request.TeacherId is null))
    {
        return Results.BadRequest("Lesson entries require subjectId and teacherId.");
    }

    var teacherConflictExists = request.TeacherId.HasValue && await dbContext.TimetableEntries
        .AsNoTracking()
        .AnyAsync(x =>
            x.TimetableId == id &&
            x.SlotId == request.SlotId &&
            x.TeacherId == request.TeacherId &&
            (request.EntryId == null || x.EntryId != request.EntryId.Value),
            cancellationToken);

    if (teacherConflictExists)
    {
        return Results.Conflict("Teacher is already assigned in this slot.");
    }

    var entry = request.EntryId.HasValue
        ? await dbContext.TimetableEntries.SingleOrDefaultAsync(x => x.EntryId == request.EntryId.Value && x.TimetableId == id, cancellationToken)
        : await dbContext.TimetableEntries.SingleOrDefaultAsync(
            x => x.TimetableId == id && x.SectionId == request.SectionId && x.SlotId == request.SlotId,
            cancellationToken);

    if (entry is null)
    {
        entry = new SchoolTimetable.Data.Entities.TimetableEntry
        {
            TimetableId = id,
            TermId = timetable.TermId,
            SectionId = request.SectionId,
            SlotId = request.SlotId,
            CreatedAt = DateTimeOffset.UtcNow
        };

        dbContext.TimetableEntries.Add(entry);
    }

    entry.SectionId = request.SectionId;
    entry.SlotId = request.SlotId;
    entry.SubjectId = request.SubjectId;
    entry.TeacherId = request.TeacherId;
    entry.BlockId = request.BlockId;
    entry.EntryType = request.EntryType;
    entry.IsLocked = true;
    entry.LockedByUserId = request.LockedByUserId;
    entry.LockedAt = DateTimeOffset.UtcNow;
    entry.UpdatedAt = DateTimeOffset.UtcNow;

    await dbContext.SaveChangesAsync(cancellationToken);

    return Results.Ok(new LockTimetableEntryResponse(
        entry.EntryId,
        entry.TimetableId,
        entry.SectionId,
        entry.SlotId,
        entry.SubjectId,
        entry.TeacherId,
        entry.EntryType,
        entry.BlockId,
        entry.IsLocked,
        entry.LockedByUserId,
        entry.LockedAt));
})
.Accepts<LockTimetableEntryRequest>("application/json")
.Produces<LockTimetableEntryResponse>(StatusCodes.Status200OK)
.Produces(StatusCodes.Status404NotFound)
.ProducesProblem(StatusCodes.Status400BadRequest)
.ProducesProblem(StatusCodes.Status409Conflict)
.WithName("LockTimetableEntry");

timetableGroup.MapDelete("/{id:int}/entries/{entryId:long}/lock", async (
    int id,
    long entryId,
    SchoolTimetableDbContext dbContext,
    CancellationToken cancellationToken) =>
{
    var entry = await dbContext.TimetableEntries
        .SingleOrDefaultAsync(x => x.TimetableId == id && x.EntryId == entryId, cancellationToken);

    if (entry is null)
    {
        return Results.NotFound();
    }

    entry.IsLocked = false;
    entry.LockedAt = null;
    entry.LockedByUserId = null;
    entry.UpdatedAt = DateTimeOffset.UtcNow;

    await dbContext.SaveChangesAsync(cancellationToken);
    return Results.NoContent();
})
.Produces(StatusCodes.Status204NoContent)
.Produces(StatusCodes.Status404NotFound)
.WithName("UnlockTimetableEntry");

masterDataGroup.MapGet("/terms", async (
    SchoolTimetableDbContext dbContext,
    CancellationToken cancellationToken) =>
{
    var terms = await dbContext.Terms
        .AsNoTracking()
        .OrderByDescending(x => x.StartDate)
        .ThenBy(x => x.Name)
        .Select(x => new TermLookupResponse(
            x.TermId,
            x.Name,
            x.AcademicYear.Name,
            x.Profile.ProfileName,
            x.StartDate,
            x.EndDate,
            x.IsActive))
        .ToListAsync(cancellationToken);

    return Results.Ok(terms);
})
.Produces<List<TermLookupResponse>>(StatusCodes.Status200OK)
.WithName("GetTerms");

masterDataGroup.MapGet("/sections", async (
    SchoolTimetableDbContext dbContext,
    CancellationToken cancellationToken) =>
{
    var sections = await dbContext.Sections
        .AsNoTracking()
        .OrderBy(x => x.Grade.GradeOrder)
        .ThenBy(x => x.SectionCode)
        .Select(x => new SectionLookupResponse(
            x.SectionId,
            x.SectionCode,
            x.SectionName,
            x.GradeId,
            x.Grade.GradeName,
            x.Capacity,
            x.IsActive))
        .ToListAsync(cancellationToken);

    return Results.Ok(sections);
})
.Produces<List<SectionLookupResponse>>(StatusCodes.Status200OK)
.WithName("GetSections");

masterDataGroup.MapGet("/subjects", async (
    SchoolTimetableDbContext dbContext,
    CancellationToken cancellationToken) =>
{
    var subjects = await dbContext.Subjects
        .AsNoTracking()
        .OrderByDescending(x => x.IsMajorSubject)
        .ThenByDescending(x => x.PriorityLevel)
        .ThenBy(x => x.SubjectCode)
        .Select(x => new SubjectLookupResponse(
            x.SubjectId,
            x.SubjectCode,
            x.SubjectName,
            x.FieldId,
            x.Field.FieldName,
            x.PriorityLevel,
            x.IsMajorSubject,
            x.AllowDoublePeriod,
            x.MaxDailyPeriods,
            x.IsActive))
        .ToListAsync(cancellationToken);

    return Results.Ok(subjects);
})
.Produces<List<SubjectLookupResponse>>(StatusCodes.Status200OK)
.WithName("GetSubjects");

masterDataGroup.MapGet("/teachers", async (
    SchoolTimetableDbContext dbContext,
    CancellationToken cancellationToken) =>
{
    var teachers = await dbContext.Teachers
        .AsNoTracking()
        .OrderBy(x => x.TeacherCode)
        .Select(x => new TeacherLookupResponse(
            x.TeacherId,
            x.TeacherCode,
            x.FullName,
            x.EmploymentType,
            x.ContractMaxPeriodsPerWeek,
            x.MaxPeriodsPerDayOverride,
            x.MaxPeriodsPerWeekOverride,
            x.IsActive))
        .ToListAsync(cancellationToken);

    return Results.Ok(teachers);
})
.Produces<List<TeacherLookupResponse>>(StatusCodes.Status200OK)
.WithName("GetTeachers");

masterDataGroup.MapGet("/teachers/{teacherId:int}/availability", async (
    int teacherId,
    int termId,
    SchoolTimetableDbContext dbContext,
    CancellationToken cancellationToken) =>
{
    var availability = await dbContext.TeacherAvailabilities
        .AsNoTracking()
        .Where(x => x.TeacherId == teacherId && x.TermId == termId)
        .Join(
            dbContext.TermActiveSlots.AsNoTracking(),
            entry => new { entry.TermId, entry.SlotId },
            slot => new { slot.TermId, slot.SlotId },
            (entry, slot) => new { entry, slot })
        .OrderBy(x => x.slot.SlotOrder)
        .Select(x => new TeacherAvailabilityResponse(
            x.entry.AvailabilityId,
            x.entry.TeacherId,
            x.entry.TermId,
            x.entry.SlotId,
            x.slot.DayName,
            x.slot.PeriodNumber,
            x.entry.Status,
            x.entry.Notes))
        .ToListAsync(cancellationToken);

    return Results.Ok(availability);
})
.Produces<List<TeacherAvailabilityResponse>>(StatusCodes.Status200OK)
.WithName("GetTeacherAvailability");

app.Run();

public sealed class GenerateTimetableRequest
{
    [JsonConverter(typeof(FlexibleInt32Converter))]
    public int TermId { get; init; }

    public string Name { get; init; } = string.Empty;

    [JsonConverter(typeof(FlexibleNullableInt32Converter))]
    public int? LockedSourceTimetableId { get; init; }

    [JsonConverter(typeof(FlexibleNullableInt32Converter))]
    public int? CreatedBy { get; init; }
}

public sealed class LockTimetableEntryRequest
{
    [JsonConverter(typeof(FlexibleNullableInt64Converter))]
    public long? EntryId { get; init; }

    [JsonConverter(typeof(FlexibleInt32Converter))]
    public int SectionId { get; init; }

    [JsonConverter(typeof(FlexibleInt64Converter))]
    public long SlotId { get; init; }

    [JsonConverter(typeof(FlexibleNullableInt32Converter))]
    public int? SubjectId { get; init; }

    [JsonConverter(typeof(FlexibleNullableInt32Converter))]
    public int? TeacherId { get; init; }

    public string EntryType { get; init; } = "Lesson";

    public string? BlockId { get; init; }

    [JsonConverter(typeof(FlexibleNullableInt32Converter))]
    public int? LockedByUserId { get; init; }
}

public sealed class FlexibleInt32Converter : JsonConverter<int>
{
    public override int Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        if (reader.TokenType == JsonTokenType.Number)
        {
            return reader.GetInt32();
        }

        if (reader.TokenType == JsonTokenType.String
            && int.TryParse(reader.GetString(), out var value))
        {
            return value;
        }

        throw new JsonException("Expected integer value.");
    }

    public override void Write(Utf8JsonWriter writer, int value, JsonSerializerOptions options)
        => writer.WriteNumberValue(value);
}

public sealed class FlexibleNullableInt32Converter : JsonConverter<int?>
{
    public override int? Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        if (reader.TokenType == JsonTokenType.Null)
        {
            return null;
        }

        if (reader.TokenType == JsonTokenType.Number)
        {
            return reader.GetInt32();
        }

        if (reader.TokenType == JsonTokenType.String)
        {
            var raw = reader.GetString();
            if (string.IsNullOrWhiteSpace(raw))
            {
                return null;
            }

            if (int.TryParse(raw, out var value))
            {
                return value;
            }
        }

        throw new JsonException("Expected nullable integer value.");
    }

    public override void Write(Utf8JsonWriter writer, int? value, JsonSerializerOptions options)
    {
        if (value.HasValue)
        {
            writer.WriteNumberValue(value.Value);
            return;
        }

        writer.WriteNullValue();
    }
}

public sealed class FlexibleInt64Converter : JsonConverter<long>
{
    public override long Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        if (reader.TokenType == JsonTokenType.Number)
        {
            return reader.GetInt64();
        }

        if (reader.TokenType == JsonTokenType.String
            && long.TryParse(reader.GetString(), out var value))
        {
            return value;
        }

        throw new JsonException("Expected integer value.");
    }

    public override void Write(Utf8JsonWriter writer, long value, JsonSerializerOptions options)
        => writer.WriteNumberValue(value);
}

public sealed class FlexibleNullableInt64Converter : JsonConverter<long?>
{
    public override long? Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        if (reader.TokenType == JsonTokenType.Null)
        {
            return null;
        }

        if (reader.TokenType == JsonTokenType.Number)
        {
            return reader.GetInt64();
        }

        if (reader.TokenType == JsonTokenType.String)
        {
            var raw = reader.GetString();
            if (string.IsNullOrWhiteSpace(raw))
            {
                return null;
            }

            if (long.TryParse(raw, out var value))
            {
                return value;
            }
        }

        throw new JsonException("Expected nullable integer value.");
    }

    public override void Write(Utf8JsonWriter writer, long? value, JsonSerializerOptions options)
    {
        if (value.HasValue)
        {
            writer.WriteNumberValue(value.Value);
            return;
        }

        writer.WriteNullValue();
    }
}

public sealed record TimetableSummaryResponse(
    int TimetableId,
    int TermId,
    string Name,
    string Status,
    int? Score,
    string? GenerationNotes,
    DateTimeOffset CreatedAt,
    DateTimeOffset UpdatedAt);

public sealed record SectionTimetableEntryResponse(
    int SectionId,
    string DayName,
    short PeriodNumber,
    string SubjectCode,
    string SubjectName,
    string TeacherCode,
    string TeacherName,
    string? BlockId);

public sealed record TeacherTimetableEntryResponse(
    int TeacherId,
    string DayName,
    short PeriodNumber,
    string SectionCode,
    string SubjectCode,
    string SubjectName,
    string? BlockId);

public sealed record TimetableConflictResponse(
    long ConflictId,
    string ConflictCode,
    string Severity,
    string Description,
    int? SectionId,
    int? TeacherId,
    int? SubjectId,
    long? SlotId,
    bool IsResolved);

public sealed record TermLookupResponse(
    int TermId,
    string Name,
    string AcademicYearName,
    string ProfileName,
    DateOnly StartDate,
    DateOnly EndDate,
    bool IsActive);

public sealed record SectionLookupResponse(
    int SectionId,
    string SectionCode,
    string SectionName,
    int GradeId,
    string GradeName,
    short? Capacity,
    bool IsActive);

public sealed record SubjectLookupResponse(
    int SubjectId,
    string SubjectCode,
    string SubjectName,
    int FieldId,
    string FieldName,
    short PriorityLevel,
    bool IsMajorSubject,
    bool AllowDoublePeriod,
    short MaxDailyPeriods,
    bool IsActive);

public sealed record TeacherLookupResponse(
    int TeacherId,
    string TeacherCode,
    string FullName,
    string EmploymentType,
    short ContractMaxPeriodsPerWeek,
    short? MaxPeriodsPerDayOverride,
    short? MaxPeriodsPerWeekOverride,
    bool IsActive);

public sealed record TeacherAvailabilityResponse(
    long AvailabilityId,
    int TeacherId,
    int TermId,
    long SlotId,
    string DayName,
    short PeriodNumber,
    string Status,
    string? Notes);

public sealed record LockTimetableEntryResponse(
    long EntryId,
    int TimetableId,
    int SectionId,
    long SlotId,
    int? SubjectId,
    int? TeacherId,
    string EntryType,
    string? BlockId,
    bool IsLocked,
    int? LockedByUserId,
    DateTimeOffset? LockedAt);

public sealed record LockedTimetableEntryResponse(
    long EntryId,
    int SectionId,
    string SectionCode,
    long SlotId,
    string DayName,
    short PeriodNumber,
    int? SubjectId,
    string? SubjectCode,
    string? SubjectName,
    int? TeacherId,
    string? TeacherCode,
    string? TeacherName,
    string EntryType,
    string? BlockId,
    bool IsLocked,
    int? LockedByUserId,
    DateTimeOffset? LockedAt);
