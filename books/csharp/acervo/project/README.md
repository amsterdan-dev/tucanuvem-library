# Acervo · caderno de engenharia

A casa de memória de um bairro mantém fichas de fotografias, mapas e cartas. Joana quer reconhecer uma praça numa fotografia. A primeira busca falha sem o acento. A equipe precisa experimentar outra análise sem interromper consultas e conservar correções feitas depois de trocar a versão. Acervo representa as fichas como conjunto. Lupa destacaria apenas a leitura. Projeto independente do leitor, corpus integralmente fictício. Pré-requisitos são JSON, HTTP, SQL e tarefas assíncronas. O volume implementa a opção OpenSearch aprovada na fila.

## Prova planejada antes da escrita

| Capítulo | Decisão prática | Como rejeitar o defeito e conferir a correção | Transferência |
| --- | --- | --- | --- |
| 01 | Definir uma busca útil | Aceitar a grafia sem acento, sem devolver tudo | Catálogo |
| 02 | Separar autoridade e índice | Consultar antes e depois da atualização visível | Cadastros |
| 03 | Observar tokens | Conferir caixa, acento e separação de palavras | Endereços |
| 04 | Analisar fórmulas do português | Comparar singular, plural e acentuação | Escolas |
| 05 | Usar identificador exato | Distinguir campo de texto e código | Estoque |
| 06 | Pesar título e descrição | Explicar a mudança de primeira posição | Produtos |
| 07 | Restringir faceta e busca | Manter material interno fora do resultado e contagem | Equipes |
| 08 | Paginar em recorte estável | Inserir entre páginas sem repetição | Relatórios |
| 09 | Interpretar respostas bulk | Corrigir um único erro no lote | Importação |
| 10 | Projetar por versão | Rejeitar sobrescrita antiga | Arquivos |
| 11 | Avaliar relevância | Comparar acertos e posição recíproca da ficha desejada | Portais |
| 12 | Reindexar | Capturar uma mudança fora do recorte | Catálogos |
| 13 | Trocar o alias sob consultas | Nenhum intervalo sem resposta | Operação |
| 14 | Reverter com atualização posterior | Mesmos identificadores e conteúdo nas duas gerações e na fonte | Incidentes |

## Reconstrução e material

Leia o [sumário](../pt-br/Sum%C3%A1rio.md) e extraia o pacote em uma pasta vazia. O script de validação compara os arquivos e todos os blocos C# com o que o estudante recebe. OpenSearch em nó único sem porta publicada e PostgreSQL de confiança na rede interna. Não ligue a dados externos. Reserva 1.100 MiB para o mecanismo e 512 MiB para o compilador. Recria os índices nomeados nas aulas e a tabela diario. Uma execução por bancada. Anote o nome exibido e mantenha esse terminal. Para retomar a mesma bancada, exporte `COMPOSE_PROJECT_NAME` com o nome anotado. Dê um nome diferente a cada cópia, pois as execuções reiniciam os dados de estudo.

```bash
sufixo=$(docker run --rm --network none --entrypoint cat mcr.microsoft.com/dotnet/sdk:10.0.405 /proc/sys/kernel/random/uuid) || exit 1
export COMPOSE_PROJECT_NAME="acervo-${sufixo:?}"
echo "$COMPOSE_PROJECT_NAME"
docker compose build dev
docker compose up -d --wait db busca
docker compose run --rm -T dev bash montar 01 aula
docker compose run --rm -T dev bash validar
```

A versão abreviada preserva `./m dotnet`, `./m shell`, `./m aula NN`, `./m erro NN` e `./m sql`. Na raiz do acervo execute `bash .github/validar-livro.sh acervo`. Para remontar o pacote a partir da referência, execute em `project` a lista positiva. O código gerado de terceiros permanece no ambiente de construção, fora do pacote.

```bash
docker run --rm --network none --user "$(id -u):$(id -g)" \
  -v "$PWD:/livro:ro" -v "$PWD/../pt-br/arquivos:/saida" -w /livro \
  mcr.microsoft.com/dotnet/sdk:10.0.405 bash -eco pipefail \
  'bash scripts/arquivos | tar --mtime=@0 --owner=0 --group=0 --numeric-owner -T - -cf - | gzip -n > /saida/acervo.tar.gz'
```

## Parecer técnico e pedagógico de 19/12/2026

- **Prova técnica.** SDK .NET 10.0.405, Npgsql 10.0.4, PostgreSQL 18.7 e OpenSearch 3.10.1. Corrigido o uso de UnicodeCategory no controle inicial antes de transcrever a solução. Observados busca de 0 para 1 após refresh, chaves prac repetidas, troca da primeira posição de F-02 para F-01 e remoção da carta nas contagens. O deslocamento repetiu F-02, o PIT devolveu F-01, F-02 e M-03 uma vez. O lote acusou 201/400 e a versão 3 perdeu para 5 com HTTP 409.
- **Incidente.** Três julgamentos sobre quatro fichas, MRR@3 de 0,500 para 1,000. O ensaio de reindexação introduziu a revisão 5 após o recorte. Oito chamadas lançadas antes da troca podem ver a antiga ou a nova. A consulta adicional na lacuna entre duas alterações separadas detectou o nome ausente. O retorno sem a revisão 6 foi bloqueado com a nova íntegra. Depois da atualização da antiga, comparação por identidade, versão e conteúdo em ambas as gerações contra o diário. Não houve simulação de vários nós, exclusões ou escritores simultâneos.
- **Didática.** Uma pergunta da visitante abre a experiência. Cada aproximação traz um custo, com exemplos de ambiguidade, faceta e marcador. A MRR separa acerto local de generalização. Ordem de confirmação garantida por um escritor. A prova de acesso é da consulta, sem autenticação externa. Quatro diagramas inspecionados, fontes oficiais ligadas às decisões. Revisão com IA, sem leitura-piloto humana.
- **Pacote e leitor.** A receita editorial reconstituiu a instalação em volumes novos, comparou os fontes com o pacote e os exemplos em C# com cada página. Passaram as 14 sequências de funcionamento, falha esperada e recuperação. Leitor com 32 testes aprovados. No Chromium em Docker foram conferidos 15 artigos, 35 blocos de código, 83 destinos internos com repetições e cópia por teclado nos 14 capítulos em 360 px claro e 1.280 px escuro. Panda-vermelho em fundo #8A23DE na estante. Conferidos foco, Enter, mouse, saída, pausa, movimento reduzido, toque, busca, tela sem JavaScript e sem imagem.

## Aulas 08 e 12 · alcance da conferência

A [criação do PIT](https://docs.opensearch.org/latest/api-reference/search-apis/point-in-time-api/) recusa falhas parciais. A auditoria percorre páginas de duas fichas com total exato, verifica versão, identificador e conteúdo, inclusive de material restrito, e encerra o recorte. O índice temporário `folhas` precisa rejeitar uma sobra após vinte acertos e aceitar a página final de uma única ficha quando o diário alcança a revisão 22. O ensaio mantém uma cópia do diário em memória e não simula um cluster com vários fragmentos.
