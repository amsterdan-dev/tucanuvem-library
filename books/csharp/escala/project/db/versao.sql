CREATE SEQUENCE IF NOT EXISTS numero_edicao;
ALTER TABLE presenca
    ADD COLUMN IF NOT EXISTS fim integer NOT NULL DEFAULT 18 CHECK (fim BETWEEN 1 AND 24),
    ADD COLUMN IF NOT EXISTS versao bigint NOT NULL DEFAULT nextval('numero_edicao');

CREATE OR REPLACE FUNCTION trocar_versao() RETURNS trigger
LANGUAGE plpgsql AS $$
BEGIN
    NEW.versao := nextval('numero_edicao');
    RETURN NEW;
END $$;

CREATE OR REPLACE TRIGGER nova_versao BEFORE UPDATE ON presenca
FOR EACH ROW EXECUTE FUNCTION trocar_versao();
