\echo ==== Term Profile Metrics ====
SELECT *
FROM v_term_profile_metrics
ORDER BY term_id;

\echo ==== Active Slots ====
SELECT
    term_id,
    slot_id,
    slot_order,
    day_name,
    period_number,
    start_time,
    end_time,
    period_label
FROM v_term_active_slots
ORDER BY term_id, slot_order;

