CREATE TABLE IF NOT EXISTS pedido (
    turno text REFERENCES turno(nome),
    chave text CHECK (btrim(chave) <> ''),
    pessoa text NOT NULL,
    resultado text NOT NULL CHECK (resultado IN
        ('liberada','ausente','inativa','sem-cobertura')),
    PRIMARY KEY (turno,chave)
);
