-- Run once against an existing database with the original ticket_batches schema.
ALTER TABLE ticket_batches
    DROP CHECK ck_tb_recipients,
    DROP INDEX ix_batches_status,
    DROP COLUMN recipients_json,
    DROP COLUMN face_value,
    DROP COLUMN expiry_date,
    DROP COLUMN status,
    DROP COLUMN attempts,
    DROP COLUMN completed_at;
