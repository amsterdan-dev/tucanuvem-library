\set ON_ERROR_STOP on
COPY (SELECT id,nome FROM patio.categorias ORDER BY id) TO STDOUT;
COPY (SELECT id,nome,categoria,encode(arquivo,'hex') FROM patio.itens ORDER BY id) TO STDOUT;
