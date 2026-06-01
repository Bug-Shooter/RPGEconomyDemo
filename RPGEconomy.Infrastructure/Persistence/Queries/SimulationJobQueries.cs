namespace RPGEconomy.Infrastructure.Persistence.Queries;

public static class SimulationJobQueries
{
    public const string GetById = """
        SELECT id,
               world_id AS WorldId,
               days,
               idempotency_key AS IdempotencyKey,
               request_hash AS RequestHash,
               days_completed AS DaysCompleted,
               status,
               created_at_utc AS CreatedAtUtc,
               started_at_utc AS StartedAtUtc,
               completed_at_utc AS CompletedAtUtc,
               error,
               result_json AS ResultJson,
               last_progress_at_utc AS LastProgressAtUtc
        FROM simulation_jobs
        WHERE id = @Id;
        """;

    public const string GetByIdempotencyKey = """
        SELECT id,
               world_id AS WorldId,
               days,
               idempotency_key AS IdempotencyKey,
               request_hash AS RequestHash,
               days_completed AS DaysCompleted,
               status,
               created_at_utc AS CreatedAtUtc,
               started_at_utc AS StartedAtUtc,
               completed_at_utc AS CompletedAtUtc,
               error,
               result_json AS ResultJson,
               last_progress_at_utc AS LastProgressAtUtc
        FROM simulation_jobs
        WHERE idempotency_key = @IdempotencyKey;
        """;

    public const string GetActiveByWorldId = """
        SELECT id,
               world_id AS WorldId,
               days,
               idempotency_key AS IdempotencyKey,
               request_hash AS RequestHash,
               days_completed AS DaysCompleted,
               status,
               created_at_utc AS CreatedAtUtc,
               started_at_utc AS StartedAtUtc,
               completed_at_utc AS CompletedAtUtc,
               error,
               result_json AS ResultJson,
               last_progress_at_utc AS LastProgressAtUtc
        FROM simulation_jobs
        WHERE world_id = @WorldId
          AND status IN (0, 1, 4)
        ORDER BY created_at_utc
        LIMIT 1;
        """;

    public const string GetByWorldId = """
        SELECT id,
               world_id AS WorldId,
               days,
               idempotency_key AS IdempotencyKey,
               request_hash AS RequestHash,
               days_completed AS DaysCompleted,
               status,
               created_at_utc AS CreatedAtUtc,
               started_at_utc AS StartedAtUtc,
               completed_at_utc AS CompletedAtUtc,
               error,
               result_json AS ResultJson,
               last_progress_at_utc AS LastProgressAtUtc
        FROM simulation_jobs
        WHERE world_id = @WorldId
        ORDER BY created_at_utc DESC
        LIMIT @Limit;
        """;

    public const string GetStaleActive = """
        SELECT id,
               world_id AS WorldId,
               days,
               idempotency_key AS IdempotencyKey,
               request_hash AS RequestHash,
               days_completed AS DaysCompleted,
               status,
               created_at_utc AS CreatedAtUtc,
               started_at_utc AS StartedAtUtc,
               completed_at_utc AS CompletedAtUtc,
               error,
               result_json AS ResultJson,
               last_progress_at_utc AS LastProgressAtUtc
        FROM simulation_jobs
        WHERE status IN (0, 1, 4)
          AND last_progress_at_utc <= @StaleBeforeUtc
        ORDER BY last_progress_at_utc
        LIMIT @Limit;
        """;

    public const string Insert = """
        INSERT INTO simulation_jobs (
            world_id,
            days,
            idempotency_key,
            request_hash,
            days_completed,
            status,
            created_at_utc,
            last_progress_at_utc,
            started_at_utc,
            completed_at_utc,
            error,
            result_json)
        VALUES (
            @WorldId,
            @Days,
            @IdempotencyKey,
            @RequestHash,
            @DaysCompleted,
            @Status,
            @CreatedAtUtc,
            @LastProgressAtUtc,
            @StartedAtUtc,
            @CompletedAtUtc,
            @Error,
            CAST(@ResultJson AS jsonb))
        RETURNING id;
        """;

    public const string Update = """
        UPDATE simulation_jobs
        SET world_id = @WorldId,
            days = @Days,
            idempotency_key = @IdempotencyKey,
            request_hash = @RequestHash,
            days_completed = @DaysCompleted,
            status = @Status,
            created_at_utc = @CreatedAtUtc,
            last_progress_at_utc = @LastProgressAtUtc,
            started_at_utc = @StartedAtUtc,
            completed_at_utc = @CompletedAtUtc,
            error = @Error,
            result_json = CAST(@ResultJson AS jsonb)
        WHERE id = @Id;
        """;

    public const string Delete = """
        DELETE FROM simulation_jobs
        WHERE id = @Id;
        """;
}
