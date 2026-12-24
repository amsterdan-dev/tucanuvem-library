# Conferência e retomada

Se seguiu as aulas, o laboratório já funciona. Para comparar com a edição, acrescente os arquivos abaixo. O primeiro reaproveita a configuração dos serviços no teste da editora. O segundo registra o mapa de provas. O terceiro acompanha a redistribuição do código. Os demais são os desenhos editáveis em Mermaid. Crie a pasta `diagramas` antes de salvá-los. Salve o texto dos blocos literalmente, inclusive os sinais de Markdown dentro do guia.

### Arquivo `compose.editorial.yaml`

```yaml
services:
  db:
    extends: { file: compose.yaml, service: db }
  livro:
    extends: { file: compose.yaml, service: dev }
    volumes:
      - ../pt-br:/pt-br:ro
    command: ["bash", "montar", "validar"]
networks:
  default:
    internal: true
volumes:
  banco:
```

### Arquivo `README.md`

````text
# Rastro

Às duas da tarde, o caminhão de Nara entrou no porto. Às três, saiu. Às quatro, o telefone de Nara voltou a ter sinal e mandou uma posição guardada desde a uma e meia. A carga reapareceu na fila de entrada. Alguém precisa ir buscá-la?

Você vai construir o **Rastro**, um programa para acompanhar cargas durante a viagem. Ele recebe notícias do caminhão e do portão, mostra onde a carga foi vista pela última vez e avisa quando o sensor registrou calor demais. Uma notícia atrasada pode mudar a avaliação do que aconteceu na viagem, mesmo quando já sabemos onde ela terminou.

Vamos acompanhar uma carga, depois duas mil. Vamos abrir arquivos pela metade, reconstruir um quadro de posições e fazer dois trabalhadores procurarem a mesma tarefa. A decisão final é sua. Quais informações precisam aparecer imediatamente e quais admitem uma revisão depois que o caminhão já saiu?

Este percurso funciona sozinho. Se você tiver construído o Doca, poderá usar uma saída gerada pelo seu programa na parte final. Também vamos produzir essa notícia aqui, com dados inventados.

## Comprovar a edição

Abra esta pasta no Bash com Docker e Compose. Dados sintéticos. Não publique os serviços. A imagem usa .NET SDK 10.0.405, Npgsql 10.0.4 e PostgreSQL 18.7. A rede do Compose, o volume de PostgreSQL e o usuário app isolam o estudo. Antes de iniciar, escolha um nome único para esta cópia e anote o valor.

```bash
sufixo=$(docker run --rm --network none mcr.microsoft.com/dotnet/sdk:10.0.405 cat /proc/sys/kernel/random/uuid)
export COMPOSE_PROJECT_NAME="rastro-${sufixo:?}"
echo "$COMPOSE_PROJECT_NAME"
```

Ao mudar de terminal ou retomar, volte à mesma pasta e exporte `COMPOSE_PROJECT_NAME` com o nome anotado. A API usa a porta local 5080. Execute uma de cada vez. Execute `docker compose build dev`. Confira `docker compose run --rm -T dev dotnet --version` e `./m dotnet --version`. Explore `./m shell`. Cada linha abaixo parte dos arquivos anteriores e inclui a fonte indicada. O ensaio cria um esquema novo, registra o sinal na saída e o remove. Com `set -o pipefail`, grave `docker compose run --rm -T dev bash montar validar 2>&1 | tee ../prova.log` fora da pasta de distribuição ou use `./m validar`. O serviço livro em compose.editorial.yaml repete essa sequência na revisão.

Para cada NN, preveja o efeito descrito na página, execute `./m aula NN`, isole `./m erro NN`, confirme a coluna de divergência e o código 42 e repita `./m aula NN`. Um erro de compilação, comunicação ou preparação invalida a prova. A última coluna descreve uma contraprova intencional. As medidas de tempo variam. Para observar o banco durável, abra `./m api` e em outro terminal `./m sql -c '\dt terminal.*'`. Pare o contêiner que iniciou com `docker stop "$COMPOSE_PROJECT_NAME-api"` e depois rode `./m down`. Os dados da API persistem no volume dessa bancada. Use `./m validar` quando tiver os 40 arquivos de aula e todos os incrementos completos. A recuperação de um teste não depende de excluir o volume. Os exercícios de transferência e as soluções estão na seção final de cada capítulo.

A API persistente conserva os registros criados em aulas anteriores. O gatilho da aula 26 só enfileira leituras novas. Para estudar o consumo e os alertas, use uma carga nova depois de instalar essas aulas.

| Aula | Previsão e decisão | Incremento | Controle e recuperação | Divergência |
| --- | --- | --- | --- | --- |
| 01 | O caminhão que voltou sem dar ré | `aulas/01Relogio.cs` | `estrada` | `fila` |
| 02 | Uma linha para cada notícia | `aulas/02Diario.cs` | `201,400` | `201,201` |
| 03 | O mesmo instante com outro relógio | `aulas/03Repeticao.cs` | `201,200,409,1` | `201,200,201,2` |
| 04 | A posição que resiste ao atraso | `aulas/04Posicao.cs` | `estrada,3` | `fila,3` |
| 05 | Dois relatos no mesmo segundo | `aulas/05Empate.cs` | `B,B` | `B,A` |
| 06 | Dois mil caminhões em uma mesa | `aulas/06Frota.cs` | `12000,2000` | `12000,200` |
| 07 | O caminho que o banco escolheu | `aulas/07Plano.cs` | `6` | `12` |
| 08 | Uma estrada de linhas | `aulas/08Caderno.cs` | `3,estrada` | `2,patio` |
| 09 | O endereço do último registro | `aulas/09Atalho.cs` | `10:A:9` | `0:A:123` |
| 10 | Uma árvore de duas alturas | `aulas/10Folhas.cs` | `achou,2` | `perdeu,2` |
| 11 | A escrita muda de direção | `aulas/11Segmento.cs` | `9,1` | `1,1` |
| 12 | O valor apagado que volta | `aulas/12Tumba.cs` | `ausente` | `8` |
| 13 | O arquivo termina no meio de um número | `aulas/13Registro.cs` | `2,90` | `1,45` |
| 14 | O recomeço que conta duas vezes | `aulas/14Reinicio.cs` | `90` | `135` |
| 15 | O contador que perde um caminhão | `aulas/15Concorrencia.cs` | `2` | `1` |
| 16 | Duas fotografias do mesmo turno | `aulas/16Corte.cs` | `0,0` | `0,1` |
| 17 | A fronteira do meio-dia | `aulas/17Faixa.cs` | `manha,tarde` | `manha,manha` |
| 18 | A transportadora que ocupa um servidor inteiro | `aulas/18Divisao.cs` | `3,3,3,3` | `12,0,0,0` |
| 19 | Acrescentar uma máquina muda o mapa | `aulas/19Viagem.cs` | `3` | `9` |
| 20 | A cópia que ainda vê o pátio | `aulas/20Replica.cs` | `via,via` | `via,patio` |
| 21 | Duas respostas entre três | `aulas/21Quorum.cs` | `2` | `1` |
| 22 | Dois candidatos ao mesmo plantão | `aulas/22Mandato.cs` | `1` | `2` |
| 23 | Um líder antigo acorda | `aulas/23Barreira.cs` | `novo` | `velho` |
| 24 | O número dois chegou primeiro | `aulas/24Lacuna.cs` | `2,1` | `2,0` |
| 25 | A fila que cabe no bolso | `aulas/25Limite.cs` | `3,6` | `2,3` |
| 26 | A obrigação nasce junto da leitura | `aulas/26Pendencia.cs` | `1` | `0` |
| 27 | Um lote sai por inteiro | `aulas/27Consumidor.cs` | `1,0` | `0,1` |
| 28 | Quando a temperatura cruza a linha | `aulas/28Alerta.cs` | `alarme,1` | `normal,0` |
| 29 | A hora que começa às quinze | `aulas/29Janela.cs` | `2,1` | `1,2` |
| 30 | Até quando esperar | `aulas/30Fronteira.cs` | `2,1` | `3,0` |
| 31 | A segunda edição do boletim | `aulas/31Correcao.cs` | `2,60` | `1,40` |
| 32 | A média que pesa pouco | `aulas/32Media.cs` | `35` | `50` |
| 33 | O silêncio entre dois sinais | `aulas/33Sensor.cs` | `90` | `120` |
| 34 | O índice que pula quarteirões | `aulas/34Blocos.cs` | `60` | `120` |
| 35 | O atalho que ficou para trás | `aulas/35AtalhoQuente.cs` | `estrada` | `patio` |
| 36 | A reconstrução que devolve o alarme | `aulas/36Reconstrucao.cs` | `0,0` | `1,1` |
| 37 | Uma notícia que vem do portão | `aulas/37Cais.cs` | `201,200,400` | `201,200,409` |
| 38 | Duas fontes para um mapa | `aulas/38Conferencia.cs` | `saiu,via` | `saiu,fila` |
| 39 | O custo de esquecer uma leitura | `aulas/39Retencao.cs` | `2,1,410` | `0,0,410` |
| 40 | O último telefonema de Nara | `aulas/40Plantao.cs` | `saiu,alarme,0,0` | `saiu,pendente,1,0` |
````

### Arquivo `LICENSE-CODE.txt`

```text
Tucanuvem · Código próprio dos projetos e exemplos dos livros

Este aviso abrange o código original da coleção, inclusive os exemplos nos capítulos.
Os textos, capas, ilustrações e materiais de terceiros têm condições próprias.
Consulte https://tucanuvem.up.railway.app/termos e os avisos específicos de cada projeto.

MIT License

Copyright (c) 2026 Amsterdan Vasconcelos (Tucanuvem)

Permission is hereby granted, free of charge, to any person obtaining a copy
of this software and associated documentation files (the "Software"), to deal
in the Software without restriction, including without limitation the rights
to use, copy, modify, merge, publish, distribute, sublicense, and/or sell
copies of the Software, and to permit persons to whom the Software is
furnished to do so, subject to the following conditions:

The above copyright notice and this permission notice shall be included in all
copies or substantial portions of the Software.

THE SOFTWARE IS PROVIDED "AS IS", WITHOUT WARRANTY OF ANY KIND, EXPRESS OR
IMPLIED, INCLUDING BUT NOT LIMITED TO THE WARRANTIES OF MERCHANTABILITY,
FITNESS FOR A PARTICULAR PURPOSE AND NONINFRINGEMENT. IN NO EVENT SHALL THE
AUTHORS OR COPYRIGHT HOLDERS BE LIABLE FOR ANY CLAIM, DAMAGES OR OTHER
LIABILITY, WHETHER IN AN ACTION OF CONTRACT, TORT OR OTHERWISE, ARISING FROM,
OUT OF OR IN CONNECTION WITH THE SOFTWARE OR THE USE OR OTHER DEALINGS IN THE
SOFTWARE.
```

### Arquivo `diagramas/aula01.mmd`

```text
flowchart TD
  A[14h no pátio] --> B[15h na estrada]
  B --> C[Chega a notícia de 13h30]
  C --> D{Qual relógio?}
  D -->|Medição| E[Estrada]
  D -->|Chegada| F[Fila]
```

### Arquivo `diagramas/aula10.mmd`

```text
flowchart TD
  A{Chave menor que 30?} -->|Sim| B[10 e 20]
  A -->|Não| C[30 e 40]
```

### Arquivo `diagramas/aula11.mmd`

```text
flowchart TD
  M[Memória] --> N[Segmento novo com A igual a 9]
  N -->|A encontrada| V[Devolver 9]
  N -->|Só para B| A[Segmento com A igual a 1 e B igual a 7]
```

### Arquivo `diagramas/aula13.mmd`

```text
flowchart TD
  A[Sequência 1 e valor 45] --> B[Sequência 2]
  B --> C{Há quatro bytes do valor?}
  C -->|Sim| D[Somar a segunda operação]
  C -->|Não| E[Parar na primeira]
```

### Arquivo `diagramas/aula16.mmd`

```text
sequenceDiagram
  participant A as Relatório
  participant B as Diário
  participant C as Entrada
  A->>B: Contar
  B-->>A: Zero
  C->>B: Confirmar C16
  A->>B: Contar de novo
  B-->>A: Zero ou um
```

### Arquivo `diagramas/aula22.mmd`

```text
flowchart TD
  A[Candidato A] --> X[Eleitor 0]
  A --> Y[Eleitor 1]
  B[Candidato B] -. Recusa .-> Y
  B --> Z[Eleitor 2]
```

### Arquivo `diagramas/aula24.mmd`

```text
sequenceDiagram
  participant A as Sessão A
  participant B as Sessão B
  A->>A: Obter 1 e esperar
  B->>B: Obter 2 e confirmar
  B->>B: Guardar marca 2
  A->>A: Confirmar 1
  B->>B: Procurar acima de 2
```

### Arquivo `diagramas/aula27.mmd`

```text
flowchart TD
  A[Leitura] --> B[Pendência]
  B --> C[Selecionar lote]
  C --> D{Confirmou?}
  D -->|Sim| E[Efeito gravado]
  D -->|Reverteu| B
```

### Arquivo `diagramas/aula31.mmd`

```text
flowchart TD
  A[40 décimos] --> B[Revisão 1]
  B --> C[Chegam 80 décimos]
  C --> D[Revisão 2 com média 60]
  D --> E[Republicar sem mudanças]
  E --> D
```

### Arquivo `diagramas/aula40.mmd`

```text
flowchart TD
  A[Sensor de Nara] --> B[Diário]
  C[Portão do Doca] --> D[Saídas]
  B --> E[Mapa]
  D --> E
  B --> F[Pendências]
  F --> G[Análise de temperatura]
```

## Partindo de outra pasta

Baixe o [projeto de conferência](arquivos/rastro.tar.gz) numa pasta vazia separada. Confira os nomes com `tar -tzf rastro.tar.gz` antes de extrair. Para comparar, use `diff -ru` entre os dois diretórios e confira também `test -x m` em cada raiz. Use nomes de projeto Compose distintos se houver dois estudos abertos.

```bash
tar -xzf rastro.tar.gz
cd rastro
sufixo=$(docker run --rm --network none mcr.microsoft.com/dotnet/sdk:10.0.405 cat /proc/sys/kernel/random/uuid)
export COMPOSE_PROJECT_NAME="rastro-${sufixo:?}"
echo "$COMPOSE_PROJECT_NAME"
docker compose run --rm -T dev bash montar validar
```

O atalho é `./m validar`. A edição exige 40 aulas em sequência. Anote o nome da bancada do pacote e volte ao nome do seu projeto antes de retomar seus arquivos. A primeira passagem compila incrementos e verifica o defeito exato entre dois controles. Na passagem final todas as fontes estão juntas. Se surgir uma diferença, procure a primeira aula divergente e isole-a. Uma versão atual do código pode esconder a ausência de uma etapa antiga. Se a imagem estiver desatualizada, reconstrua com `docker compose build dev`. Encerre com `docker compose down`. Para recomeçar sem alterar seus dados anteriores, use outro diretório com nome diferente e outro nome de projeto do Compose.

---

[O último telefonema de Nara](40%20-%20O%20%C3%BAltimo%20telefonema%20de%20Nara.md) · [Sumário](Sum%C3%A1rio.md)
