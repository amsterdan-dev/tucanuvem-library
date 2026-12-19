\set ON_ERROR_STOP on
COPY (SELECT id,nome FROM patio.categorias ORDER BY id) TO STDOUT;
COPY (SELECT id,nome,categoria,encode(arquivo,'hex'),
             to_jsonb(i) ? 'origem', to_jsonb(i) ->> 'origem'
      FROM patio.itens i ORDER BY id) TO STDOUT;
