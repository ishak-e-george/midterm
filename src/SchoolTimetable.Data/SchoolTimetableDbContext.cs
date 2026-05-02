using System.Text;
using Microsoft.EntityFrameworkCore;
using SchoolTimetable.Data.Entities;

namespace SchoolTimetable.Data;

public sealed class SchoolTimetableDbContext(DbContextOptions<SchoolTimetableDbContext> options) : DbContext(options)
{
    public DbSet<AcademicYear> AcademicYears => Set<AcademicYear>();
    public DbSet<SchoolDay> SchoolDays => Set<SchoolDay>();
    public DbSet<TimetableProfile> TimetableProfiles => Set<TimetableProfile>();
    public DbSet<Term> Terms => Set<Term>();
    public DbSet<TimetableProfileDay> TimetableProfileDays => Set<TimetableProfileDay>();
    public DbSet<TimetableProfilePeriod> TimetableProfilePeriods => Set<TimetableProfilePeriod>();
    public DbSet<TermTimeSlot> TermTimeSlots => Set<TermTimeSlot>();
    public DbSet<SubjectField> SubjectFields => Set<SubjectField>();
    public DbSet<Subject> Subjects => Set<Subject>();
    public DbSet<Grade> Grades => Set<Grade>();
    public DbSet<Section> Sections => Set<Section>();
    public DbSet<SectionSubjectRequirement> SectionSubjectRequirements => Set<SectionSubjectRequirement>();
    public DbSet<Teacher> Teachers => Set<Teacher>();
    public DbSet<TeacherField> TeacherFields => Set<TeacherField>();
    public DbSet<TeacherSubject> TeacherSubjects => Set<TeacherSubject>();
    public DbSet<TeacherAvailability> TeacherAvailabilities => Set<TeacherAvailability>();
    public DbSet<Timetable> Timetables => Set<Timetable>();
    public DbSet<TimetableEntry> TimetableEntries => Set<TimetableEntry>();
    public DbSet<TimetableConstraint> TimetableConstraints => Set<TimetableConstraint>();
    public DbSet<TimetableConflict> TimetableConflicts => Set<TimetableConflict>();
    public DbSet<TermProfileMetrics> TermProfileMetrics => Set<TermProfileMetrics>();
    public DbSet<TermActiveSlot> TermActiveSlots => Set<TermActiveSlot>();
    public DbSet<TimetablePublishAudit> TimetablePublishAudits { get; set; } = null!;

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<TimetablePublishAudit>(entity =>
        {
            entity.HasOne(d => d.Timetable)
                .WithMany()
                .HasForeignKey(d => d.TimetableId);

            entity.HasOne(d => d.Term)
                .WithMany()
                .HasForeignKey(d => d.TermId);
        });
        ConfigureCalendar(modelBuilder);
        ConfigureSubjectsAndSections(modelBuilder);
        ConfigureTeachers(modelBuilder);
        ConfigureTimetables(modelBuilder);
        ApplySnakeCaseNaming(modelBuilder);
        ConfigureExplicitColumnOverrides(modelBuilder);
        ConfigureViews(modelBuilder);
    }

    private static void ConfigureCalendar(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<AcademicYear>().ToTable("academic_years");
        modelBuilder.Entity<SchoolDay>().ToTable("school_days");
        modelBuilder.Entity<TimetableProfile>().ToTable("timetable_profiles");
        modelBuilder.Entity<Term>().ToTable("terms");
        modelBuilder.Entity<TimetableProfileDay>().ToTable("timetable_profile_days");
        modelBuilder.Entity<TimetableProfilePeriod>().ToTable("timetable_profile_periods");
        modelBuilder.Entity<TermTimeSlot>().ToTable("term_time_slots");

        modelBuilder.Entity<AcademicYear>().HasKey(x => x.AcademicYearId);
        modelBuilder.Entity<SchoolDay>().HasKey(x => x.DayId);
        modelBuilder.Entity<TimetableProfile>().HasKey(x => x.ProfileId);
        modelBuilder.Entity<Term>().HasKey(x => x.TermId);
        modelBuilder.Entity<TimetableProfileDay>().HasKey(x => x.ProfileDayId);
        modelBuilder.Entity<TimetableProfilePeriod>().HasKey(x => x.ProfilePeriodId);
        modelBuilder.Entity<TermTimeSlot>().HasKey(x => x.SlotId);

        modelBuilder.Entity<Term>().HasIndex(x => new { x.AcademicYearId, x.Name }).IsUnique();
        modelBuilder.Entity<Term>().HasIndex(x => new { x.TermId, x.ProfileId }).IsUnique();
        modelBuilder.Entity<TimetableProfileDay>().HasIndex(x => new { x.ProfileId, x.DayId }).IsUnique();
        modelBuilder.Entity<TimetableProfileDay>().HasIndex(x => new { x.ProfileId, x.DayOrder }).IsUnique();
        modelBuilder.Entity<TimetableProfileDay>().HasIndex(x => new { x.ProfileId, x.ProfileDayId }).IsUnique();
        modelBuilder.Entity<TimetableProfilePeriod>().HasIndex(x => new { x.ProfileId, x.PeriodNumber }).IsUnique();
        modelBuilder.Entity<TimetableProfilePeriod>().HasIndex(x => new { x.ProfileId, x.ProfilePeriodId }).IsUnique();
        modelBuilder.Entity<TermTimeSlot>().HasIndex(x => new { x.TermId, x.ProfileDayId, x.ProfilePeriodId }).IsUnique();
        modelBuilder.Entity<TermTimeSlot>().HasIndex(x => new { x.TermId, x.SlotOrder }).IsUnique();
        modelBuilder.Entity<TermTimeSlot>().HasIndex(x => new { x.TermId, x.SlotId }).IsUnique();

        modelBuilder.Entity<Term>()
            .HasOne(x => x.AcademicYear)
            .WithMany(x => x.Terms)
            .HasForeignKey(x => x.AcademicYearId);

        modelBuilder.Entity<Term>()
            .HasOne(x => x.Profile)
            .WithMany(x => x.Terms)
            .HasForeignKey(x => x.ProfileId);

        modelBuilder.Entity<TimetableProfileDay>()
            .HasOne(x => x.Profile)
            .WithMany(x => x.Days)
            .HasForeignKey(x => x.ProfileId)
            .OnDelete(DeleteBehavior.Cascade);

        modelBuilder.Entity<TimetableProfileDay>()
            .HasOne(x => x.SchoolDay)
            .WithMany(x => x.TimetableProfileDays)
            .HasForeignKey(x => x.DayId);

        modelBuilder.Entity<TimetableProfilePeriod>()
            .HasOne(x => x.Profile)
            .WithMany(x => x.Periods)
            .HasForeignKey(x => x.ProfileId)
            .OnDelete(DeleteBehavior.Cascade);

        modelBuilder.Entity<TermTimeSlot>()
            .HasOne(x => x.Term)
            .WithMany(x => x.TimeSlots)
            .HasForeignKey(x => x.TermId)
            .OnDelete(DeleteBehavior.Cascade);

        modelBuilder.Entity<TermTimeSlot>()
            .HasOne(x => x.ProfileDay)
            .WithMany(x => x.TimeSlots)
            .HasForeignKey(x => x.ProfileDayId);

        modelBuilder.Entity<TermTimeSlot>()
            .HasOne(x => x.ProfilePeriod)
            .WithMany(x => x.TimeSlots)
            .HasForeignKey(x => x.ProfilePeriodId);
    }

    private static void ConfigureSubjectsAndSections(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<SubjectField>().ToTable("subject_fields");
        modelBuilder.Entity<Subject>().ToTable("subjects");
        modelBuilder.Entity<Grade>().ToTable("grades");
        modelBuilder.Entity<Section>().ToTable("sections");
        modelBuilder.Entity<SectionSubjectRequirement>().ToTable("section_subject_requirements");

        modelBuilder.Entity<SubjectField>().HasKey(x => x.FieldId);
        modelBuilder.Entity<Subject>().HasKey(x => x.SubjectId);
        modelBuilder.Entity<Grade>().HasKey(x => x.GradeId);
        modelBuilder.Entity<Section>().HasKey(x => x.SectionId);
        modelBuilder.Entity<SectionSubjectRequirement>().HasKey(x => x.RequirementId);

        modelBuilder.Entity<SectionSubjectRequirement>()
            .HasIndex(x => new { x.TermId, x.SectionId, x.SubjectId })
            .IsUnique();

        modelBuilder.Entity<Section>()
            .HasOne(x => x.Grade)
            .WithMany(x => x.Sections)
            .HasForeignKey(x => x.GradeId);

        modelBuilder.Entity<Subject>()
            .HasOne(x => x.Field)
            .WithMany(x => x.Subjects)
            .HasForeignKey(x => x.FieldId);

        modelBuilder.Entity<SectionSubjectRequirement>()
            .HasOne(x => x.Term)
            .WithMany(x => x.SectionSubjectRequirements)
            .HasForeignKey(x => x.TermId);

        modelBuilder.Entity<SectionSubjectRequirement>()
            .HasOne(x => x.Section)
            .WithMany(x => x.SectionSubjectRequirements)
            .HasForeignKey(x => x.SectionId);

        modelBuilder.Entity<SectionSubjectRequirement>()
            .HasOne(x => x.Subject)
            .WithMany(x => x.SectionSubjectRequirements)
            .HasForeignKey(x => x.SubjectId);
    }

    private static void ConfigureTeachers(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Teacher>().ToTable("teachers");
        modelBuilder.Entity<TeacherField>().ToTable("teacher_fields");
        modelBuilder.Entity<TeacherSubject>().ToTable("teacher_subjects");
        modelBuilder.Entity<TeacherAvailability>().ToTable("teacher_availability");

        modelBuilder.Entity<Teacher>().HasKey(x => x.TeacherId);
        modelBuilder.Entity<TeacherField>().HasKey(x => new { x.TeacherId, x.FieldId });
        modelBuilder.Entity<TeacherSubject>().HasKey(x => new { x.TeacherId, x.SubjectId });
        modelBuilder.Entity<TeacherAvailability>().HasKey(x => x.AvailabilityId);
        modelBuilder.Entity<TeacherAvailability>().HasIndex(x => new { x.TermId, x.TeacherId, x.SlotId }).IsUnique();

        modelBuilder.Entity<TeacherField>()
            .HasOne(x => x.Teacher)
            .WithMany(x => x.TeacherFields)
            .HasForeignKey(x => x.TeacherId)
            .OnDelete(DeleteBehavior.Cascade);

        modelBuilder.Entity<TeacherField>()
            .HasOne(x => x.Field)
            .WithMany(x => x.TeacherFields)
            .HasForeignKey(x => x.FieldId);

        modelBuilder.Entity<TeacherSubject>()
            .HasOne(x => x.Teacher)
            .WithMany(x => x.TeacherSubjects)
            .HasForeignKey(x => x.TeacherId)
            .OnDelete(DeleteBehavior.Cascade);

        modelBuilder.Entity<TeacherSubject>()
            .HasOne(x => x.Subject)
            .WithMany(x => x.TeacherSubjects)
            .HasForeignKey(x => x.SubjectId);

        modelBuilder.Entity<TeacherAvailability>()
            .HasOne(x => x.Term)
            .WithMany(x => x.TeacherAvailabilities)
            .HasForeignKey(x => x.TermId);

        modelBuilder.Entity<TeacherAvailability>()
            .HasOne(x => x.Teacher)
            .WithMany(x => x.TeacherAvailabilities)
            .HasForeignKey(x => x.TeacherId)
            .OnDelete(DeleteBehavior.Cascade);

        modelBuilder.Entity<TeacherAvailability>()
            .HasOne(x => x.Slot)
            .WithMany(x => x.TeacherAvailabilities)
            .HasForeignKey(x => x.SlotId)
            .OnDelete(DeleteBehavior.Cascade);
    }

    private static void ConfigureTimetables(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Timetable>().ToTable("timetables");
        modelBuilder.Entity<TimetableEntry>().ToTable("timetable_entries");
        modelBuilder.Entity<TimetableConstraint>().ToTable("timetable_constraints");
        modelBuilder.Entity<TimetableConflict>().ToTable("timetable_conflicts");

        modelBuilder.Entity<Timetable>().HasKey(x => x.TimetableId);
        modelBuilder.Entity<TimetableEntry>().HasKey(x => x.EntryId);
        modelBuilder.Entity<TimetableConstraint>().HasKey(x => x.ConstraintId);
        modelBuilder.Entity<TimetableConflict>().HasKey(x => x.ConflictId);

        modelBuilder.Entity<Timetable>().HasIndex(x => new { x.TimetableId, x.TermId }).IsUnique();

        modelBuilder.Entity<Timetable>()
            .HasIndex(x => x.TermId)
            .IsUnique()
            .HasFilter("status = 'Published'")
            .HasDatabaseName("uq_timetables_one_published");

        modelBuilder.Entity<TimetableEntry>().HasIndex(x => new { x.TimetableId, x.SectionId, x.SlotId }).IsUnique();
        modelBuilder.Entity<TimetableEntry>()
            .HasIndex(x => new { x.TimetableId, x.TeacherId, x.SlotId })
            .IsUnique()
            .HasFilter("teacher_id IS NOT NULL");

        modelBuilder.Entity<Timetable>()
            .HasOne(x => x.Term)
            .WithMany(x => x.Timetables)
            .HasForeignKey(x => x.TermId);

        modelBuilder.Entity<TimetableEntry>()
            .HasOne(x => x.Timetable)
            .WithMany(x => x.Entries)
            .HasForeignKey(x => x.TimetableId)
            .OnDelete(DeleteBehavior.Cascade);

        modelBuilder.Entity<TimetableEntry>()
            .HasOne(x => x.Section)
            .WithMany(x => x.TimetableEntries)
            .HasForeignKey(x => x.SectionId);

        modelBuilder.Entity<TimetableEntry>()
            .HasOne(x => x.Slot)
            .WithMany(x => x.TimetableEntries)
            .HasForeignKey(x => x.SlotId);

        modelBuilder.Entity<TimetableEntry>()
            .HasOne(x => x.Subject)
            .WithMany(x => x.TimetableEntries)
            .HasForeignKey(x => x.SubjectId);

        modelBuilder.Entity<TimetableEntry>()
            .HasOne(x => x.Teacher)
            .WithMany(x => x.TimetableEntries)
            .HasForeignKey(x => x.TeacherId);

        modelBuilder.Entity<TimetableConflict>()
            .HasOne(x => x.Timetable)
            .WithMany(x => x.Conflicts)
            .HasForeignKey(x => x.TimetableId)
            .OnDelete(DeleteBehavior.Cascade);

        modelBuilder.Entity<TimetableConflict>()
            .HasOne(x => x.Section)
            .WithMany(x => x.TimetableConflicts)
            .HasForeignKey(x => x.SectionId);

        modelBuilder.Entity<TimetableConflict>()
            .HasOne(x => x.Teacher)
            .WithMany(x => x.TimetableConflicts)
            .HasForeignKey(x => x.TeacherId);

        modelBuilder.Entity<TimetableConflict>()
            .HasOne(x => x.Subject)
            .WithMany(x => x.TimetableConflicts)
            .HasForeignKey(x => x.SubjectId);

        modelBuilder.Entity<TimetableConflict>()
            .HasOne(x => x.Slot)
            .WithMany(x => x.TimetableConflicts)
            .HasForeignKey(x => x.SlotId);

        modelBuilder.Entity<TimetableConflict>()
            .HasOne(x => x.Entry1)
            .WithMany()
            .HasForeignKey(x => x.EntryId1)
            .OnDelete(DeleteBehavior.NoAction);

        modelBuilder.Entity<TimetableConflict>()
            .HasOne(x => x.Entry2)
            .WithMany()
            .HasForeignKey(x => x.EntryId2)
            .OnDelete(DeleteBehavior.NoAction);

    }

    private static void ConfigureViews(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<TermProfileMetrics>(entity =>
        {
            entity.ToView("v_term_profile_metrics");
            entity.HasNoKey();
        });

        modelBuilder.Entity<TermActiveSlot>(entity =>
        {
            entity.ToView("v_term_active_slots");
            entity.HasNoKey();
        });
    }

    private static void ApplySnakeCaseNaming(ModelBuilder modelBuilder)
    {
        foreach (var entityType in modelBuilder.Model.GetEntityTypes())
        {
            foreach (var property in entityType.GetProperties())
            {
                property.SetColumnName(ToSnakeCase(property.Name));
            }
        }
    }

    private static void ConfigureExplicitColumnOverrides(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<TimetableConflict>()
            .Property(x => x.EntryId1)
            .HasColumnName("entry_id_1");

        modelBuilder.Entity<TimetableConflict>()
            .Property(x => x.EntryId2)
            .HasColumnName("entry_id_2");
    }

    private static string ToSnakeCase(string value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return value;
        }

        var builder = new StringBuilder(value.Length + Math.Max(2, value.Length / 5));
        for (var index = 0; index < value.Length; index++)
        {
            var current = value[index];
            if (char.IsUpper(current))
            {
                var hasPrevious = index > 0;
                var hasNext = index + 1 < value.Length;
                if (hasPrevious &&
                    (char.IsLower(value[index - 1]) || (hasNext && char.IsLower(value[index + 1]))))
                {
                    builder.Append('_');
                }

                builder.Append(char.ToLowerInvariant(current));
            }
            else
            {
                builder.Append(current);
            }
        }

        return builder.ToString();
    }
}
