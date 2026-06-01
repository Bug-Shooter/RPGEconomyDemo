ALTER TABLE simulation_jobs
    ADD COLUMN IF NOT EXISTS idempotency_key VARCHAR(200),
    ADD COLUMN IF NOT EXISTS request_hash VARCHAR(128),
    ADD COLUMN IF NOT EXISTS days_completed INT NOT NULL DEFAULT 0,
    ADD COLUMN IF NOT EXISTS result_json JSONB NULL;

UPDATE simulation_jobs
SET idempotency_key = COALESCE(idempotency_key, 'legacy-job-' || id::text),
    request_hash = COALESCE(request_hash, 'legacy-request-' || id::text),
    days_completed = CASE WHEN status = 2 THEN days ELSE days_completed END;

ALTER TABLE simulation_jobs
    ALTER COLUMN idempotency_key SET NOT NULL,
    ALTER COLUMN request_hash SET NOT NULL,
    ADD CONSTRAINT ck_simulation_jobs_idempotency_key_not_blank CHECK (btrim(idempotency_key) <> ''),
    ADD CONSTRAINT ck_simulation_jobs_request_hash_not_blank CHECK (btrim(request_hash) <> ''),
    ADD CONSTRAINT ck_simulation_jobs_days_completed CHECK (days_completed >= 0 AND days_completed <= days);

CREATE UNIQUE INDEX IF NOT EXISTS ux_simulation_jobs_idempotency_key
    ON simulation_jobs (idempotency_key);

CREATE UNIQUE INDEX IF NOT EXISTS ux_simulation_jobs_active_world
    ON simulation_jobs (world_id)
    WHERE status IN (0, 1, 4);
