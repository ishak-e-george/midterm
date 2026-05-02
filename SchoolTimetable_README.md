# School Timetable System

Backend-first, dynamic school timetable generation system built with **PostgreSQL**, **.NET**, **EF Core**, an in-memory scheduling engine, and an **ASP.NET Core API** testable through **Scalar/OpenAPI**.

The system is designed to generate, persist, inspect, repair, lock, and eventually publish school timetables while respecting teacher availability, teacher workload, section conflicts, subject requirements, and dynamic timetable profiles.

---

## 1. Project Status

The project is no longer just a schema draft. It currently has:

- A live PostgreSQL database.
- Dynamic timetable schema using `slot_id`.
- Seeded sample school data.
- EF Core data layer.
- Dedicated scheduler engine.
- Console runner for end-to-end scheduler testing.
- ASP.NET Core API.
- Scalar/OpenAPI test UI.
- Conflict logging.
- Basic manual lock support.
- Current sample generation result: **119 / 120 required lessons placed**.
- One known remaining gap: **G6-B ART, missing 1 period**.

Current backend status:

```text
Backend foundation: working
Database: working
Scheduler: working, not yet perfect
API: working
Scalar: working
Manual lock support: started
Publish workflow: not implemented yet
Auth/RBAC: not implemented yet
Frontend: not implemented yet
```

---

## 2. Technology Stack

| Layer | Technology |
|---|---|
| Database | PostgreSQL |
| Backend | .NET / ASP.NET Core |
| ORM | EF Core |
| API Testing | Scalar / OpenAPI |
| Scheduler | Custom .NET scheduling engine |
| Local DB wrapper | Docker Compose |
| Migration style | Forward-only SQL migrations |
| Architecture style | Backend-first, database-driven, dynamic slot model |

---

## 3. Main Design Goal

The system is designed around this rule:

```text
No timetable with unresolved hard conflicts can be published.
```

The scheduler may generate a draft with conflicts, but the publish workflow must block the timetable until all hard conflicts are fixed.

Important distinction:

```text
Hard conflict = invalid timetable, cannot publish.
Soft conflict = valid timetable, lower score or warning.
```

---

## 4. Dynamic Timetable Model

The system is dynamic because it does **not** hardcode:

```text
5 days
6 periods
30 weekly slots
25 teacher teaching hours
```

Instead, the timetable structure is defined by timetable profiles.

### Core dynamic tables

```text
timetable_profiles
timetable_profile_days
timetable_profile_periods
term_time_slots
```

### Main scheduling unit

The core scheduling unit is:

```text
slot_id
```

from:

```text
term_time_slots
```

This means the scheduler works with active term slots, not fixed `day_id + period_id`.

### Why this matters

The same scheduler can support:

```text
5 days × 6 periods = 30 slots
4 days × 6 periods = 24 slots
5 days × 7 periods = 35 slots
6 days × 5 periods = 30 slots
```

without changing scheduler logic.

---

## 5. Dynamic Capacity Rules

The timetable profile controls section and teacher capacity.

### Section weekly capacity

```text
section_weekly_capacity =
active_teaching_days × teaching_periods_per_day
```

Examples:

| Profile | Section Capacity |
|---|---:|
| 5 days × 6 periods | 30 |
| 4 days × 6 periods | 24 |
| 5 days × 7 periods | 35 |

### Teacher daily max

If teachers require one free period per day:

```text
teacher_daily_max =
teaching_periods_per_day - required_teacher_breaks_per_day
```

Example:

```text
6 periods/day - 1 break = 5 teaching periods/day
```

### Teacher weekly max

```text
profile_teacher_weekly_max =
active_teaching_days × teacher_daily_max
```

Examples:

| Profile | Teacher Max with 1 Break/Day |
|---|---:|
| 5 days × 6 periods | 25 |
| 4 days × 6 periods | 20 |
| 5 days × 7 periods | 30 |

### Final teacher max

```text
final_teacher_weekly_max =
MIN(
    teacher.contract_max_periods_per_week,
    teacher.effective_max_periods_per_week,
    profile_teacher_weekly_max
)
```

This prevents conflicts when the school reduces days.

Example:

```text
Old profile: 5 days × 6 periods
Teacher max: 25

New profile: 4 days × 6 periods
Teacher max: 20
```

The teacher contract does not need to change. The scheduling max changes dynamically based on the timetable profile.

---

## 6. Business Rules

### Hard constraints

Hard constraints must never be broken.

```text
1. A section cannot have two lessons in the same slot.
2. A teacher cannot teach two sections in the same slot.
3. Teacher must be available in the selected slot.
4. Teacher cannot teach during Unavailable or Must_Be_Free slots.
5. Teacher must be qualified for the subject.
6. Teacher field must match subject field.
7. Teacher cannot exceed dynamic daily max.
8. Teacher cannot exceed dynamic weekly max.
9. Required subject hours must be placed.
10. Same subject cannot exceed max consecutive block size.
11. Duplicate same-day subject must be consecutive.
12. Locked entries cannot be moved or overwritten.
```

### Soft constraints

Soft constraints improve quality but do not automatically invalidate the timetable.

```text
1. Major subjects should be early.
2. Major subjects should be distributed across the week.
3. Avoid teacher Preferred_Free slots when possible.
4. Avoid long consecutive teacher runs.
5. Place lighter subjects later when possible.
6. Balance teacher load when possible.
```

### Publish rule

```text
Publish allowed only if:
    hard_conflict_count = 0
    required_lessons_placed = required_lessons_total
    no UNPLACED_BLOCK exists
    score >= minimum_publish_score
```

---

## 7. Database Structure

### Important SQL files

```text
postgres/00_create_database.sql
postgres/01_school_timetable_schema.sql
postgres/02_reference_seed.sql
postgres/03_bootstrap_sample_data.sql
postgres/05_sample_school_seed.sql
postgres/07_latest_timetable_report.sql
postgres/08_generation_diagnostics.sql
```

### Infrastructure files

```text
docker-compose.yml
postgres/migrations
postgres/scripts/run-migrations.sh
postgres/README.md
```

### Local database

```text
host: 127.0.0.1
port: 5432
database: school_timetable
user: postgres
password: root
```

### Core schema areas

```text
Calendar / profile:
    timetable_profiles
    timetable_profile_days
    timetable_profile_periods
    term_time_slots

Subjects:
    subject_fields
    subjects

Classes:
    grades
    sections
    section_subject_requirements

Teachers:
    teachers
    teacher_fields
    teacher_subjects
    teacher_availability

Timetable:
    timetables
    timetable_entries
    timetable_conflicts

Configuration:
    timetable_constraints
```

---

## 8. Key Dynamic Tables

### `timetable_profiles`

Defines the structure of a school week for a term.

Stores:

```text
active teaching days
periods per day
teacher break assumptions
dynamic weekly capacity assumptions
```

### `timetable_profile_days`

Stores which days are active for a profile.

Example:

```text
Standard profile:
    Monday
    Tuesday
    Wednesday
    Thursday
    Friday

Reduced profile:
    Monday
    Tuesday
    Wednesday
    Thursday
```

### `timetable_profile_periods`

Stores the active periods for a profile.

Example:

```text
P1
P2
P3
P4
P5
P6
```

or:

```text
P1
P2
P3
P4
P5
P6
P7
```

### `term_time_slots`

Generated active slots for a term.

The scheduler reads from this table.

Example:

```text
slot_id 1  = Monday P1
slot_id 2  = Monday P2
...
slot_id 30 = Friday P6
```

If the school removes Friday, only 24 slots exist for a 4×6 profile.

---

## 9. EF Core Data Layer

Dedicated data access project:

```text
src/SchoolTimetable.Data
```

Main files:

```text
src/SchoolTimetable.Data/SchoolTimetableDbContext.cs
src/SchoolTimetable.Data/Entities
Design-time DbContext factory
Dependency injection registration
```

### Important EF fixes already made

```text
1. Explicit primary keys for entities where conventions failed.
2. Explicit mapping for timetable_conflicts.entry_id_1 and entry_id_2.
3. Fixed mapping order so snake_case conversion does not override explicit column mappings.
```

These were required because EF originally had issues with:

```text
SchoolDay requires a primary key
entry_id1 vs entry_id_1
explicit column override being overwritten by naming conversion
```

---

## 10. Scheduler Engine

Dedicated scheduling project:

```text
src/SchoolTimetable.Scheduling
```

Core files:

```text
src/SchoolTimetable.Scheduling/Internal/TimetableSnapshotLoader.cs
src/SchoolTimetable.Scheduling/Internal/SnapshotValidator.cs
src/SchoolTimetable.Scheduling/Internal/GreedySchedulerEngine.cs
src/SchoolTimetable.Scheduling/TimetableGenerationService.cs
```

### What the scheduler currently does

```text
1. Loads full term snapshot in bulk.
2. Validates snapshot before generation.
3. Builds lesson blocks from weekly subject requirements.
4. Sorts blocks by difficulty.
5. Places blocks greedily in memory.
6. Respects teacher availability.
7. Respects teacher collisions.
8. Respects section collisions.
9. Respects daily and weekly teacher limits.
10. Considers major vs lower-priority subject placement.
11. Saves entries and conflicts in bulk.
```

### Repair logic currently added

```text
1. First repair pass for unplaced low-priority single-period blocks.
2. Second repair attempt using same-section chain relocation.
```

---

## 11. Scheduler Algorithm

### Algorithm name

```text
Dynamic Slot-Based MRV Greedy Scheduler
with Local Repair, Bounded Section Backtracking,
Optional CP-SAT Fallback, and Hard-Conflict Publish Gate
```

Short name:

```text
Hybrid Dynamic Timetable Scheduler
```

---

## 12. Algorithm Flow

```text
GenerateTimetable(termId, sourceTimetableId = null):

1. Load full term snapshot.
2. Calculate dynamic capacities.
3. Run pre-scheduling validator.
4. Stop if hard validation errors exist.
5. Build subject lesson blocks.
6. Precompute valid slot candidates.
7. Calculate block difficulty.
8. Sort blocks using MRV.
9. Greedily place blocks.
10. Log unplaced blocks.
11. Run local repair.
12. Run section-level backtracking.
13. Optionally run CP-SAT fallback later.
14. Run final conflict detection.
15. Calculate timetable score.
16. Save entries and conflicts in bulk.
17. Return generation result.
```

---

## 13. MRV Greedy Explanation

MRV means:

```text
Minimum Remaining Values
```

In this system:

```text
Schedule the hardest lesson blocks first.
```

A block is harder if it has:

```text
few qualified teachers
few available slots
double-period requirement
major subject priority
part-time teacher restrictions
locked entries nearby
```

Example scheduling order:

```text
Physics double block with 1 teacher
Math double block
Science double block
English single block
Art single block
```

This prevents flexible subjects like Art or Sport from stealing rare slots from harder subjects.

---

## 14. Subject Block Building

The scheduler converts weekly hours into legal blocks.

Examples:

```text
Math 5      → 2 + 2 + 1
Science 4   → 2 + 2
Physics 3   → 2 + 1
Art 2       → 1 + 1 or 2 depending on allow_double_period
```

This supports the rule:

```text
Maximum same-subject block size = 2
Duplicate subject on the same day must be consecutive
```

---

## 15. Candidate Slot Rules

For single-period blocks:

```text
Any active free slot may be considered.
```

For double-period blocks:

```text
Only consecutive slots on the same day may be considered.
```

Valid:

```text
Monday P1-P2
Monday P2-P3
Tuesday P4-P5
```

Invalid:

```text
Monday P1-P3
Monday P6-Tuesday P1
Tuesday P2-P5
```

---

## 16. Placement Hard Checks

Before placing a lesson block, the scheduler checks:

```text
1. Section is free in every candidate slot.
2. Teacher is free in every candidate slot.
3. Teacher is available.
4. Teacher is not Unavailable.
5. Teacher is not Must_Be_Free.
6. Teacher is qualified for the subject.
7. Teacher field matches the subject field.
8. Teacher daily load remains <= dynamic daily max.
9. Teacher weekly load remains <= dynamic weekly max.
10. Subject block is consecutive when block size = 2.
11. Same-subject gap is not created.
12. Same subject does not exceed max consecutive periods.
13. Locked entry is not overwritten.
```

If any hard check fails, the placement is rejected.

---

## 17. Soft Scoring

After a placement passes hard checks, the scheduler scores it.

Example scoring:

```text
+100 if major subject is in P1-P3
+50 if subject is spread across the week
+40 if teacher load is balanced
+30 if low-priority subject is later in the day
-30 if major subject is late
-20 if teacher Preferred_Free slot is used
-15 if teacher gets a long consecutive run
-25 if major subjects are clustered on one day
```

Hard constraints decide validity.

Soft constraints decide quality.

---

## 18. Local Repair

Local repair runs after the greedy pass.

It tries to fix small problems without regenerating everything.

Repair strategies:

```text
1. Try another teacher.
2. Try another slot.
3. Move a lower-priority single lesson.
4. Swap two compatible lessons.
5. Reassign overloaded teacher lessons.
6. Move low-priority subjects to free space.
```

A repair is accepted only if:

```text
hard conflicts decrease
no new hard conflict is created
required placed count improves or score improves
locked entries are preserved
```

---

## 19. Section-Level Backtracking

If repair fails, bounded section-level backtracking should run.

It only backtracks the affected section, not the whole school.

Example:

```text
Problem:
    G6-B ART missing 1 period

Backtracking scope:
    only G6-B
    only unlocked entries
    prefer low-priority subjects
    bounded depth
```

Suggested limits:

```text
maxDepth = 3 to 8
maxAttempts = configurable
timeLimitMs = configurable
only affected section
only unlocked entries
```

This improves results without high hardware cost.

---

## 20. Optional CP-SAT Fallback

CP-SAT / constraint programming should be added later, not immediately.

Use it when:

```text
MRV greedy fails
local repair fails
section backtracking fails
rooms/labs are added
many locked entries exist
the customer requires maximum optimization
```

The normal flow should remain fast:

```text
MRV Greedy
→ Local Repair
→ Section Backtracking
→ Optional Solver
```

---

## 21. Conflict Detection

After scheduling, the system must run full conflict detection.

Hard conflict types:

```text
UNPLACED_BLOCK
TEACHER_DOUBLE_BOOKED
SECTION_DOUBLE_BOOKED
TEACHER_UNAVAILABLE
TEACHER_MUST_BE_FREE
TEACHER_DAILY_LIMIT
TEACHER_WEEKLY_LIMIT
NO_QUALIFIED_TEACHER
TEACHER_FIELD_MISMATCH
SUBJECT_TOO_MANY_CONSECUTIVE
SUBJECT_SAME_DAY_NOT_CONSECUTIVE
SUBJECT_HOURS_INCOMPLETE
LOCKED_ENTRY_CONFLICT
```

Soft warning types:

```text
MAJOR_SUBJECT_LATE
MAJOR_SUBJECT_CLUSTERED
TEACHER_PREFERRED_FREE_USED
TEACHER_LONG_CONSECUTIVE_RUN
LOW_PRIORITY_SUBJECT_EARLY
```

---

## 22. Timetable Score

Recommended scoring model:

```text
score starts at 1000
hard conflicts block publishing
soft conflicts subtract points
```

Example penalties:

```text
Major subject late: -30
Teacher Preferred_Free used: -20
Teacher long run: -15
Major subjects clustered: -25
Low-priority subject early: -15
```

Example:

```text
1000
-30 Math late
-20 Preferred_Free used
-15 teacher long run
= 935
```

---

## 23. Current Scheduler Results

Generated timetable examples:

```text
timetable_id 4 = Term 1 Draft 1
score: 800
placed: 118
conflicts: 2

timetable_id 5 = Term 1 Draft 2
score: 900
placed: 119
conflicts: 1

timetable_id 6 = Term 1 Draft 3
score: 900
placed: 119
conflicts: 1

API-generated later drafts also succeeded, including timetable 12.
```

Current known scheduling gap:

```text
conflict type: UNPLACED_BLOCK
section: 1 / G6-B
subject: 7 / ART
missing: exactly 1 period
```

Current sample result:

```text
119 / 120 required periods placed
```

This means the platform works, but the repair/backtracking engine needs improvement to reach complete scheduling.

---

## 24. Console Runner

Dedicated project:

```text
src/SchoolTimetable.Runner
```

Purpose:

```text
execute timetable generation directly against live PostgreSQL
verify scheduler end-to-end before using the API
```

Used successfully to generate:

```text
Term 1 Draft 1
Term 1 Draft 2
Term 1 Draft 3
```

---

## 25. ASP.NET Core API

Dedicated API project:

```text
src/SchoolTimetable.Api
```

### Scalar/OpenAPI

```text
OpenAPI JSON:
http://localhost:5263/openapi/v1.json

Scalar UI:
http://localhost:5263/scalar
```

---

## 26. Implemented API Endpoints

### Timetable endpoints

```http
POST   /api/timetables/generate
GET    /api/timetables/{id}
GET    /api/timetables/{id}/sections/{sectionId}
GET    /api/timetables/{id}/teachers/{teacherId}
GET    /api/timetables/{id}/conflicts
GET    /api/timetables/{id}/locked-entries
PUT    /api/timetables/{id}/entries/lock
DELETE /api/timetables/{id}/entries/{entryId}/lock
```

### Master-data endpoints

```http
GET /api/master-data/terms
GET /api/master-data/sections
GET /api/master-data/subjects
GET /api/master-data/teachers
GET /api/master-data/teachers/{teacherId}/availability?termId=1
```

---

## 27. Verified API Behavior

### Generation works

Example response:

```json
{
  "timetableId": 12,
  "score": 900,
  "placedEntryCount": 119,
  "conflictCount": 1,
  "warnings": []
}
```

### Timetable summary works

Example:

```text
timetableId: 7
status: Generated
score: 900
generationNotes: Placed 119 entries with 1 conflicts.
```

### Section timetable reads work

The section timetable endpoint returns real generated section schedules.

The remaining sample gap matches the unplaced ART slot.

### Conflict endpoint works

Example:

```text
UNPLACED_BLOCK
sectionId = 1
subjectId = 7
description = block could not be placed
```

### Teacher availability endpoint works

Example statuses:

```text
Available
Preferred_Free
```

---

## 28. Local Development Setup

### 1. Start PostgreSQL

```bash
docker compose up -d
```

### 2. Apply database scripts / migrations

If using the migration wrapper:

```bash
./postgres/scripts/run-migrations.sh
```

If manually applying SQL, apply in order:

```text
postgres/00_create_database.sql
postgres/01_school_timetable_schema.sql
postgres/02_reference_seed.sql
postgres/03_bootstrap_sample_data.sql
postgres/05_sample_school_seed.sql
```

### 3. Restore packages

If NuGet has issues, use:

```bash
dotnet nuget locals all --clear
dotnet restore --disable-parallel
```

### 4. Build solution

```bash
dotnet build
```

### 5. Run console scheduler

```bash
dotnet run --project src/SchoolTimetable.Runner
```

### 6. Run API

```bash
dotnet run --project src/SchoolTimetable.Api
```

### 7. Open Scalar

```text
http://localhost:5263/scalar
```

---

## 29. Known Problems Fixed

### 1. NuGet restore/network friction

Problem:

```text
NuGet package download was unreliable.
```

Fix:

```text
DNS and HTTPS reachability checked.
NuGet caches cleared.
Restore succeeded with --disable-parallel.
```

### 2. EF model key issue

Problem:

```text
SchoolDay requires a primary key.
```

Fix:

```text
Configured explicit primary keys in SchoolTimetableDbContext.
```

### 3. Wrong conflict column names

Problem:

```text
EF tried to insert into entry_id1.
PostgreSQL schema had entry_id_1.
```

Fix:

```text
Explicit column mapping for entry_id_1 and entry_id_2.
```

### 4. Snake_case override issue

Problem:

```text
snake_case conversion ran after explicit overrides and broke mappings.
```

Fix:

```text
Reordered model configuration.
```

### 5. Scalar request-body binding failure

Problem:

```text
Scalar sent numeric values in a way minimal API JSON binding rejected termId.
```

Fix:

```text
Switched endpoint to explicit JSON body parsing.
Added tolerant converters for int, int?, long, long?.
```

### 6. Local HTTPS redirect warning

Problem:

```text
UseHttpsRedirection caused local dev friction.
```

Fix:

```text
Removed HTTPS redirect for easier localhost testing.
```

### 7. Windows DLL lock on rebuild

Problem:

```text
Old running API process locked DLLs during rebuild.
```

Fix:

```text
Stop running API process before rebuilding.
```

---

## 30. What The System Can Do Now

The backend can already:

```text
load dynamic timetable structure per term
generate timetable drafts
persist timetable entries
persist conflicts
expose generation through API
expose section timetable views
expose teacher timetable views
expose conflict views
expose master data reads
expose teacher availability reads
support locked entries manually
run through Scalar/OpenAPI
```

This is enough for backend testing and iterative product development.

---

## 31. What Is Still Missing

### 1. Full scheduler completion

Current gap:

```text
G6-B ART missing 1 period
119/120 placed
```

Need:

```text
120/120 placed
0 hard conflicts
```

### 2. Publish/finalize workflow

Not implemented yet:

```text
publish timetable
finalize timetable
mark one timetable as official/published
archive previous published timetable
publish audit
```

### 3. Generate-from-locked workflow

Current status:

```text
locked source input exists internally
API workflow is not fully exposed yet
```

Need endpoint:

```http
POST /api/timetables/generate-from-locked
```

### 4. Master-data write endpoints

Currently read-only for:

```text
terms
sections
subjects
teachers
teacher availability
```

Need write endpoints for:

```text
teacher availability update
section subject requirement update
teacher subject assignment update
subject CRUD
teacher CRUD
section CRUD
```

### 5. Auth and user management

Missing:

```text
authentication
authorization
roles
permissions
```

Suggested roles:

```text
Admin
SchedulerManager
Teacher
Viewer
```

### 6. Frontend/UI

Current state:

```text
API + Scalar only
no end-user application UI yet
```

---

## 32. Recommended Roadmap

### Phase 1 — Scheduler completion

Goal:

```text
120/120 placed
0 hard conflicts
```

Tasks:

```text
1. Add placement rejection diagnostics.
2. Track why blocks fail.
3. Improve low-priority repair.
4. Add bounded section-level backtracking.
5. Re-test sample data until G6-B ART is placed.
```

Acceptance:

```text
Generated timetable has no UNPLACED_BLOCK.
Required placed count equals required total.
Hard conflict count = 0.
```

---

### Phase 2 — Publish/finalize workflow

Add endpoints:

```http
POST /api/timetables/{id}/submit-review
POST /api/timetables/{id}/approve
POST /api/timetables/{id}/publish
POST /api/timetables/{id}/archive
```

Publish rules:

```text
re-run conflict detection
block if hard conflicts exist
block if required lessons are missing
archive previous published timetable
publish in transaction
write publish audit record
```

---

### Phase 3 — Generate from locked entries

Add endpoint:

```http
POST /api/timetables/generate-from-locked
```

Behavior:

```text
copy locked entries from source timetable
validate locked entries
treat locked entries as hard constraints
generate remaining entries
save new draft
```

---

### Phase 4 — Master-data write APIs

Priority endpoints:

```http
PUT /api/teachers/{teacherId}/availability
PUT /api/sections/{sectionId}/requirements
PUT /api/teachers/{teacherId}/subjects
POST /api/subjects
PUT /api/subjects/{id}
POST /api/teachers
PUT /api/teachers/{id}
POST /api/sections
PUT /api/sections/{id}
```

Validation required:

```text
section requirement total <= dynamic profile capacity
teacher subjects must match teacher field
availability slot must belong to term
invalid data cannot be saved
```

---

### Phase 5 — Dynamic profile validation

Add endpoints:

```http
GET  /api/terms/{termId}/capacity
POST /api/terms/{termId}/validate-profile-change
POST /api/terms/{termId}/apply-profile
```

When profile changes:

```text
recalculate active slots
recalculate section capacity
recalculate teacher max
validate section requirements
block generation if requirements exceed capacity
```

---

### Phase 6 — Subject reduction workflow

When the school reduces days, requirements may exceed capacity.

Add:

```http
POST /api/terms/{termId}/suggest-requirement-reduction
POST /api/terms/{termId}/approve-requirement-reduction
```

Rules:

```text
never reduce subject hours silently
protect major subjects first
reduce low-priority subjects first
respect minimum_weekly_periods
admin must approve final reduction
```

---

### Phase 7 — API hardening and tests

Add tests for:

```text
generation success
impossible generation fails validation
publish with hard conflict fails
publish clean timetable succeeds
lock entry works
unlock entry works
generate-from-locked preserves locks
teacher availability update affects generation
profile reduction recalculates capacity
```

---

### Phase 8 — Auth/RBAC

Roles:

```text
Admin
SchedulerManager
Teacher
Viewer
```

Permissions:

```text
Admin: all actions
SchedulerManager: generate/review/manage timetable
Teacher: view own timetable/update own availability
Viewer: view published timetable
```

---

### Phase 9 — Frontend UI

Suggested screens:

```text
Dashboard
Term profile manager
Subject requirements manager
Teacher availability editor
Timetable generator
Conflict diagnostics
Manual timetable editor
Publish workflow
Teacher timetable view
Section timetable view
Reports
```

---

### Phase 10 — Reports and exports

Reports:

```text
teacher load report
section subject coverage report
conflict summary report
teacher availability report
unplaced lessons report
published timetable export
```

Exports:

```text
PDF
Excel
printable teacher timetable
printable section timetable
```

---

### Phase 11 — Advanced optimization

Add later:

```text
room constraints
lab constraints
substitute teachers
teacher absence handling
teacher load balancing optimizer
major subject distribution optimizer
CP-SAT fallback
```

---

## 33. Zero-Hard-Conflict Checklist

Before publishing, every timetable must pass:

```text
[ ] Required lessons placed = required lessons total
[ ] Hard conflict count = 0
[ ] No UNPLACED_BLOCK conflicts
[ ] No teacher double-booking
[ ] No section double-booking
[ ] No teacher unavailable violations
[ ] No teacher Must_Be_Free violations
[ ] No teacher daily limit violations
[ ] No teacher weekly limit violations
[ ] No teacher qualification violations
[ ] No teacher field mismatch
[ ] No subject sequence violations
[ ] No invalid locked entries
[ ] Score >= configured minimum
[ ] Previous published timetable archived
[ ] Publish audit row created
```

---

## 34. Development Principles

### Do

```text
Use slot_id everywhere for scheduling.
Load data once into a term snapshot.
Schedule in memory.
Save entries/conflicts in bulk.
Validate before generation.
Detect conflicts after generation.
Block publish on hard conflicts.
Keep dynamic profile as source of truth.
Use repair/backtracking before solver fallback.
```

### Do not

```text
Do not hardcode 5×6 assumptions.
Do not query the database inside the placement loop.
Do not silently reduce subject hours.
Do not move locked entries.
Do not publish with hard conflicts.
Do not add frontend before backend workflow is safe.
Do not use CP-SAT as the default first engine yet.
```

---

## 35. Final Summary

This project currently has a working backend-first timetable platform:

```text
PostgreSQL is live.
The data model is dynamic.
The scheduler works.
The API works.
Scalar works.
Diagnostics exist.
Manual lock support exists.
Only one sample scheduling gap remains.
```

The next highest-value milestone is:

```text
Reach 120/120 placed lessons with 0 hard conflicts,
then add publish/finalize workflow.
```

The final production rule is:

```text
The system may generate imperfect drafts,
but it must never publish a timetable with unresolved hard conflicts.
```
