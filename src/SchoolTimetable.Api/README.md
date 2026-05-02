# SchoolTimetable.Api

ASP.NET Core API for timetable generation and read models.

## Main Endpoints

- `POST /api/timetables/generate`
- `GET /api/timetables/{id}`
- `GET /api/timetables/{id}/sections/{sectionId}`
- `GET /api/timetables/{id}/teachers/{teacherId}`
- `GET /api/timetables/{id}/conflicts`

## Scalar

OpenAPI JSON:

- `/openapi/v1.json`

Scalar UI:

- `/scalar`

## Local Run

```powershell
dotnet run --project .\src\SchoolTimetable.Api
```
