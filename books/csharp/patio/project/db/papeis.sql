\set ON_ERROR_STOP on
REVOKE CONNECT ON DATABASE postgres FROM PUBLIC;
REVOKE CONNECT ON DATABASE template1 FROM PUBLIC;
\set chave `cat /run/secrets/tarefas`
CREATE ROLE dono_tarefas NOLOGIN;
CREATE ROLE app_tarefas LOGIN PASSWORD :'chave' CONNECTION LIMIT 12;
\unset chave
CREATE DATABASE tarefas OWNER dono_tarefas;
REVOKE ALL ON DATABASE tarefas FROM PUBLIC;
GRANT CONNECT ON DATABASE tarefas TO app_tarefas;
\set chave `cat /run/secrets/catalogo`
CREATE ROLE dono_catalogo NOLOGIN;
CREATE ROLE app_catalogo LOGIN PASSWORD :'chave' CONNECTION LIMIT 12;
\unset chave
CREATE DATABASE catalogo OWNER dono_catalogo;
REVOKE ALL ON DATABASE catalogo FROM PUBLIC;
GRANT CONNECT ON DATABASE catalogo TO app_catalogo;
\connect tarefas
REVOKE CREATE ON SCHEMA public FROM PUBLIC;
ALTER ROLE app_tarefas IN DATABASE tarefas SET statement_timeout='3500ms';
\connect catalogo
REVOKE CREATE ON SCHEMA public FROM PUBLIC;
ALTER ROLE app_catalogo IN DATABASE catalogo SET statement_timeout='3500ms';
