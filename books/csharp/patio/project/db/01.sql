\set ON_ERROR_STOP on
BEGIN;
SET LOCAL lock_timeout='2s';
SET LOCAL ROLE :"dono";
CREATE SCHEMA IF NOT EXISTS patio;
CREATE TABLE IF NOT EXISTS patio.categorias(
  id integer GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
  nome varchar(40) NOT NULL UNIQUE
);
CREATE TABLE IF NOT EXISTS patio.itens(
  id integer GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
  nome varchar(90) NOT NULL,
  categoria integer NOT NULL REFERENCES patio.categorias,
  arquivo bytea CHECK(octet_length(arquivo)<=65536)
);
GRANT USAGE ON SCHEMA patio TO :"usuario";
GRANT SELECT, INSERT, UPDATE(nome) ON patio.categorias TO :"usuario";
GRANT SELECT, INSERT, UPDATE(arquivo) ON patio.itens TO :"usuario";
COMMIT;
