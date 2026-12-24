# Placar · caderno de engenharia

A mesa de um torneio recebe as súmulas. Um telão mostra a classificação ao vivo. Caju e Duna empatam, um fiscal corrige a pontuação e a tela perde o conteúdo enquanto a rodada continua. A súmula tem autoridade sobre os pontos. Placar comunica a posição pública. Pódio excluiria justamente o restante da lista cujo empate será testado. Público com SQL, tarefas, HTTP e Docker do percurso anterior. Vitrine apresenta desempenho e Escala discute concorrência no banco. O eixo aqui é o ciclo de vida de projeções descartáveis no Redis.

## Plano do laboratório

| Capítulo | Decisão | Contraprova e evidência | Aplicação fora do torneio |
| --- | --- | --- | --- |
| 01 | Definir empate | Confirmar 1, 1 e 3 | Concursos |
| 02 | Multiplexar conexões e separar chaves | Mesmo participante em duas provas | Idiomas |
| 03 | Usar conjunto ordenado | Ordem estável no empate e posição pública | Salas de espera |
| 04 | Paginar sem cortar o empate | Incluir as oito equipes empatadas | Bolsas |
| 05 | Confirmar pontos no PostgreSQL | Duas tentativas de uma mesma súmula | Créditos |
| 06 | Cache sob demanda | Contar acessos à fonte e invalidar | Perfis |
| 07 | Expirar e observar | Renovação que perdeu o limite | Catálogos |
| 08 | Impedir preenchimento atrasado | Escrita antiga recusada por versão | Preços |
| 09 | Reduzir rajadas | Respeitar o novo dono da chave | Relatórios |
| 10 | Propagar invalidação | Perda do aviso com assinante fora | Vários processos |
| 11 | Comparar agrupamento e atomicidade | Estados intermediários e corte consistente | Contadores |
| 12 | Fazer degradação controlada | Redis inacessível e resposta útil via HTTP | Atendimento |
| 13 | Construir geração paralela | Leitor preserva acesso durante a montagem | Exportação |
| 14 | Repetir o diário | Atualização posterior ao recorte | Catálogos |
| 15 | Reconstruir durante escrita | Confrontar posições, pontos e empates com SQL | Projeções |

## Reconstrução e material

Leia o [sumário](../pt-br/Sum%C3%A1rio.md) e extraia o pacote em uma pasta vazia. O script de validação compara os arquivos e todos os blocos C# com o que o estudante recebe. Apenas em rede interna de teste. A bancada usa PostgreSQL com confiança local, Redis sem persistência e credencial gerada em volume descartável. O papel administrativo prepara o diário fictício a cada capítulo que depende dele. Não conectar a serviços reais. Anote o nome exibido e mantenha esse terminal. Para retomar a mesma bancada, exporte `COMPOSE_PROJECT_NAME` com o nome anotado. Dê um nome diferente a cada cópia, pois as execuções reiniciam os dados de estudo.

```bash
sufixo=$(docker run --rm --network none --entrypoint cat mcr.microsoft.com/dotnet/sdk:10.0.405 /proc/sys/kernel/random/uuid) || exit 1
export COMPOSE_PROJECT_NAME="placar-${sufixo:?}"
echo "$COMPOSE_PROJECT_NAME"
docker compose build dev
docker compose up -d --wait db redis
docker compose run --rm -T dev bash montar 01 aula
docker compose run --rm -T dev bash validar
```

A versão abreviada preserva `./m dotnet`, `./m shell`, `./m aula NN`, `./m erro NN`, `./m redis` e `./m sql`. Na raiz do acervo execute `bash .github/validar-livro.sh placar`. Para remontar o pacote a partir da referência, execute em `project` a lista positiva. O código gerado de terceiros permanece no ambiente de construção, fora do pacote.

```bash
docker run --rm --network none --user "$(id -u):$(id -g)" \
  -v "$PWD:/livro:ro" -v "$PWD/../pt-br/arquivos:/saida" -w /livro \
  mcr.microsoft.com/dotnet/sdk:10.0.405 bash -eco pipefail \
  'bash scripts/arquivos | tar --mtime=@0 --owner=0 --group=0 --numeric-owner -T - -cf - | gzip -n > /saida/placar.tar.gz'
```

## Parecer técnico e pedagógico de 19/12/2026

- **Bancada.** SDK 10.0.405, Npgsql 10.0.4, PostgreSQL 18.7, StackExchange.Redis 3.6.0 e Redis 8.6.10. Ajustados dono e leitura da credencial para o UID do usuário da imagem dev, sem expor seu conteúdo. O multiplexador atravessou as leituras de duas interfaces GetDatabase que apontam ao mesmo banco Redis. Um empate de oito equipes resultou em nove linhas incluindo a líder. O prazo desapareceu na substituição sem KEEPTTL. O resultado atrasado de 12 não substituiu 14. Duas conexões reproduziram a troca de responsável e a ausência de assinatura no Pub/Sub. Em falha de conexão para o endereço sem serviço, a rota devolveu a classificação PostgreSQL completa.
- **Reconstrução.** A projeção descartável foi retirada por chave, sem limpar o servidor. No intervalo controlado, duas tentativas da mesma súmula e uma correção legítima levaram o diário à versão 5. O teste final conferiu cada campo de cada linha com a soma e a janela rank do PostgreSQL. Inspeção independente de ZRANGE e psql confirmou -18 no conjunto ordenado para cada equipe e 18 pontos para cada uma na fonte. Não aplicar os lançamentos tardios deixou Lago em terceiro com 12. A compilação de uma prova intermediária exigiu materializar a consulta aguardada antes de entrar em SequenceEqual.
- **Limites.** Há uma única instância Redis. A aula 14 pausa e retoma dois reconstrutores com rascunhos separados. O script local evita intercalação, sem garantir uma transação entre serviços. Todos os escritores de treinamento usam o bloqueio consultivo do mesmo torneio. A bancada não simula cluster, perda do banco ou falha de disco. O cálculo de classificação começa manual, recebe uma implementação incremental na leitura e termina com uma segunda via de conferência. Quatro diagramas originais inspecionados. Revisão assistida por IA, sem leitura-piloto humana.
- **Pacote e leitor.** A receita editorial reconstituiu a instalação em volumes novos, comparou os fontes com o pacote e os exemplos em C# com cada página. Passaram as 15 sequências de funcionamento, falha esperada e recuperação. Leitor com 32 testes aprovados. No Chromium em Docker foram conferidos 16 artigos, 41 blocos de código, 90 destinos internos com repetições e cópia por teclado nos 15 capítulos em 360 px claro e 1.280 px escuro. Lebre em fundo #B8F5DC na estante. Conferidos foco, Enter, mouse, saída, pausa, movimento reduzido, toque, busca, tela sem JavaScript e sem imagem.

## Aula 08 · versões de 64 bits

O controle no [Lua do Redis](https://redis.io/docs/latest/develop/programmability/lua-api/) compara 2 elevado a 53 e o inteiro seguinte após conversão. Na chave auxiliar exigimos a transição de 9 para 10, os dois vizinhos grandes, a recusa do atraso e de valores não canônicos ou acima de `long.MaxValue`. O último par precisa manter 9007199254740993 e 14. A origem dessas versões é simulada e a comparação não conserva um limite mínimo depois da expiração.
