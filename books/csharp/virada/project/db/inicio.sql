\getenv chave VIRADA_CHAVE
CREATE ROLE balcao LOGIN PASSWORD :'chave';
CREATE TABLE agenda (
    oficina uuid NOT NULL,
    pedido uuid NOT NULL,
    cliente text NOT NULL CHECK (length(cliente) BETWEEN 1 AND 60),
    horario timestamptz NOT NULL,
    PRIMARY KEY (oficina, pedido),
    UNIQUE (oficina, horario)
);
GRANT SELECT, INSERT ON agenda TO balcao;
