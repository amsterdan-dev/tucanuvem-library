CREATE TABLE IF NOT EXISTS mapas (
    sessao uuid PRIMARY KEY,
    versao integer NOT NULL CHECK (versao >= 0),
    livres integer[] NOT NULL
);
GRANT SELECT, INSERT, UPDATE ON mapas TO caixa;
