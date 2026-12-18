\getenv chave ESCALA_CHAVE
CREATE ROLE plantao LOGIN PASSWORD :'chave';
CREATE SCHEMA escala AUTHORIZATION plantao;
ALTER ROLE plantao IN DATABASE feira SET search_path = escala, pg_catalog;
