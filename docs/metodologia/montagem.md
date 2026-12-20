# Montagem a partir das páginas

## Qual pergunta estávamos testando

Em 20 de dezembro de 2026, partimos de `04ee2ba` do acervo e do leitor `224f8b0`. A [auditoria das 32 obras](auditoria-32/README.md) e a [revisão de modernidade](modernidade/README.md) já verificavam a experiência com os materiais oferecidos. Faltava separar, em 14 projetos, o que o estudante montava do que a base pronta entregava.

Nas 18 obras restantes já havia uma tentativa iniciada em pasta vazia. Esse grupo inclui os estudos de caso [Balcão](auditoria-32/eshop-on-web.md) e [Encontros](auditoria-32/mymeetings.md), que começam sem solução montada e distribuem incrementos por capítulo. Esses dois percursos ainda usam anexos. Esta rodada não os classifica como reprodução exclusiva de Markdown.

## Como os seis leitores trabalharam

1. Três agentes sem histórico receberam, em pastas separadas, somente os 217 arquivos Markdown da edição anterior e acesso ao Docker. Um ficou com dez projetos de aulas C#, outro com Cofre e Frota e o terceiro com os dois laboratórios operacionais. Não podiam consultar projetos, anexos ou material externo. Conservamos as tentativas antes da comparação.
2. Conferimos o que precisaram improvisar. Os 156 blocos de aula dos dez primeiros projetos eram recuperáveis. Na primeira montagem, 47 etapas cumulativas compilaram e 33 completaram execução, recusa prevista e recuperação. Outras nove funcionaram como recortes. A tentativa não dispunha de todas as dependências. Essa medida descreve o ensaio, não uma limitação universal do código.
3. Como editores, usamos o código já distribuído nos pacotes para ensinar as partes ausentes. Mantivemos o download como atalho. O primeiro capítulo encaminha à montagem. Os cadernos explicam por que cada grupo de arquivos existe, como conferir a montagem e onde retomar a narrativa. No Cofre, os arquivos que mudam ficam na própria aula.
4. Três novos agentes, sem o parecer nem a tentativa inicial, receberam as 243 páginas dos mesmos livros já com os cadernos. Transcreveram os blocos em Docker, criaram os diretórios e geraram as duas travas da web a partir dos comandos do texto. Comparamos cada entrega congelada com o pacote e com os caminhos correspondentes de `project/`. Não fornecemos as ferramentas privadas de validação como parte da solução.
5. Depois da segunda leitura, esclarecemos a sequência de preparação e a distinção entre as duas formas de começar. Acrescentamos ao Pátio a distribuição opcional no capítulo 3 e a testamos separadamente. Documentação, licenças e diagramas de texto entram na comparação. Estado de execução e ferramentas editoriais privadas ficam de fora.

## Parecer por livro

A coluna inicial mede quantas aulas cumulativas terminaram a prova completa antes da correção. O traço indica que aquele laboratório usou outro tipo de ensaio. A última contagem é de arquivos idênticos, incluindo o atributo de execução, sobre o total distribuído.

| Projeto | Ciclos iniciais | Arquivos finais | Lacuna e correção |
| --- | ---: | ---: | --- |
| [Esteira](../../books/csharp/esteira/pt-br/Sum%C3%A1rio.md) | 13/20 | 33/33 | O seletor de aula e o destino dos lotes mudavam o sentido da prova. Acrescentamos o montador e o roteiro de diagnóstico. A aula 13 volta pelo bloco da própria página. |
| [Conector](../../books/csharp/conector/pt-br/Sum%C3%A1rio.md) | 3/16 | 34/34 | A leitura em C# não substitui a passagem pelo caixa Go e pelo painel TypeScript. Incluímos os dois contratos completos, os dois clientes e a construção do portal. |
| [Condomínio](../../books/csharp/condominio/pt-br/Sum%C3%A1rio.md) | 3/16 | 28/28 | A primeira tentativa precisou deduzir o papel de banco e o diretório gravável. O leitor consegue seguir a conexão desde o pedido até o usuário da sessão. |
| [Viagem](../../books/csharp/viagem/pt-br/Sum%C3%A1rio.md) | 1/16 | 30/30 | O contrato não bastava para gerar os dois lados de gRPC. O projeto, a trava e a composição permitem usar também o intermediário e o painel. |
| [Central](../../books/csharp/central/pt-br/Sum%C3%A1rio.md) | 6/14 | 26/26 | A criação do par servidor e cliente estava implícita. O exercício agora separa receber uma resposta de confirmar a entrega da conversa. |
| [Placar](../../books/csharp/placar/pt-br/Sum%C3%A1rio.md) | 1/15 | 27/27 | O primeiro leitor escolheu por conta própria o pacote Redis. A edição mostra a versão resolvida, como a chave chega ao cliente e onde vive a cópia persistente. |
| [Acervo](../../books/csharp/acervo/pt-br/Sum%C3%A1rio.md) | 1/14 | 26/26 | O leitor tinha a consulta, sem o nó de busca para atendê-la. A bancada inclui PostgreSQL e OpenSearch, com a prova da troca de índice. |
| [Galeria](../../books/csharp/galeria/pt-br/Sum%C3%A1rio.md) | 1/14 | 26/26 | O teste da primeira etiqueta bastava em memória. O texto agora inclui o servidor, o cliente e as dependências para conferir o corpo transportado. |
| [Razão](../../books/csharp/razao/pt-br/Sum%C3%A1rio.md) | 4/15 | 27/27 | As primeiras operações cabiam em memória. A montagem detalha as conexões usadas para observar o que outra sessão consegue ler. |
| [Legado](../../books/csharp/legado/pt-br/Sum%C3%A1rio.md) | 0/16 | 28/28 | A primeira aula já exige o banco. A execução de caracterização passa a vir depois de salvar o código na rota manual. |
| [Cofre](../../books/csharp/cofre/pt-br/Sum%C3%A1rio.md) | — | 38/38 | As dez etapas próprias usaram um adaptador SQL e uma pasta temporária para objetos. Incluímos as sobreposições completas, o simulador S3 e uma alteração controlada por aula. |
| [Frota](../../books/csharp/frota/pt-br/Sum%C3%A1rio.md) | — | 31/31 | O primeiro leitor obteve a placa e os roteiros sem o empacotamento do nó. A montagem liga cada parte à página correspondente e repete a conferência do contexto. |
| [Pátio](../../books/csharp/patio/pt-br/Sum%C3%A1rio.md) | — | 84/84 | Os testes de banco e de API isolados ainda exigiam inferir as integrações. O roteiro inclui a montagem, a trava web e a distribuição limpa para o capítulo 3. |
| [Travessa](../../books/csharp/travessa/pt-br/Sum%C3%A1rio.md) | — | 81/81 | A primeira replicação real funcionou sem o percurso completo da entrada até o banco. As sete partes conectam sessão, roteamento, repetição, promoção e diagnóstico. |

## Como repetir

Na raiz do acervo, use a mesma entrada da validação editorial em um contêiner de leitura.

```bash
docker run --rm --network none --user "$(id -u):$(id -g)" \
  -v "$PWD:/acervo:ro" -w /acervo node:26-bookworm-slim node .github/editorial.mjs
```

O [verificador](../../.github/montagem.mjs) recebe as páginas e só depois abre a lista do pacote e as fontes. A etapa estática trabalha com resumos SHA-256. Os [controles](../../.github/testar-montagem.mjs) exercitam arquivos repetidos, caminhos inválidos, quebra final, ausência de bloco e cercas Markdown aninhadas. O leitor e a conferência de direitos devem interpretar da mesma forma os exemplos de Markdown incluídos dentro de outros blocos.

- Nas páginas de montagem e nas etapas do Cofre, use `### Arquivo` ou `### Executável` com o caminho relativo entre crases, uma linha em branco e o bloco integral. Indique ` · sem quebra final` nos casos em que a última linha não termina com LF. Identifique o comando de permissão para quem está escrevendo à mão.
- Os dez projetos de aulas C# usam o bloco `csharp` único de cada capítulo. Frota usa o bloco `sh` da aula e a tabela de arquivos auxiliares da montagem. Atualize o mapa da conferência se o formato mudar.
- Nas duas aplicações web, a verificação sem rede confere a impressão declarada contra a trava versionada. A regeneração efetiva exige internet e uma pasta nova só com o manifesto. Use a receita da Montagem B de cada livro e confira a soma antes de aceitar a atualização.
- O teste por obra no Actions compara o pacote com o projeto e executa o roteiro editorial de cada livro. Para repetir a experiência independente, entregue apenas cópias dos Markdown ao estudante, congele a resposta e teste cópias dela em Docker. Não execute comandos extraídos da prosa sem revisão. Reserve o nó privilegiado do Frota a um executor descartável.

A igualdade de 519 arquivos mede reprodutibilidade. Uma solução alternativa pode cumprir o mesmo contrato sem ser idêntica. Conferir o aprendizado ainda requer explicar a falha, testar a recuperação e observar alguém resolvendo o problema sem conhecer a resposta.
