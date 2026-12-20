# Placar

**Passagem independente.** Pelos capítulos e pelo kit reconstruí o ranking com empates, a súmula de versões crescentes e a reconstrução em paralelo. A aula 08 aceita 3, depois 4 e recusa de novo 3. A advertência final sobre `tonumber` deixa aberta a decisão executável para o tipo `bigint` criado na aula 05. Comparei no papel dois vizinhos em torno de 2 elevado a 53 e a passagem de 9 para 10, que também elimina uma comparação textual ingênua.

**Confronto e correção.** O script da referência convertia os argumentos em números de Lua. A aula 08 compara decimais positivos canônicos por comprimento e dígitos, com teto de `long`. A nova prova exige igualdade no controle numérico da bancada e distinção na escrita corrigida, além da recusa de entradas inválidas e do retorno à versão antiga. O anexo confere com a referência. Os números grandes são entradas sintéticas do Redis e a política não impede retrocesso depois da expiração da chave.
