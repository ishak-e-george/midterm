# SchoolTimetable.Runner

Console runner for timetable generation against PostgreSQL.

## Default Connection

If `SCHOOL_TIMETABLE_CONNECTION` is not set, the runner uses:

```text
Host=127.0.0.1;Port=5432;Database=school_timetable;Username=postgres;Password=root
```

## Usage

```powershell
dotnet run --project .\src\SchoolTimetable.Runner -- --term-id 1 --name "Term 1 Draft 1"
```

Optional arguments:

- `--locked-source <timetableId>`
- `--created-by <userId>`

## Output

The runner prints:

- generated `timetable_id`
- final score
- number of placed lesson entries
- number of recorded conflicts
- validation warnings, if any
