# Avisos · Integrações, filas e processamento assíncrono

Projeto de estudo dos [13 capítulos em português](../pt-br/Sum%C3%A1rio.md). Para construir aos poucos, comece o livro em uma pasta vazia. Para examinar a solução final ou recuperar o fim de uma etapa, use esta pasta.

Nina precisa decidir o que fazer quando o processo cai depois de o provedor aceitar uma mensagem. Aqui você pode provocar a queda e contar separadamente tentativas e efeitos. O provedor HTTP é fictício. O RabbitMQ e o SQLite são reais. Use apenas conteúdo de teste.

## Início rápido

Use um editor, Bash e Docker com Compose para contêineres Linux. O primeiro download de imagens e pacotes requer internet. Execute os comandos da máquina na raiz de `project/` como usuário comum. Se preciso, recupere a permissão com `chmod +x m`. Escolha nome e porta livres e repita os dois `export` nos demais terminais.

```bash
# Máquina A
export COMPOSE_PROJECT_NAME=avisos-estudo
export AVISOS_PORT=5580
./m help
./m up
./m dotnet --version
./m dotnet restore Avisos.slnx
./m build -warnaserror
./m test --no-build --minimum-expected-tests 67
./m provedor
```

Espere SDK 10.0.405, 67 casos e o anúncio da porta interna 5580. O mapeamento da máquina fica no loopback. A primeira partida cria um `.env` com os IDs do usuário e do grupo e acrescenta uma chave de laboratório para o broker. Preserve o arquivo durante a vida do volume. Não o publique nem registre a configuração expandida nos logs.

## O envio interrompido

Em B, use uma bancada com fila vazia e um ID inédito. Mantenha A ativo entre o corte e a consulta. O comando `consumir aceito` interrompe a central de propósito depois do sucesso HTTP e antes da conclusão no SQLite.

```bash
# Máquina B
export COMPOSE_PROJECT_NAME=avisos-estudo
export AVISOS_PORT=5580
id=10000000-0000-0000-0000-000000000002
./m central novo "$id" sem "Retorno confirmado"
./m central publicar
./m central consumir aceito || echo "$?"
./m central consumir
./m central estado "$id"
./m central conciliar "$id"
./m shell
```

```bash
# dev
curl -fsS http://localhost:5580/historico/10000000-0000-0000-0000-000000000002 | jq .
exit
```

Espere `registrado`, `publicado`, 92, `incerto`, `incerto` e `concluido`. O histórico mostra uma tentativa e um efeito. Se o broker ainda não percebeu a queda e `consumir` devolveu `vazio`, repita só essa leitura. Se A foi reiniciado, perdeu seu histórico em memória. Uma consulta sem evidência deixa a reserva incerta.

Para acompanhar o trabalho de forma contínua, use `./m turno` em B e cadastre outro aviso em C com `./m central novo 10000000-0000-0000-0000-000000000003 com "Horário alterado"`. Espere `Entrega enviado`. Interrompa B e A com Ctrl+C.

## CLI e atalhos

O livro apresenta as formas completas antes de acrescentar os atalhos. Escolha apenas uma forma ao alterar dados.

| Na máquina | Atalho |
| --- | --- |
| `docker compose up -d --build --wait` com o ambiente preparado | `./m up` |
| `docker compose exec dev bash` | `./m shell` |
| `docker compose exec dev dotnet new classlib --dry-run -o "meu aviso"` | `./m dotnet new classlib --dry-run -o "meu aviso"` |
| `docker compose exec dev dotnet build tests/Checks -warnaserror` | `./m build -warnaserror` |
| `docker compose exec dev dotnet test --project tests/Checks` | `./m test` |
| `docker compose exec dev dotnet test --project tests/Checks --filter-class FilaTests --minimum-expected-tests 1` | `./m only FilaTests` |
| `docker compose exec dev dotnet run --project src/Central -- pendente` | `./m central pendente` |
| `docker compose exec dev dotnet watch --project src/Provedor run --no-launch-profile -- --urls http://0.0.0.0:5580` | `./m provedor` |
| `docker compose exec dev dotnet run --project src/Central -- turno` | `./m turno` |
| `docker compose down` | `./m down` |

O atalho `./m dotnet` repassa as opções da CLI. Em `./m shell`, use `dotnet` diretamente. Para investigar uma falha, rode `./m test --filter-class EntradaTests --output Detailed`. Para consultar os avisos do NuGet use `./m dotnet list tests/Checks package --vulnerable --include-transitive`.

## Pausa e retomada

`./m down` mantém o banco `/state/student/avisos.db` e o cache no volume `perfil`. O volume `mensagens` conserva o estado do RabbitMQ. Para voltar, use o mesmo projeto Compose e `./m up`. O servidor HTTP guarda os recibos só em memória. Para experimentar com volumes novos sem tocar nos anteriores, escolha outro nome de projeto. Reserve `docker compose down --volumes` para descartar todos os dados da bancada selecionada depois de conferir o nome.

Os filhos de `PerdaTests` recebem um caminho de banco temporário e precisam sair sem criar o arquivo, inclusive quando recusam um comando volátil desconhecido. Os testes usam arquivos exclusivos, servidores locais de teste e filas de nomes aleatórios iniciados por `teste-`. A reconstrução abaixo utiliza um broker separado. Nenhum serviço monta o socket Docker.

## Retomar pelo fim de um capítulo

Mantenha `../pt-br` ao lado de `project/`. Com a imagem de desenvolvimento pronta, substitua `07` pelo número da etapa de `01` a `13`. O comando cria uma pasta, recusa sobrescrevê-la e não traz dados da bancada. Guarde seu trabalho fora de `etapas/`, ignorada pelo Git.

```bash
# Máquina
docker compose run --rm --no-deps -T -v ../pt-br:/pt-br:ro dev bash scripts/validar.sh 07
(
  set -eu
  cd etapas/07
  export COMPOSE_PROJECT_NAME=avisos-filas
  export AVISOS_PORT=5582
  ./m up
  ./m only FilaTests
  ./m down
)
```

No exemplo, espere três casos. Para iniciar a prática do capítulo 8 em uma bancada nova, execute novamente `./m up` dentro da etapa com o mesmo nome de projeto e cadastre o pedido indicado no capítulo.

## Mapa da validação

| Capítulo | Total | Prova | Defeito introduzido numa cópia |
| --- | ---: | --- | --- |
| 01 | 5 | Contrato HTTP | Aceitar troca de texto |
| 02 | 8 | Propagação da identidade | Inverter o uso da chave |
| 03 | 16 | Disjuntor | Permitir uma quarta chamada |
| 04 | 20 | Capacidade da caixa | Descartar o item mais antigo |
| 05 | 22 | Fim abrupto | Ocultar o código de falha |
| 06 | 28 | Outbox | Omitir o commit |
| 07 | 31 | Reentrega | Esconder a indicação do broker |
| 08 | 34 | Saída vazia | Alegar uma publicação inexistente |
| 09 | 40 | Reserva | Ignorar uma mudança no corpo |
| 10 | 51 | Conciliação | Concluir sem recibo |
| 11 | 61 | Contrato do evento | Trocar a versão aceita ou permitir uma chave duplicada |
| 12 | 65 | Métrica | Contar uma entrega duas vezes |
| 13 | 67 | Saída e entrada juntas | Reenviar uma reserva concluída |

## Reconstrução editorial

O extrator lê somente as marcações de arquivo e de substituição. Ele exige trechos únicos e compara os 43 arquivos ensinados com a referência. Os exemplos livres de terminal ficam fora da execução automática. O validador compila e testa cópias temporárias e exige a falha do teste previsto em cada cópia alterada. Reserve alguns minutos.

```bash
# Máquina
(
  set -eu
  id=$(docker run --rm --network none --entrypoint cat mcr.microsoft.com/dotnet/sdk:10.0.405 /proc/sys/kernel/random/uuid)
  export COMPOSE_PROJECT_NAME="avisos-editorial-${id:?}"
  echo "Ensaio $COMPOSE_PROJECT_NAME"
  FILA_CHAVE=$(docker run --rm --network none mcr.microsoft.com/dotnet/sdk:10.0.405 cat /proc/sys/kernel/random/uuid)
  export FILA_CHAVE
  trap 'docker compose down --volumes --rmi local' EXIT
  docker compose up -d --wait broker
  docker compose run --rm --build --no-deps -T \
    -v .:/work:ro -v ../pt-br:/pt-br:ro dev bash scripts/validar.sh
)
```

## Ensaio Release em rede interna

O bloco gera um nome exclusivo para o ensaio e usa o mesmo nome ao remover a bancada. A credencial é temporária. O cliente vê o fornecedor em `http://provedor:8080/`. As portas ficam internas e os volumes de teste são descartados no fim.

```bash
# Máquina
(
  set -eu
  FILA_CHAVE=$(docker run --rm --network none mcr.microsoft.com/dotnet/sdk:10.0.405 cat /proc/sys/kernel/random/uuid)
  export FILA_CHAVE
  id=$(docker run --rm --network none --entrypoint cat mcr.microsoft.com/dotnet/sdk:10.0.405 /proc/sys/kernel/random/uuid)
  project="avisos-rede-${id:?}"
  echo "Ensaio $project"
  trap 'docker compose -p "$project" -f compose.rede.yaml down --volumes --rmi local' EXIT
  docker compose -p "$project" -f compose.rede.yaml up --build --abort-on-container-exit --exit-code-from client
)
```

Como alternativa, `./m wire` escolhe o nome e agenda a limpeza. Espere “Cinco quedas, seis históricos conferidos.” e saída zero. O ensaio verifica duas interrupções do publicador, aceite com e sem chave, queda antes do ACK, dois POSTs diretos sem proteção e encerramento por SIGTERM.

## Limites da demonstração

Um único nó RabbitMQ com filas clássicas, um arquivo SQLite e um turno por vez facilitam observar cada fronteira. A bancada usa dados fictícios e credenciais de laboratório. O serviço não autentica clientes HTTP, não entrega SMS e não mantém recibos depois de reiniciar o provedor. Os pontos de corte são exclusivos do estudo.

Antes de operar um serviço real, defina retenção de chaves, segurança do transporte, permissões, disponibilidade da fila, supervisão do processo, reconexão, tolerância a concorrência e auditoria da reposição. O capítulo 13 discute o risco de uma chave expirada. O exemplo não implementa esse limite nem garante um único efeito em qualquer cenário.

## Evidências de 17 de dezembro de 2026

A validação usou Linux amd64, Docker 29.10.2, Compose 5.8.1, .NET SDK 10.0.405, ASP.NET Core e Microsoft.Data.Sqlite 10.0.16, Microsoft.Extensions.Http.Resilience 10.11.1, RabbitMQ 4.4.2, RabbitMQ.Client 7.3.1, xUnit v3 4.0.4 e Node 26.14.0 no leitor.

- O percurso começou em pasta vazia. Os 13 estados reconstruídos dos capítulos coincidiram com as etapas desenvolvidas em sequência. Conferimos os 43 arquivos finais, as configurações Compose e a sintaxe de 33 blocos de terminal do livro e deste guia.
- A reconstrução em ambiente próprio compilou as 13 etapas tratando avisos como erros, verificou os totais e detectou os 13 defeitos da tabela pelos testes previstos. O capítulo 7 extraído passou nos três testes de fila em outra bancada. Uma segunda extração recusou sobrescrever a primeira.
- A cópia limpa passou nos 52 testes antes e depois da recriação dos serviços. A mensagem publicada antes da parada chegou ao consumidor depois da volta. O hash do SQLite de estudo permaneceu igual durante a suíte. A consulta de vulnerabilidades do NuGet não apontou pacotes vulneráveis nas fontes consultadas na data.
- Conferimos usuário sem privilégios, símbolos de depuração, porta ocupada com remapeamento, argumentos com espaços, filtro ausente com saída 8 e processo interrompido com saída 91. O SDK informou dificuldade na verificação de workloads. A aplicação não exigiu cargas adicionais. Apesar do aviso de manifesto de recursos estáticos, a recarga do C# mudou a resposta de “avisos” para “teste” e de volta para “avisos”.
- O provedor indisponível levou o aviso com chave à fila de erros. Após a reposição, a consulta ao provedor mostrou uma tentativa e um efeito. O comando completo do ensaio Release e `./m wire` confirmaram cinco quedas e seis históricos. Houve duas tentativas e um efeito na retomada com chave, uma tentativa e um efeito na conciliação e dois efeitos no controle sem proteção.
- O leitor local passou nos 14 testes com acesso ao R2 desativado. Em Chromium a 360 px, conferimos a busca, o sumário, os 13 capítulos e 26 links internos. Os 140 blocos renderizados coincidiram com os originais. A cópia do primeiro bloco de cada capítulo preservou o texto.

## Como reconhecer uma confirmação

O provedor recusa um corpo com dois campos de texto antes de alterar o histórico. O contrato desta bancada só confirma o envio com HTTP 200. Um 202 poderia indicar trabalho ainda pendente. Os dois clientes o recusam como prova de conclusão, sem repetir o pedido nessa resposta. Uma consulta ao histórico que retorna 202 também deixa a decisão pendente, mesmo com corpo preenchido. Para conciliar um aviso sem chave, procure texto e modo iguais, uma tentativa registrada e um efeito. Esse provedor conta cada tentativa aceita sem chave como um novo efeito.

## Dois exemplares, uma intenção

Compare a [confirmação do capítulo 7](diagramas/confirmacoes.mmd) com as primeiras entregas do capítulo 8. No 9, a rotina de validação também simula uma comparação restrita ao texto. O teste precisa acusar que o contrato mudou. No 13, instâncias diferentes compartilham o arquivo da entrada. Conte tentativas e efeitos no parceiro, inclusive no caso sem chave.

## Revisão de 20/12/2026

Aula 6, SQLite com .NET 10. Em `SaidaIgnoradaPermiteRetomarOMesmoPedido`, [`RAISE(IGNORE)`](https://www.sqlite.org/lang_createtrigger.html#the_raise_function) interrompe a inserção sem recuar o pedido. O código exige uma linha de saída, ou desfaz a transação. Confira a retomada com a mesma identidade e a contraprova sem a verificação da contagem. O ensaio não exige RabbitMQ nessa etapa.
