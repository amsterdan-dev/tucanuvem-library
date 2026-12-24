# Central · caderno de engenharia

Bia e Ivo pedem ajuda na central de entregas. Um atendente precisa continuar a conversa na troca de turno. A conexão de Bia cai entre a pergunta e a resposta. O que pode aparecer na volta e como garantir a ordem sem misturar os protocolos? O nome lembra o balcão de atendimento compartilhado. Chat reduziria o livro a um único transporte. O aluno já trabalha com rotas, tarefas e SQL. A leitura de Sonda e Avisos ajuda a acompanhar os custos de rede e as tentativas repetidas.

## Plano de provas antes da escrita

| Cap. | Decisão | Defeito e observação depois de recuperar | Transferência |
| --- | --- | --- | --- |
| 01 | Definir uma entrega observável | Duas leituras de uma mensagem não substituem a seguinte | Painéis |
| 02 | Medir consultas por HTTP | Diferenciar mensagens e pedidos vazios | Rastreamento de entregas |
| 03 | Fluxo SSE | Ler o primeiro evento antes de encerrar a resposta | Cotações |
| 04 | Retomar por id | Reenviar só o que falta | Placares |
| 05 | WebSocket e limites | Receber texto fragmentado e fechar | Áudio e texto |
| 06 | Pressão e fila | Recuperar uma lacuna em vez de engolir a perda | Telemetria |
| 07 | SignalR | Método do servidor e chamada ao cliente com dois transportes | Votação |
| 08 | Grupos e vínculos | Recusar a sala alheia e o acesso revogado | Equipes |
| 09 | Chaves e cursores | Disputa por uma posição, repetição sem duplicação | Bilhetes |
| 10 | Ordenação | Não avançar sobre um buraco | Extratos |
| 11 | Notificar outra réplica | Perder o sinal e manter o histórico | Outros processos |
| 12 | Conciliar fluxo e histórico | Mensagem produzida durante a inscrição | Salas ocupadas |
| 13 | Reconexão | Observar a queda, reabrir com identidade e posição | Aplicativos móveis |
| 14 | Trocar a instância | Após a queda de A, B envia a sequência completa, separada e verificada | Turnos |

## Reconstrução e material

Leia o [sumário](../pt-br/Sum%C3%A1rio.md) e extraia o pacote em uma pasta vazia. O script de validação compara os arquivos e todos os blocos C# com o que o estudante recebe. Bancada com PostgreSQL em rede de confiança e duas aplicações Kestrel em portas locais no mesmo processo. Treino com mensagens fictícias, sessões efêmeras de teste, comando para cortar a conexão e tabelas descartáveis. Não exponha a aplicação nem aponte a um banco em uso. Anote o nome exibido e mantenha esse terminal. Para retomar a mesma bancada, exporte `COMPOSE_PROJECT_NAME` com o nome anotado. Dê um nome diferente a cada cópia, pois as execuções reiniciam os dados de estudo.

```bash
sufixo=$(docker run --rm --network none --entrypoint cat mcr.microsoft.com/dotnet/sdk:10.0.405 /proc/sys/kernel/random/uuid) || exit 1
export COMPOSE_PROJECT_NAME="central-${sufixo:?}"
echo "$COMPOSE_PROJECT_NAME"
docker compose build dev
docker compose up -d --wait db
docker compose run --rm -T dev bash montar 01 aula
docker compose run --rm -T dev bash validar
```

A versão abreviada preserva `./m dotnet`, `./m shell`, `./m aula NN`, `./m erro NN` e `./m sql`. Na raiz do acervo execute `bash .github/validar-livro.sh central`. Para remontar o pacote a partir da referência, execute em `project` a lista positiva. O código gerado de terceiros permanece no ambiente de construção, fora do pacote.

```bash
docker run --rm --network none --user "$(id -u):$(id -g)" \
  -v "$PWD:/livro:ro" -v "$PWD/../pt-br/arquivos:/saida" -w /livro \
  mcr.microsoft.com/dotnet/sdk:10.0.405 bash -eco pipefail \
  'bash scripts/arquivos | tar --mtime=@0 --owner=0 --group=0 --numeric-owner -T - -cf - | gzip -n > /saida/central.tar.gz'
```

## Parecer técnico e pedagógico de 19/12/2026

- **Tecnologia.** SDK 10.0.405, cliente .NET do SignalR 10.0.16, Npgsql 10.0.4 e PostgreSQL 18.7. Seis consultas periódicas para duas mensagens e quatro listas vazias. Fronteira SSE testada antes do fim do corpo e posição inicial retomada pelo cabeçalho. Eco WebSocket com fragmento terminando dentro do UTF-8 de “ç”. Mesmo convite por SignalR com WebSockets e Long Polling. Transporte restabelecido automaticamente em outra conexão, com um e dois itens respectivamente sem e com releitura. PostgreSQL LISTEN em conexão própria registrou um sinal para dois fatos recuperáveis.
- **Plantão.** Repetidas duas vezes as etapas 13 e 14 no laboratório inicial. Parada real de A depois da perda da conexão. Entrada em B, leitura das posições 2 e 3 depois da primeira, sala vizinha recusada e revisão de acesso após revogação. Na contraprova, uma consulta adicional mascarava a falha inicial. Teste passou a distinguir o primeiro retorno e o conteúdo bruto, além da tela final. Consulta psql confirmou os três textos da azul e o texto da verde. O cliente é .NET, com tela representada pela lista observada no teste. Há compartilhamento da autoridade de sessão e do banco. A chave de acesso efêmera simula uma sessão. Os avisos entre conexões PostgreSQL são ensaiados separadamente. Não há balanceador, provedor de identidade real ou retransmissor de sinais permanente entre servidores.
- **Leitura.** Partimos da frase ausente antes de decidir o que uma confirmação significa. Quatro ilustrações Mermaid revisadas, contratos HTTP e atividades comentadas para testar outros domínios. Apoio de IA na produção e revisão, sem leitor-piloto humano.
- **Pacote e leitor.** A receita editorial reconstituiu a instalação em volumes novos, comparou os fontes com o pacote e os exemplos em C# com cada página. Passaram as 14 sequências de funcionamento, falha esperada e recuperação. Leitor com 32 testes aprovados. No Chromium em Docker foram conferidos 15 artigos, 34 blocos de código, 84 destinos internos com repetições e cópia por teclado nos 14 capítulos em 360 px claro e 1.280 px escuro. Golfinho em fundo #A10265 na estante. Conferidos foco, Enter, mouse, saída, pausa, movimento reduzido, toque, busca, tela sem JavaScript e sem imagem.

## Aula 04 · leitura dos eventos no .NET 10

O [resultado SSE do ASP.NET Core](https://learn.microsoft.com/dotnet/api/microsoft.aspnetcore.http.typedresults.serversentevents?view=aspnetcore-10.0) recebe itens tipados. O cliente usa SseParser e distingue um evento com linhas de dados de dois produzidos pelo formatador manual em memória. O caso de retomada verifica identificadores e conteúdo depois de 0, 1 e 3, além de entradas inválidas. Não há navegador, proxy ou reconexão automática nesse ensaio.
