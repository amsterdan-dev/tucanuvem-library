CREATE TABLE IF NOT EXISTS presenca (
    turno text NOT NULL,
    pessoa text NOT NULL,
    ativa boolean NOT NULL DEFAULT true,
    PRIMARY KEY (turno, pessoa)
);

CREATE TABLE IF NOT EXISTS recibo (
    turno text NOT NULL,
    pessoa text NOT NULL,
    motivo text NOT NULL CHECK (btrim(motivo) <> ''),
    PRIMARY KEY (turno, pessoa),
    FOREIGN KEY (turno, pessoa) REFERENCES presenca (turno, pessoa)
);
