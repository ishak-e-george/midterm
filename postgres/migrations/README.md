# Migration Strategy

Current baseline migrations:

- `V20260502_001__baseline_schema.sql`
- `V20260502_002__reference_seed.sql`
- `V20260502_003__bootstrap_sample_data.sql`

For changes after the baseline is deployed, add forward-only migration files here with sortable names, for example:

- `V20260502_001__add_rooms.sql`
- `V20260502_002__add_teacher_unavailability_reason.sql`

Guidelines:

- Never edit an already deployed migration.
- Keep one change-set per file.
- Write migrations to be explicit and reversible where practical.
- Put data backfills in the same migration only when they are required for integrity.
- Update the root baseline SQL only when intentionally refreshing the project bootstrap for new environments.

Recommended workflow:

1. Create the new migration file in `postgres/migrations/`.
2. Run it with the `postgres-migrate` compose service or your deployment pipeline.
3. Apply it to non-production first.
4. Update application code to depend on the new shape.
5. If the change should exist in greenfield installs, fold it into the baseline files after validation.
