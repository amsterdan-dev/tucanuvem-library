# Galeria · caderno de engenharia

A galeria do bairro abre uma mostra de gravuras. Um totem antigo exibe apenas títulos. Um guia digital precisa de autoria e páginas pequenas. Há uma peça embargada e as notas da equipe são reservadas. O volume apresenta GraphQL em ASP.NET Core com operações próprias, dados fictícios e PostgreSQL. Galeria nomeia o lugar de encontro e a coleção. Moldura restringiria o assunto a uma peça. Espera-se leitura de HTTP, SQL, C# e tarefas assíncronas.

## Prova planejada antes da escrita

| Capítulo | Decisão | Falha e recuperação | Transferência |
| --- | --- | --- | --- |
| 01 | Selecionar o mínimo | Recusar excesso no totem | Aplicativo móvel |
| 02 | Dar tipos à seleção | Bloquear campo inexistente antes de ler | Contrato |
| 03 | Resolver sob demanda | Contar execuções do campo aninhado | Conversão de preços |
| 04 | Servir uma operação | Detectar falha de transporte | API interna |
| 05 | Vincular argumentos | Erro de entrada não é busca vazia | Formulário |
| 06 | Restringir obra por identidade | Bloquear pela lista e pelo identificador | Equipes |
| 07 | Preservar resposta parcial | Medir propagação do nulo e testar autorização | Prontuário fictício |
| 08 | Medir o N+1 | Contar comandos até o PostgreSQL e eliminar consulta dispensável | Relatório |
| 09 | Buscar autores em lote | Reduzir consultas sem trocar a autoria | Catálogo |
| 10 | Limitar a janela | Inserir durante a visita e atravessar a próxima página | Mural |
| 11 | Proteger orçamento | Barrar consulta larga antes do banco | Telas abertas |
| 12 | Evoluir esquema | Repetir seleção antiga com campo desaconselhado | Aplicativo sem atualização |
| 13 | Alterar a legenda | Disputar a mesma revisão | Editor |
| 14 | Ensaiar abertura | Verificar contratos, SQL, custo e escopo na rede | Entrega |

## Reconstrução e material

Leia o [sumário](../pt-br/Sum%C3%A1rio.md) e extraia o pacote em uma pasta vazia. O script de validação compara os arquivos e todos os blocos C# com o que o estudante recebe. A bancada usa PostgreSQL de confiança na rede interna, obras fictícias e permissões simuladas. Só os clientes HTTP de teste acessam Kestrel pela interface de retorno. Recria as tabelas obra e artista. Uma execução de cada vez. Anote o nome gerado e continue nesse terminal. Para reabrir a mesma bancada, exporte `COMPOSE_PROJECT_NAME` com o nome anotado. Dê um nome novo a cada cópia para impedir que uma esvazie as tabelas da outra.

```bash
sufixo=$(docker run --rm --network none --entrypoint cat mcr.microsoft.com/dotnet/sdk:10.0.405 /proc/sys/kernel/random/uuid) || exit 1
export COMPOSE_PROJECT_NAME="galeria-${sufixo:?}"
echo "$COMPOSE_PROJECT_NAME"
docker compose build dev
docker compose up -d --wait db
docker compose run --rm -T dev bash montar 01 aula
docker compose run --rm -T dev bash validar
```

A versão abreviada preserva `./m dotnet`, `./m shell`, `./m aula NN`, `./m erro NN` e `./m sql`. Na raiz do acervo execute `bash .github/validar-livro.sh galeria`. Para remontar o pacote a partir da referência, execute em `project` a lista positiva. O código gerado de terceiros permanece no ambiente de construção, fora do pacote.

```bash
docker run --rm --network none --user "$(id -u):$(id -g)" \
  -v "$PWD:/livro:ro" -v "$PWD/../pt-br/arquivos:/saida" -w /livro \
  mcr.microsoft.com/dotnet/sdk:10.0.405 bash -eco pipefail \
  'bash scripts/arquivos | tar --mtime=@0 --owner=0 --group=0 --numeric-owner -T - -cf - | gzip -n > /saida/galeria.tar.gz'
```

## Parecer técnico e pedagógico de 19/12/2026

- **Ensaios técnicos.** .NET SDK 10.0.405, GraphQL, GraphQL.DataLoader e GraphQL.SystemTextJson 8.8.5, Npgsql 10.0.4 e PostgreSQL 18.7. O teste em rede detectou dependência de executor ausente ao contrário da primeira prova em memória. Corrigido o caminho de resolução. JSON truncado dá 400. Visitante e equipe receberam visões distintas. Tornar a nota obrigatória propagou o nulo até a obra. A paginação continuou com 3 e 5 após 1 e 2, sem a 4.
- **Conferência.** Medições de comandos de leitura dentro dos métodos do projeto, fora da preparação. A primeira lista com autoria precisou de 4 consultas, depois de 2. O lote devolveu Luz, Bia e Luz mesmo com artistas em ordem inversa. A consulta com custo 28 foi recusada pelo código COMPLEXITY sob limite 18 e passou com o teto 300. A barreira de edição levou as duas conexões à mesma revisão. Uma alteração venceu a disputa e deixou a revisão 2. Usando essa revisão, a edição seguinte gravou Ar na revisão 3. A última alteração levou a obra 2 a Sol na revisão 2 sem modificar Ar. A API leu o contrato antigo, o novo, a seleção excessiva e o novo após outra assinatura de artista com 1, 2, 0 e 2 leituras.
- **Limites e didática.** Adaptador de transporte parcial, sem login externo ou implantação de um servidor público. Orçamento com pesos locais, contagem em ensaios sequenciais e coleções de brinquedo. Abertura por uma etiqueta de papel, resposta prevista antes de cada teste, mapas de resolução, nulidade, custo e agrupamento inspecionados. Parecer com assistência de IA, sem leitura-piloto humana.
- **Pacote e leitor.** A receita editorial reconstituiu a instalação em volumes novos, comparou os fontes com o pacote e os exemplos em C# com cada página. Passaram as 14 sequências de funcionamento, falha esperada e recuperação. Leitor com 32 testes aprovados. No Chromium em Docker foram conferidos 15 artigos, 38 blocos de código, 83 destinos internos com repetições e cópia por teclado nos 14 capítulos em 360 px claro e 1.280 px escuro. Pavão em fundo #FDC795 na estante. Conferidos foco, Enter, mouse, saída, pausa, movimento reduzido, toque, busca, tela sem JavaScript e sem imagem.

## Contrato de transporte

Na aula 04 a mesma seleção chega como `text/plain` e como JSON. Remover a guarda `HasJsonContentType` permite que os mesmos bytes cheguem ao executor e derruba a asserção de 415. A verificação separa esse erro de mídia do JSON quebrado e do caminho trocado.
