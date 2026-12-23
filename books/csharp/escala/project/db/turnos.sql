CREATE TABLE IF NOT EXISTS turno (
    nome text PRIMARY KEY,
    aberto boolean NOT NULL DEFAULT true
);

INSERT INTO turno (nome)
SELECT DISTINCT turno FROM presenca
ON CONFLICT DO NOTHING;
INSERT INTO turno (nome) VALUES
    ('manha'), ('tarde'), ('oficina'), ('leitura'), ('portao'), ('entrada'),
    ('noite'), ('sala'), ('mesa'), ('norte'), ('sul'), ('lote'), ('caixa'),
    ('memoria'), ('final')
ON CONFLICT DO NOTHING;

DO $$
BEGIN
    IF NOT EXISTS (SELECT FROM pg_constraint
                   WHERE conrelid = 'presenca'::regclass AND conname = 'fk_turno') THEN
        ALTER TABLE presenca ADD CONSTRAINT fk_turno
            FOREIGN KEY (turno) REFERENCES turno (nome);
    END IF;
END $$;

CREATE OR REPLACE FUNCTION conferir_turno() RETURNS trigger
LANGUAGE plpgsql AS $$
DECLARE aceita boolean;
BEGIN
    SELECT aberto INTO aceita FROM turno WHERE nome = NEW.turno FOR SHARE;
    IF NOT FOUND THEN
        RAISE EXCEPTION 'Turno não encontrado para a inscrição'
            USING ERRCODE = '23503', CONSTRAINT = 'turno_ausente';
    END IF;
    IF aceita IS FALSE THEN
        RAISE EXCEPTION 'Inscrições encerradas'
            USING ERRCODE = '23514', CONSTRAINT = 'turno_aberto';
    END IF;
    RETURN NEW;
END $$;

CREATE OR REPLACE TRIGGER inscricao_aberta
BEFORE INSERT OR UPDATE OF turno, pessoa ON presenca
FOR EACH ROW EXECUTE FUNCTION conferir_turno();
