BEGIN;
ALTER TABLE labels ADD COLUMN printed_at timestamptz;
COMMIT;
