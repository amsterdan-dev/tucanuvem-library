\set ON_ERROR_STOP on
BEGIN;
SET LOCAL lock_timeout='2s';
SET LOCAL ROLE :"dono";
ALTER TABLE patio.itens ADD COLUMN IF NOT EXISTS origem text NOT NULL DEFAULT 'ateliê';
COMMIT;
