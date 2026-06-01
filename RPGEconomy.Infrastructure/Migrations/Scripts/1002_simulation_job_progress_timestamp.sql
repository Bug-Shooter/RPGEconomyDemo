ALTER TABLE simulation_jobs
    ADD COLUMN IF NOT EXISTS last_progress_at_utc TIMESTAMPTZ;

UPDATE simulation_jobs
SET last_progress_at_utc = COALESCE(last_progress_at_utc, completed_at_utc, started_at_utc, created_at_utc, now());

ALTER TABLE simulation_jobs
    ALTER COLUMN last_progress_at_utc SET NOT NULL;
