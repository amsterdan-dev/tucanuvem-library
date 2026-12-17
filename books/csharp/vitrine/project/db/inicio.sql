CREATE TABLE produto(
    loja int NOT NULL,
    codigo int NOT NULL,
    centavos int NOT NULL CHECK (centavos > 0),
    descricao text NOT NULL,
    PRIMARY KEY (loja, codigo)
);
INSERT INTO produto
SELECT l, i, l * 1000 + i, repeat('camisa ', 20)
FROM generate_series(1, 2) l CROSS JOIN generate_series(1, 10000) i;
ANALYZE produto;
CREATE DATABASE provas TEMPLATE vitrine;
