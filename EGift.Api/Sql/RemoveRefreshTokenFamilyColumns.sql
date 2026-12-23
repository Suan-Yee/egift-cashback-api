-- Run once against an existing database using a schema-owner account.
-- Back up refresh_tokens first. Existing replacement links remain in place.
ALTER TABLE refresh_tokens
    DROP INDEX ix_rt_family,
    DROP COLUMN family_id,
    DROP COLUMN family_started_at,
    ADD INDEX ix_rt_replaced_by (replaced_by_id);
