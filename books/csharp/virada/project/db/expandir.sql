BEGIN;
SET LOCAL lock_timeout = '2s';
ALTER TABLE agenda ADD COLUMN IF NOT EXISTS canal text NOT NULL DEFAULT 'balcao';
COMMIT;
