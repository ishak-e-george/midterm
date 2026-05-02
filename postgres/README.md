# PostgreSQL Database Package

This folder contains a profile-driven PostgreSQL schema for the school timetable product. The scheduling unit is `slot_id` from `term_time_slots`, not hardcoded `day_id + period_id`.

## Files

- `00_create_database.sql`: optional `psql` bootstrap to create the target database if it does not exist
- `01_school_timetable_schema.sql`: schema, constraints, indexes, views, slot-refresh function, and `updated_at` triggers
- `02_reference_seed.sql`: idempotent reference seed for global weekdays, a starter `Standard 5x6` profile, its day/period definitions, and the constraint registry
- `03_bootstrap_sample_data.sql`: starter academic year and term linked to the default profile, then slot generation
- `04_smoke_queries.sql`: quick verification queries for profile metrics and active slots
- `05_sample_school_seed.sql`: starter school master data for subjects, sections, teachers, requirements, and availability
- `06_sample_school_smoke_queries.sql`: verification queries for the sample school dataset
- `07_latest_timetable_report.sql`: compact view of the most recently generated timetable
- `08_generation_diagnostics.sql`: post-generation quality diagnostics for teacher load, section coverage, and conflicts
- `init/`: Docker/Postgres entrypoint wrapper scripts for container bootstrap
- `migrations/`: forward-only migration area for changes after the baseline is deployed
- `scripts/run-migrations.sh`: repeatable migration runner for containerized deployments

## Apply Order

```sql
\c postgres
\set db_name school_timetable
\i postgres/00_create_database.sql
\c school_timetable
\i postgres/01_school_timetable_schema.sql
\i postgres/02_reference_seed.sql
\i postgres/03_bootstrap_sample_data.sql
\i postgres/04_smoke_queries.sql
```

Or from PowerShell:

```powershell
psql -d postgres -v db_name=school_timetable -f .\postgres\00_create_database.sql
psql -d school_timetable -f .\postgres\01_school_timetable_schema.sql
psql -d school_timetable -f .\postgres\02_reference_seed.sql
psql -d school_timetable -f .\postgres\03_bootstrap_sample_data.sql
psql -d school_timetable -f .\postgres\04_smoke_queries.sql
psql -d school_timetable -f .\postgres\05_sample_school_seed.sql
psql -d school_timetable -f .\postgres\06_sample_school_smoke_queries.sql
```

## Docker Wrapper

The repo now includes:

- [docker-compose.yml](C:/Users/HP/Desktop/Mid/docker-compose.yml)
- [.env.example](C:/Users/HP/Desktop/Mid/.env.example)
- [postgres/init](C:/Users/HP/Desktop/Mid/postgres/init)

Usage:

```powershell
Copy-Item .env.example .env
docker compose up -d
```

On first startup, Postgres will automatically run:

1. `01_school_timetable_schema.sql`
2. `02_reference_seed.sql`
3. `03_bootstrap_sample_data.sql`

through `/docker-entrypoint-initdb.d`.

Notes:

- `00_create_database.sql` is for manual `psql` setup and is not used by the container path.
- The init scripts only run automatically on the first creation of the Postgres data volume.
- The container mounts the full `postgres/` folder read-only at `/workspace-postgres` so the init wrappers can include the canonical SQL files directly.
- If you change init SQL and need a clean re-run, remove the volume and recreate the container.

## Migration Runner

For existing databases, use the one-off migration service instead of relying on init scripts:

```powershell
docker compose --profile tools run --rm postgres-migrate
```

This service:

- waits for Postgres to become healthy
- creates a `schema_migrations` ledger table if needed
- applies `postgres/migrations/V*.sql` in filename order
- records each applied migration version exactly once

## Dynamic Model

- `school_days` is global reference data for Monday through Sunday.
- `timetable_profiles` defines the shape of a teaching week.
- `timetable_profile_days` selects which weekdays a profile uses and in what order.
- `timetable_profile_periods` defines periods per day for a profile.
- `terms` points to one `timetable_profile`.
- `term_time_slots` materializes the actual schedulable slots for that term.
- `teacher_availability`, `timetable_entries`, and `timetable_conflicts` all depend on `slot_id`.

## Helper Objects

- `v_term_profile_metrics`: calculates profile-derived weekly and daily capacity per term
- `v_term_active_slots`: exposes slot metadata with day and period details for schedulers and reports
- `refresh_term_time_slots(term_id)`: rebuilds a term's slot map from its profile

Example:

```sql
SELECT refresh_term_time_slots(1);
SELECT * FROM v_term_active_slots WHERE term_id = 1 ORDER BY slot_order;
SELECT * FROM v_term_profile_metrics WHERE term_id = 1;
```

## PostgreSQL Notes

- SQL Server `IDENTITY` was converted to `GENERATED ALWAYS AS IDENTITY`.
- `BIT` was converted to `boolean`.
- `DATETIME2` was converted to `timestamptz`.
- SQL Server filtered indexes were converted to Postgres partial indexes.
- SQL Server `INCLUDE` indexes were preserved where Postgres supports them.
- `updated_at` is maintained by triggers on mutable tables.

## Build Sequence

1. Seed or create a timetable profile.
2. Insert the academic year and term, linking the term to a profile.
3. Populate `term_time_slots` with `SELECT refresh_term_time_slots(term_id);`
4. Insert subjects, grades, sections, requirements, and teachers.
5. Insert teacher availability against `slot_id`.
6. Generate timetable entries against `slot_id`.

## Starter Bootstrap

The sample bootstrap creates:

- academic year `2026/2027`
- term `Term 1`
- profile `Standard 5x6`
- 30 generated term slots

Adjust [03_bootstrap_sample_data.sql](C:/Users/HP/Desktop/Mid/postgres/03_bootstrap_sample_data.sql) if your school year or term dates differ.

## Sample School Seed

The sample school seed adds:

- 7 subject fields
- 8 subjects
- 2 grades and 4 sections
- 9 teachers with qualification mappings
- section requirements totaling 30 periods per section
- teacher availability rows for every teacher and active slot in `Term 1`

## Validation Split

The database enforces structural integrity and anti-corruption constraints. Cross-row scheduling rules still belong in the scheduler and pre-validation layer, including:

- `SUM(weekly_periods_required) <= weekly_slots` from `v_term_profile_metrics`
- teacher qualification checks that combine `teacher_fields` and `teacher_subjects`
- same-subject distribution rules across a profile day or week
- teacher daily and weekly teaching-load calculations using profile metrics plus any teacher overrides
