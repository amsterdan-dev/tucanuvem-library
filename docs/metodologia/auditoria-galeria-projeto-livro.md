# (23/34) Galeria · GraphQL com ASP.NET Core

Parti da base local `9b11d76`. O [projeto](../../books/csharp/galeria/project/README.md) serve uma mostra fictícia. A [edição em português](../../books/csharp/galeria/pt-br/Sumário.md) percorre as 14 aulas do totem à inauguração. Os leitores receberam apenas as páginas. Os revisores técnicos trabalharam separadamente com o programa.

## Projeto de referência

Na primeira fase três agentes examinaram o comportamento GraphQL, as gravações e a montagem. Em cópias de estudo executei o mesmo conjunto de variações antes e depois das mudanças. Usei o SDK do projeto com PostgreSQL e invoquei as aulas pelo programa temporário da prova.

| Experimento | Antes | Depois |
| --- | --- | --- |
| Aula 3, trocar `titulo` por `texto` | Zero buscas de autoria parecia suficiente | A prova recusa a seleção que não entregou Vento |
| Aulas 8 e 9, trocar os títulos ao ler a lista | Os totais de SQL e os nomes dos artistas ainda passavam | As duas aulas recusam a lista de títulos trocada |
| Aula 10, recusar a página de uma peça | A prova passava | Uma peça deve devolver 1 e zero peças precisam ser recusadas antes do SQL |
| Aula 12, apagar só o aviso do campo antigo | As duas telas funcionavam e a prova passava | A inspeção do esquema exige `titulo` desaconselhado com o motivo e `nome` vigente |

Retirei a aula 14 de uma cópia. Substituindo só a função de execução por uma impressão do número, vi que o percurso anterior terminava na 13. O novo `validar` avisou qual arquivo faltava antes de compilar. A verificação editorial também exige as 14 aulas. Cada instalação recebe um nome de Compose para separar as tabelas que a bancada recria.

Na aula 13, uma disputa válida deixa o vencedor na revisão 2. Uma edição posterior grava Ar na revisão 3. Separei os momentos na saída e corrigi o registro técnico do projeto. Na variante defeituosa já se chega a 3 durante a disputa. Na aula 14 isolei a contagem de cada consulta e conferi os títulos após a atualização de autoria.

Os três revisores independentes da segunda fase não apontaram outra pendência técnica relevante. Os sete capítulos com alterações em C# completaram a sequência de sucesso, falha prevista e recuperação em Docker. A verificação integral da edição inclui o ensaio adicional de recusa de JSON servido como texto.

## Primeira turma e correções

A1, A2 e A3 eram agentes em papel de estudante. Partiram do [Sumário](../../books/csharp/galeria/pt-br/Sumário.md) e da Montagem A da cópia `650c95907e73`, identificada pelos primeiros doze dígitos do SHA-256 das páginas em ordem de nome. Os três transcreveram a infraestrutura e as aulas em diretórios vazios, usando scripts próprios para os blocos de código. Cada conjunto de 26 arquivos coincidiu com a montagem independente em caminhos, conteúdo e permissão de execução. Cada agente testou a projeção da primeira obra com um recorte de C# em Docker, sem levar adaptações para a entrega.

A1 e A2 procuraram uma resposta HTTP antes da primeira aula. A2 e A3 distinguiram a projeção de Vento da prova do embargo em ambas as consultas da aula 6. Em três bancos separados executei `bash validar` com os números 10, 13 e 14, respectivamente. Confirmei por SQL a inserção do código 5 com o 4 ainda reservado, a gravação de Ar na revisão 3 e as três autorias públicas Luz do Sul, Bia e Luz do Sul.

- A Montagem A agora localiza a primeira inspeção HTTP na aula 4. Esclareci que cada aula escolhe sua raiz de consulta, embora o código se acumule. O encerramento confere o projeto antes de desligar os contêineres e distingue a preservação dos volumes do descarte opcional.
- Executei em cópias as consultas de grafia, seleção de objeto, erro de campo e apelidos. A consulta `Titulo` manteve o contador em 1, `destaque` sem subseleção foi recusado e `titlo` gerou erro com HTTP 200. Os apelidos separaram Vento e Pátio. Sua retirada gerou conflito. O texto indica onde inserir as consultas sem alterar os contadores originais e quando restaurar o arquivo.
- Expliquei a passagem de parâmetros ao SQL e distingui o vetor de artistas dos dois inteiros da paginação. As propostas de edição levam na variável a revisão realmente lida. A investigação indica se um erro do editor ocorreu na leitura ou na gravação.

### Novas contraprovas

Apliquei as mesmas alterações em cópias da primeira edição lida e da solução. As quatro passavam antes e foram detectadas após as correções.

| Alteração reproduzida | O que passou a ser exigido |
| --- | --- |
| Retirar a chave `ficha` da resposta ausente | Presença da chave com nulo explícito |
| Retirar `nota` da resposta parcial | Chave nula, mensagem de reserva e caminho completo do erro |
| Trocar de 3 para 2 o multiplicador de listas | Duas listas passam com três leituras. Três listas são recusadas sem SQL |
| Passar o padrão de duas obras para uma em ambos os esquemas | Resposta de referência fixa no totem com Vento e Pátio, reaproveitada sobre HTTP |

Os três revisores da segunda fase técnica reexaminaram os ajustes. Conferi a recuperação das seis aulas modificadas e a oficina sem o filtro de visibilidade. Esta interrompeu a aula 14 na consulta da página que deveria estar vazia.

## Segunda turma

Os agentes B1, B2 e B3 fizeram novas transcrições a partir das 16 páginas da edição `cc6e38d92c83` e chegaram à aula 14. As três cópias reproduziram os 26 arquivos. Em Docker, cada estudante verificou o ciclo da aula 1 em um recorte sem pacotes de terceiros. A coordenação ficou com as provas integrais.

- B1 salvou deliberadamente `1.cs` no lugar de `01.cs`. Reproduzi a saída 2 sem indicação de arquivo na validação da aula 1. O montador agora dá o caminho exato e confere cada etapa anterior. Testei a ausência de `01.cs` ao montar 01 e 02, além das entradas `1`, `00` e `15`.
- B2 voltou a perguntar quando se demonstra o embargo. Explicitei o alcance da primeira aula e a ligação com a sexta. Antes de iniciar a montagem, B2 consultou o estado Git e orientações gerais do leitor, sem consultar a solução da Galeria ou outras tentativas. Por isso incluí outra turma completa na confirmação final.
- B3 distinguiu a impressão temporária do contador da saída depois de retirar as duas linhas da experiência de grafia. Não encontrou impedimento na reprodução do contrato.

Na passagem para a edição final, o único arquivo alterado entre os dois pacotes foi `montar`. O script e sua transcrição na montagem coincidem.

## Terceira turma e confirmação

C1, C2 e C3 partiram separadamente da edição `8d457dbe9c89`, transcreveram os 12 arquivos de montagem e as 14 aulas e provaram a projeção mínima em Docker. Cada tentativa congelada reproduziu o pacote e preservou a permissão de execução de `m` e a forma do arquivo de trava. As cópias B e C passaram pelos mesmos três ensaios com bancos independentes da turma A.

C1 e C3 identificaram a ordem ambígua entre ler o contador e apagar as linhas da experiência. Reordenei as instruções de previsão, execução, observação e restauração. C3 também pediu que a conferência do ambiente ficasse separada do comando que recria as tabelas. O encerramento agora separa esses blocos.

C2 encontrou dois limites ainda sem prova. Em uma cópia aceitei a página de quatro obras e, em outra variação, fixei em 1 o identificador que o comando de escrita recebia. A versão anterior aceitava as duas alterações. A nova prova recusa o teto incorreto e detecta a edição que não atinge a segunda gravura. Com o código correto, a página de três passa, quatro falha antes do SQL e a proposta para a obra 2 preserva a obra 1.

Os revisores técnicos voltaram a conferir os dois exemplos. C1, C2 e C3 remontaram as mudanças em cópias separadas. Apenas `aulas/10.cs` e `aulas/13.cs` mudaram nos 26 arquivos da tentativa anterior. A última leitura de C1 separou a leitura logo após a disputa da consulta final. Os três confirmaram a correção desse parágrafo. O vencedor na revisão 2 fica em `atual`. A consulta final à obra 1 já devolve Ar na revisão 3.

## Parecer local

A edição final em português do Brasil, `2b29e91e9da8`, tem 16 páginas. O arquivo de recuperação reproduz os 26 arquivos prometidos. Conferi os blocos de terminal, os 65 destinos locais e os seis recursos da edição. Os blocos de código da última leitura ficaram inalterados na correção de tempo da aula 13.

- Em Docker, `bash .github/validar-livro.sh galeria` reproduziu a montagem com PostgreSQL 18.7, os pacotes da trava e o servidor local. O teste adicional da aula 4 retirou a guarda de mídia e obteve a falha específica de 415. Na sequência, as 14 aulas produziram 28 sucessos e 14 falhas intencionais com código 42 e a mensagem de `criterios` na ordem prevista. Conferi os mesmos totais nas três edições de leitura.
- Nas três últimas remontagens executei `bash validar 10`, `bash validar 13` e `bash validar 14` em bancos separados. Confirmei por SQL as obras públicas 1, 2, 3 e 5, os nomes Ar e Sol nas revisões 3 e 2 com as demais revisões intactas e as autorias após a alteração. A sequência de leituras da última prova foi 1, 2, 0, 2 e 1.
- Os agentes trabalharam como estudantes, sem turma humana. A cada tentativa coube a transcrição e o ensaio isolado. O ensaio das 14 aulas usa o pacote equivalente. Os cenários de banco, permissões simuladas e clientes são locais. A prova não mede tráfego de produção nem implementa login externo.

Concluí a etapa C sem pendências relevantes identificadas no escopo do curso. Sem envio ao GitHub ou à Railway.
