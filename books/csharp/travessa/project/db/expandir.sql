\set ON_ERROR_STOP on
BEGIN;
SET LOCAL lock_timeout='2s';
ALTER TABLE patio.itens ADD COLUMN IF NOT EXISTS origem text NOT NULL DEFAULT 'ateliê';
DO $$
BEGIN
  IF NOT EXISTS (
    SELECT FROM information_schema.columns
    WHERE table_schema='patio' AND table_name='itens' AND column_name='origem'
      AND data_type='text' AND is_nullable='NO'
      AND column_default=(quote_literal('ateliê') || '::text')
  ) THEN
    RAISE EXCEPTION 'origem precisa ser text NOT NULL com valor padrão ateliê';
  END IF;
END $$;
COMMIT;
