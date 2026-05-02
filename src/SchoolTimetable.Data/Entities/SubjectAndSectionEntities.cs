namespace SchoolTimetable.Data.Entities;

public sealed class SubjectField
{
    public int FieldId { get; set; }
    public string FieldName { get; set; } = null!;
    public string? Description { get; set; }
    public bool IsActive { get; set; }
    public DateTimeOffset CreatedAt { get; set; }

    public ICollection<Subject> Subjects { get; set; } = new List<Subject>();
    public ICollection<TeacherField> TeacherFields { get; set; } = new List<TeacherField>();
}

public sealed class Subject
{
    public int SubjectId { get; set; }
    public string SubjectCode { get; set; } = null!;
    public string SubjectName { get; set; } = null!;
    public int FieldId { get; set; }
    public short PriorityLevel { get; set; }
    public bool IsMajorSubject { get; set; }
    public bool AllowDoublePeriod { get; set; }
    public short MaxDailyPeriods { get; set; }
    public bool IsActive { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset UpdatedAt { get; set; }

    public SubjectField Field { get; set; } = null!;
    public ICollection<SectionSubjectRequirement> SectionSubjectRequirements { get; set; } = new List<SectionSubjectRequirement>();
    public ICollection<TeacherSubject> TeacherSubjects { get; set; } = new List<TeacherSubject>();
    public ICollection<TimetableEntry> TimetableEntries { get; set; } = new List<TimetableEntry>();
    public ICollection<TimetableConflict> TimetableConflicts { get; set; } = new List<TimetableConflict>();
}

public sealed class Grade
{
    public int GradeId { get; set; }
    public string GradeName { get; set; } = null!;
    public short GradeOrder { get; set; }
    public bool IsActive { get; set; }

    public ICollection<Section> Sections { get; set; } = new List<Section>();
}

public sealed class Section
{
    public int SectionId { get; set; }
    public int GradeId { get; set; }
    public string SectionCode { get; set; } = null!;
    public string SectionName { get; set; } = null!;
    public short? Capacity { get; set; }
    public bool IsActive { get; set; }
    public DateTimeOffset CreatedAt { get; set; }

    public Grade Grade { get; set; } = null!;
    public ICollection<SectionSubjectRequirement> SectionSubjectRequirements { get; set; } = new List<SectionSubjectRequirement>();
    public ICollection<TimetableEntry> TimetableEntries { get; set; } = new List<TimetableEntry>();
    public ICollection<TimetableConflict> TimetableConflicts { get; set; } = new List<TimetableConflict>();
}

public sealed class SectionSubjectRequirement
{
    public int RequirementId { get; set; }
    public int TermId { get; set; }
    public int SectionId { get; set; }
    public int SubjectId { get; set; }
    public short WeeklyPeriodsRequired { get; set; }
    public short MinBlockSize { get; set; }
    public short MaxBlockSize { get; set; }
    public bool AllowDoublePeriod { get; set; }
    public short PriorityWeight { get; set; }
    public bool IsRequired { get; set; }
    public string? Notes { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset UpdatedAt { get; set; }

    public Term Term { get; set; } = null!;
    public Section Section { get; set; } = null!;
    public Subject Subject { get; set; } = null!;
}
