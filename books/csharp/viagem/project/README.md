# Viagem · caderno de engenharia

Nina precisa de quarto e poltrona. Uma oferta só pode ser confirmada quando os dois fornecedores e o pagamento simulado concordarem. O nome identifica o compromisso completo. Reserva e Bilhete enfatizavam apenas parte dele. Pré-requisitos do aluno são APIs básicas, SQL, async e Compose. Avisos explica a infraestrutura de filas. O foco aqui é reconhecer quem tem autoridade para decidir sob perda de respostas, recomeço de processos e falhas de compensação.

## Plano antes da escrita

| Cap. | Construção | Contraprova e critério de saída | Transferência |
| --- | --- | --- | --- |
| 01 | Módulos e compromisso | Não prometer quarto sem transporte | Passeios |
| 02 | Donos de dados | Escrita entre papéis negada mesmo em um servidor | Estoque |
| 03 | Hotel com HTTP | Estados explícitos após recusa | Locação |
| 04 | Identidade do comando | Perder o primeiro recibo sem duplicar reserva | Pedidos |
| 05 | Transporte com gRPC | Distinguir recusa de indisponibilidade | Carga |
| 06 | Gateway e descoberta | Responder sem inventar disponibilidade | Agências |
| 07 | Orçamento das tentativas | Não repetir recusa definitiva | Preços |
| 08 | Entrega pelo RabbitMQ | Reentrega sem confirmação prematura | Bilheteria |
| 09 | Caixa de saída e deduplicação | Publicar de novo sem efeito em dobro | Emissão |
| 10 | Saga coreografada | O evento de recusa precisa alcançar o hotel | Matrícula |
| 11 | Saga orquestrada | Gravar o próximo passo e reconhecer a conclusão | Pacote |
| 12 | Compensações | Repetir estorno sem refazer a cobrança | Devolução |
| 13 | Fronteira de processo | Reabrir o estado real em outra instância | Despacho |
| 14 | Rastreamento distribuído e Aspire | Confrontar pai e filho e conferir a recepção OTLP | Operações |
| 15 | Fila de incidentes | Detectar ciclo parado sem confundi-lo com fim | Atendimento |
| 16 | Prova distribuída | Interromper transporte depois da reserva, interromper estorno e voltar com histórico correto | Composição de serviços |

## Reconstrução e material

Leia o [sumário](../pt-br/Sum%C3%A1rio.md) e extraia o pacote em uma pasta vazia. O script de validação compara os arquivos e todos os blocos C# com o que o estudante recebe. O laboratório usa somente dados fictícios. Compose 2.20.2 ou posterior inicia PostgreSQL em rede de confiança, RabbitMQ com senha gerada em volume privado e Aspire Dashboard de treino com acesso anônimo. Use apenas os serviços descartáveis em ambiente isolado. Mantenha o painel restrito ao computador local. A preparação de cada ensaio limpa tabelas e filas exclusivas. Para inspecionar no computador local, execute `./m painel` e use `./m down` após abrir a visão de rastros. Anote o nome exibido e mantenha esse terminal. Para retomar a mesma bancada, exporte `COMPOSE_PROJECT_NAME` com o nome anotado. Dê um nome diferente a cada cópia, pois as execuções reiniciam os dados de estudo.

```bash
sufixo=$(docker run --rm --network none --entrypoint cat mcr.microsoft.com/dotnet/sdk:10.0.405 /proc/sys/kernel/random/uuid) || exit 1
export COMPOSE_PROJECT_NAME="viagem-${sufixo:?}"
echo "$COMPOSE_PROJECT_NAME"
docker compose build dev
docker compose up -d --wait db broker painel
docker compose run --rm -T dev bash montar 01 aula
docker compose run --rm -T dev bash validar
```

A versão abreviada preserva `./m dotnet`, `./m shell`, `./m aula NN`, `./m erro NN` e `./m sql`. Na raiz do acervo execute `bash .github/validar-livro.sh viagem`. Para remontar o pacote a partir da referência, execute em `project` a lista positiva. O código gerado de terceiros permanece no ambiente de construção, fora do pacote.

```bash
docker run --rm --network none --user "$(id -u):$(id -g)" \
  -v "$PWD:/livro:ro" -v "$PWD/../pt-br/arquivos:/saida" -w /livro \
  mcr.microsoft.com/dotnet/sdk:10.0.405 bash -eco pipefail \
  'bash scripts/arquivos | tar --mtime=@0 --owner=0 --group=0 --numeric-owner -T - -cf - | gzip -n > /saida/viagem.tar.gz'
```

## Parecer técnico e pedagógico de 19/12/2026

- **Decisões.** SDK 10.0.405, Npgsql 10.0.4, PostgreSQL 18.7, gRPC 2.85.0, RabbitMQ 4.4.2 com cliente 7.3.1 e OpenTelemetry 1.22.0. A telemetria usa o painel independente do Aspire 17.0.1 fixado por digest. AppHost e instalação de orquestradores ficam fora da bancada. O painel recebeu via OTLP HTTP e o Chromium em Docker abriu o rastro e seu filho. O teste passou a observar o caminho síncrono do exportador. Integrar a inicialização e o envio em um atalho evitou recriar o painel com outra configuração. Validada vinculação no endereço de loopback e sub-rede opcional parametrizada.
- **Revisão de execução.** A inesperada ausência de itens na agregação do capítulo 15 expôs um tratamento incorreto de DBNull. Corrigido e repetido o caso. Perda de conexão após a reserva deixou uma linha com chave estável e duas com chave nova. Repetição seletiva resultou em 2, 1 e 3 chamadas. A entrega antecipadamente confirmada sumiu e a devolvida reapareceu. Duas publicações resultaram em um efeito. No ensaio orquestrado o servidor gRPC foi interrompido depois do quarto e do pagamento. A nova instância recusou V7. O processo do estorno saiu com 27 e o seguinte encerrou com quarto livre, passagem recusada, estorno registrado e agência cancelada. Pular a compensação manteve o estado pago.
- **Limites e didática.** A mesma passageira ajuda a diferenciar efeitos, confirmação de transporte e autoridade de negócio. A coreografia pelo intermediário e a sequência orquestrada são alternativas de laboratório. O caixa e a falha do estorno são simulados. Serviços locais em Kestrel, filhos .NET e esquemas no mesmo servidor não simulam perda do disco ou falha regional. A telemetria mede duas atividades controladas. Foram revistos contratos, figuras, consequências observáveis e exercícios de transferência com auxílio de IA, sem leitor-piloto humano.
- **Pacote e leitor.** A receita editorial reconstituiu a instalação em volumes novos, comparou os fontes com o pacote e os exemplos em C# com cada página. Passaram as 16 sequências de funcionamento, falha esperada e recuperação. Leitor com 32 testes aprovados. No Chromium em Docker foram conferidos 17 artigos, 41 blocos de código, 96 destinos internos com repetições e cópia por teclado nos 16 capítulos em 360 px claro e 1.280 px escuro. Andorinha em fundo #CAB3FD na estante. Conferidos foco, Enter, mouse, saída, pausa, movimento reduzido, toque, busca, tela sem JavaScript e sem imagem.

## Aula 07 · prazo e desistência

A [RFC 9110](https://www.rfc-editor.org/rfc/rfc9110.html#section-10.2.3) admite duração e data em Retry-After. A bancada usa uma data fixa no cálculo e 503 com dez segundos indicados em HTTP. O orçamento de seis segundos permite uma chamada nesse caso. Os dois modos respeitam o aviso. Para exercitar o defeito extra, substitua `r.Headers.RetryAfter` por `null` em uma cópia. A rota de adiamento recebe três chamadas com o mesmo status. Restaure a leitura do cabeçalho. A falha de `./m erro 07` é insistir depois do 409. O cancelamento ligado ao chamador deve interromper a outra rota na primeira chamada. Isso não estabelece o estado de uma gravação remota.
