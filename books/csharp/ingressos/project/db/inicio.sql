\getenv senha BANCO_CHAVE
CREATE ROLE caixa LOGIN PASSWORD :'senha';
CREATE TABLE eventos (
    sessao uuid NOT NULL,
    versao integer NOT NULL CHECK (versao > 0),
    operacao uuid NOT NULL,
    tipo text NOT NULL,
    formato integer NOT NULL CHECK (formato > 0),
    dados jsonb NOT NULL,
    PRIMARY KEY (sessao, versao),
    UNIQUE (sessao, operacao)
);
GRANT SELECT, INSERT ON eventos TO caixa;
CREATE DATABASE provas TEMPLATE ingressos;
