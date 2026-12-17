BEGIN;
LOCK TABLE labels IN ACCESS EXCLUSIVE MODE;
DO $$
BEGIN
    IF EXISTS (SELECT 1 FROM labels WHERE printed_at IS NOT NULL) THEN
        RAISE EXCEPTION 'Reversão perderia impressões';
    END IF;
END $$;
ALTER TABLE labels DROP COLUMN printed_at;
COMMIT;
