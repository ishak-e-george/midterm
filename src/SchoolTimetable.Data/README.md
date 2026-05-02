# SchoolTimetable.Data

This project is the .NET data-access layer for the PostgreSQL timetable schema.

## What It Contains

- `SchoolTimetableDbContext`
- entity classes for the profile-driven timetable schema
- read-only mappings for `v_term_profile_metrics` and `v_term_active_slots`
- `AddSchoolTimetableData(...)` for DI registration
- a design-time factory for EF Core tooling

## Connection String

Set:

```powershell
$env:SCHOOL_TIMETABLE_CONNECTION="Host=localhost;Port=5432;Database=school_timetable;Username=school_admin;Password=change_this_password"
```

## Notes

- The EF model targets the existing SQL schema; it does not replace the SQL-first baseline.
- Table names are mapped explicitly, and properties are translated to `snake_case` automatically.
- Use this project as the foundation for repositories, query services, schedulers, or an ASP.NET Core API layer.
