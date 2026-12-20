\set ON_ERROR_STOP on
\set app `cat /run/lab/app`
\set copia `cat /run/lab/copia`
CREATE ROLE app_tarefas LOGIN CONNECTION LIMIT 12 PASSWORD :'app';
CREATE ROLE fluxo LOGIN REPLICATION PASSWORD :'copia';
CREATE DATABASE tarefas;
REVOKE ALL ON DATABASE tarefas FROM PUBLIC;
GRANT CONNECT ON DATABASE tarefas TO app_tarefas;
\connect tarefas
\set ON_ERROR_STOP on
BEGIN;
SET LOCAL lock_timeout='2s';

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
GRANT USAGE ON SCHEMA patio TO app_tarefas;
GRANT SELECT, INSERT, UPDATE(nome) ON patio.categorias TO app_tarefas;
GRANT SELECT, INSERT, UPDATE(arquivo) ON patio.itens TO app_tarefas;
COMMIT;
CREATE TABLE patio.recibos(chave varchar(80) PRIMARY KEY,id int NOT NULL REFERENCES patio.itens(id),nome text NOT NULL,categoria text NOT NULL);
GRANT SELECT, INSERT ON patio.recibos TO app_tarefas;
INSERT INTO patio.categorias(nome) VALUES ('Esmalte');
INSERT INTO patio.itens(nome,categoria) VALUES ('Pintar a travessa',1);
