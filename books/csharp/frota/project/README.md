# Frota · caderno de engenharia

Um terminal de ônibus mantém uma placa com a próxima linha. Quem chega não pode escolher o veículo que vai atender a pergunta. Frota designa o conjunto substituível. Garagem sugeriria apenas o lugar de espera. Projeto independente com rotas e dados fictícios. Conhecimentos de HTTP, ASP.NET Core e Bash. A decisão crítica é recuperar uma entrega ruim sem substituir as instâncias disponíveis.

## Prova planejada antes da escrita

| Capítulo | Escolha | Falha e recuperação | Transferência |
| --- | --- | --- | --- |
| 01 | Executar a aplicação | Confrontar etiqueta e resposta da API | Imagem |
| 02 | Reconhecer o nó | Recusar outro contexto e verificar prontidão | Operação |
| 03 | Pod isolado | Identificar o que não volta ao ser excluído | Processos |
| 04 | Declarar duas cópias | Corrigir divergência de escala | Workers |
| 05 | Endereço estável | Conferir porta e tráfego | Serviços |
| 06 | Selecionar por rótulo | Retirar e recompor destinos do Service | Rotas |
| 07 | Mudar configuração | Demonstrar variável antiga até a substituição | Filiais |
| 08 | Reservar recursos | Produzir Pending por pedido impossível e recuperar | Planejamento |
| 09 | Medir prontidão | Provar recusa de tráfego sem reinício | Dependências |
| 10 | Detectar processo travado | Observar reinício dentro do mesmo pod | Diagnóstico |
| 11 | Escalonar | Verificar contagens no serviço | Capacidade |
| 12 | Perder uma réplica | Comparar identidades sob tráfego | Recuperação |
| 13 | Entregar sob restrições | Provar bloqueio por falta de prontidão | Entrega |
| 14 | Desfazer e auditar | Uso da versão anterior, resposta e destinos com tráfego | Incidente |

## Reconstrução e riscos da bancada

Leia o [sumário](../pt-br/Sum%C3%A1rio.md) e o primeiro capítulo antes de executar. Docker em Linux x86-64 de estudo descartável com cgroups v2, pelo menos duas CPUs disponíveis ao Docker, Bash, Compose e editor. O nó K3s requer contêiner privilegiado, com acesso elevado ao kernel e a dispositivos. Não execute em máquinas compartilhadas nem em produção. Não copie a credencial local para fora do volume. Sem pastas do computador no nó, sem socket Docker e sem publicação de portas. O cliente tem acesso administrativo apenas ao cluster próprio. O processo de implantação da API não requer root nos pods. Revise os fontes antes de subir.

```bash
export COMPOSE_PROJECT_NAME="frota-$(cat /proc/sys/kernel/random/uuid)"
echo "$COMPOSE_PROJECT_NAME"
docker compose build no dev &&
  docker compose up -d --wait no &&
  docker compose run --rm -T dev kubectl get nodes &&
  docker compose run --rm -T dev bash ensaio 01 aula &&
  docker compose run --rm -T dev bash validar
```

Anote o nome exibido. Ao abrir outra janela, volte à pasta e exporte `COMPOSE_PROJECT_NAME` com esse mesmo valor. Se a sequência falhar, investigue antes de encerrar. Para descartar, confira o nome, `docker compose ps -a` e os volumes com a etiqueta `com.docker.compose.project` correspondente. Só depois de decidir descartar os dados da sua bancada use `docker compose down --volumes`.

A operação é sequencial. O programa mora em `Program.cs`, os manifestos em `k8s` e os experimentos em `aulas`. O cliente preserva `./m dotnet`, `./m shell` e `./m k`. `./m aula NN` requer a observação do defeito e sua resolução, sem pular o erro. `./m erro NN` devolve 42 após reproduzir o defeito e restabelecer o estado. O validador editorial compara cada arquivo do pacote e os blocos com o código das experiências, manifestos, aplicação e rotinas de tráfego e entrega. Exercita o código de saída na primeira aula e as 14 sequências completas na cópia extraída. As imagens são construídas com os mesmos fontes conferidos. Um nó novo leva alguns minutos até encerrar todos os casos. Se interromper o laboratório, encerre-o com a mesma composição e o mesmo nome de projeto. Um reinício a partir da extração limpa é preferível à reutilização de uma bancada abandonada no meio de uma troca.

A verificação abaixo compara o pacote e os exemplos e exercita o coletor em um contêiner sem rede. Ela dispensa o nó privilegiado. Para as provas de substituição e de roteamento, reserve a bancada completa.

```bash
docker run --rm --network none --user "$(id -u):$(id -g)" \
  -v "$PWD:/livro:ro" -v "$PWD/../pt-br:/pt-br:ro" -w /livro \
  mcr.microsoft.com/dotnet/sdk:10.0.405 bash scripts/validar.sh --sem-cluster
```

Na raiz do acervo execute `bash .github/validar-livro.sh frota` para usar a receita isolada de integração. Para formar o pacote em `project`, copie apenas os fontes listados.

```bash
docker run --rm --network none --user "$(id -u):$(id -g)" \
  -v "$PWD:/livro:ro" -v "$PWD/../pt-br/arquivos:/saida" -w /livro \
  mcr.microsoft.com/dotnet/sdk:10.0.405 bash -eco pipefail \
  'bash scripts/arquivos | tar --mtime=@0 --owner=0 --group=0 --numeric-owner -T - -cf - | gzip -n > /saida/frota.tar.gz'
```

Na aula 9, a sonda direta confirma vida no pod retirado. Nas aulas 12 e 14, pelo menos uma leitura completa precisa começar e terminar com sucesso entre a aceitação da mudança e o fim da verificação de estabilidade. A janela inicia com a expulsão aceita na 12 e com a ordem de reversão aceita na 14. A coleta vazia nesse intervalo é inconclusiva. O critério se soma aos limites históricos abaixo. Na 12, a réplica não expulsa deve permanecer entre os dois destinos finais. Na 14, os nomes dos dois destinos precisam permanecer os mesmos.

## Parecer técnico e pedagógico de 19/12/2026

- **Execução.** SDK 10.0.405, ASP.NET 10.0.16, K3s v1.36.7+k3s1 com containerd. Confirmamos importação local das duas imagens, acesso à API administrativa pelo cliente e respostas HTTP com nomes distintos pela porta do serviço. O ConfigMap mudou antes das variáveis dos processos. O candidato com CPU impossível ficou pendente e a edição disponível ainda respondeu. Ao tirar a prontidão a contagem de reinícios não mudou. A sonda de vida fez o contador passar de 0 para 1 com o mesmo UID. Escala manual entre 1, 2 e 3.
- **Tráfego.** No primeiro laboratório, 75 amostras na exclusão normal de um pod e 70 na reversão explícita da configuração ruim. Zero falhas ou edições indevidas nessas coletas. Ensaios com amostragem sequencial de um cliente. O critério do laboratório registra perdas, aceita até 25% de falhas de transporte, requer ao menos oito acertos, cinco últimos sucessos e nenhuma resposta inesperada. Não inferir SLO, recuperação regional ou proteção contra queda da máquina. Sem HPA em execução, sem DNS de serviços, sem ingress e sem carga de produção. A edição ruim altera configuração, com a mesma imagem.
- **Revisão.** Diferenciados nó e contêiner, declaração e disponibilidade, sonda e rota pública, prazo do comando e progresso do controlador, exclusão e despejo, troca de modelo e banco. Quatro diagramas Mermaid originais revisados. Ensaio guiado por respostas da aplicação. Revisão com IA sem leitura-piloto humana.
- **Repetição limpa.** A receita editorial em outro cluster registrou 75 requisições na substituição e 75 na reversão, sem falhas ou conteúdo inesperado. Confirmada retirada do nó e do volume de acesso.
- **Pacote e leitor.** A receita editorial reconstituiu a instalação em volumes novos, comparou os fontes com o pacote e a API em C#, os manifestos e os exercícios em Bash com as páginas correspondentes. Passaram as 14 sequências de funcionamento, falha esperada e recuperação. Leitor com 32 testes aprovados. No Chromium em Docker foram conferidos 15 artigos, 50 blocos de código, 83 destinos internos com repetições e cópia por teclado nos 14 capítulos em 360 px claro e 1.280 px escuro. Elefante em fundo #E6174B na estante. Conferidos foco, Enter, mouse, saída, pausa, movimento reduzido, toque, busca, tela sem JavaScript e sem imagem.
- **Portabilidade.** A primeira integração da revisão 764208f foi barrada antes da criação do nó por reservar três CPUs numa máquina com duas. O pacote e os capítulos agora limitam o nó a duas. Na reconstrução limpa nessa configuração passaram as 14 etapas, com 52 amostras na retirada e 86 na reversão. Nenhuma resposta inesperada ou falha observada. O aviso de divergência da anotação de aplicação após a reversão passou a ser explicado no capítulo 13. O volume temporário e o nó foram retirados.

## Prova de manutenção

A aula 12 espera um PDB observado com duas réplicas saudáveis e nenhuma interrupção disponível. Confere a recusa de Eviction e os nomes preservados. Na contraprova local sem PDB, faz o mesmo pedido e acompanha a reposição sob tráfego. Não confundir com o controle de atualização do Deployment.
