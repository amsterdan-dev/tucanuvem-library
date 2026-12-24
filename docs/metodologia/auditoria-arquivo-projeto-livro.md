# (11/34) Arquivo · Identidade e autorização com ASP.NET Core

Revisamos o [projeto](../../books/csharp/arquivo/project/README.md) a partir de `90eea45`. Duas fases independentes de três agentes examinaram as regras da pasta, a concessão e a retirada do convite, a persistência, os registros, a montagem e o isolamento dos laboratórios. A coordenação reproduziu os casos em Docker com os personagens do livro.

## O documento que aparece na lista

Em uma cópia, mantivemos a lista e impedimos que o convidado lesse a ata individual. Os três testes antigos de compartilhamento ainda passaram. O teste revisado de revogação exigiu 200 e obteve 404. Restaurar o método recuperou os três casos.

`SharingTests` verifica a mesma pessoa antes, durante e depois da concessão. Confere o título original, a revisão visível enquanto o convite vale e a negativa após a retirada. A aula 4 reproduz o desvio na prova editorial. Na jornada da aula 11 também incluímos a consulta individual com o convite em vigor, antes e depois da edição.

## Retomada e diagnóstico

- O comando do guia da etapa 7 admitia 16 testes. Omitimos um caso da classe de origens numa cópia. Com 16, o comando ainda teve sucesso. Com 17, a plataforma saiu com 9. A correção conserva as contagens da medição histórica.
- Alterar o programa na referência bloqueava a extração de uma etapa para estudo. Separamos a recuperação de uma etapa da comparação integral da referência. O modo integral também procura fontes C# em subpastas, exceto nas saídas de compilação.
- O teste de registro distingue consulta, corpo, cabeçalho e cookie com mensagens fixas. O executor exige o diagnóstico do canal alterado. Evitamos imprimir os valores de prova.
- Os comandos e os atalhos de integração identificam o ensaio com nome exclusivo. O Docker continua escolhendo a rede por padrão. Nos ensaios locais fornecemos faixas privadas disponíveis, sem alterar a configuração global.

Na cópia alterada, recuperamos a etapa 7 em destino novo e recusamos a segunda gravação sobre ela. Um arquivo C# excedente em subpasta também fez a comparação integral falhar. Depois da restauração, os 17 casos passaram.

A coordenação ensaiou em rede local as três instâncias HTTPS. Os códigos foram 200, 200 e 401. O ensaio de federação usou Keycloak e Chromium com quatro perfis fictícios, incluindo a leitura individual enquanto a concessão estava em vigor.

## Montagem a partir do [livro](../../books/csharp/arquivo/pt-br/Sumário.md)

Cada agente recebeu somente as páginas em português, sem o projeto de referência. As três primeiras reconstruções (`32c84620206c`) chegaram aos 42 arquivos, inclusive a permissão do atalho. Os três estudantes identificaram o mesmo salto na tabela da aula 4. A revisão passava para 1 sem mostrar a ação que mudou a ata. Incluímos a concessão bem-sucedida por Ana antes do formulário incompleto e registramos 204 e 400.

- `arq_a1` retirou a permissão de leitura pública da prontidão, observou 401 em vez de 200, restaurou a permissão e passou nos 19 casos.
- `arq_a2` substituiu o conflito por 404. Só a prova de concorrência falhou. Após a restauração passaram os três testes de compartilhamento e os 19 da suíte.
- `arq_a3` prolongou o intervalo da aula 5. A sessão anterior recebeu 200 em vez de 401. A falha prevista impedia a prova das duas senhas. Restaurar o intervalo zero recuperou os 19 casos. Movemos a asserção da resposta já obtida para depois das duas verificações de entrada e explicamos a ordem na aula. A equipe técnica reconferiu a alteração.

As 12 etapas do livro passaram no laboratório editorial, com 12 desvios intencionais e recuperação. A última mudança de código afetou somente o teste da aula 5 nas etapas 5 a 12.

A receita completa usa `bash .github/validar-livro.sh arquivo` no acervo. Para os serviços separados usamos `./m cluster` e `./m federation` em cópias do projeto. Na repetição dirigida, compilamos com `dotnet build tests/Checks -warnaserror`, selecionamos `dotnet test --project tests/Checks --filter-class RecoveryTests` e restauramos a etapa 5 após obter o diagnóstico da sessão ainda aceita. A suíte restaurada passou nos 12 casos da etapa.

Repetimos a prova de recuperação nas oito etapas afetadas e os 19 testes finais, sem falhas nem omissões depois de restaurar. As quatro primeiras etapas permaneceram iguais.

## Confirmação

Três novos estudantes receberam a edição `50c037761bfe`. Conferimos também os 24 destinos de links locais.

- `arq_b1` encaixou as 42 substituições uma vez cada e confirmou que trocar 409 por 404 reprovava somente a edição concorrente. Após a recuperação, os 19 casos passaram.
- `arq_b2` passou nos 19 testes, constatou uma falha ao trocar o conflito e recuperou os três casos direcionados. Antes de receber a tarefa, consultou o estado do Git e o resumo de arquitetura do leitor. Não consultou a solução. A questão da aula 11 pressupunha diferença entre três leituras corretas. Além disso, duas tinham o mesmo rótulo de diagnóstico.
- `arq_b3` compilou com avisos tratados como erros, encontrou o marcador de consulta na variação de `TrailTests` e recuperou a prova inicial. A alteração intencional também emitia CS8604 na compilação comum. A variação da aula 12 e o executor agora usam `QueryString.ToString()`.

A questão da aula 11 passou a perguntar em que leitura se perceberia uma alteração indevida apesar da resposta 404. Simulamos em Node três respostas de título incorreto com 200, uma de cada vez, no trecho das asserções. Cada falha indicou a fase esperada, respectivamente edição com convite, revogação e tentativa tardia. O estado normal espera o título Revisada nas três leituras.

Os três estudantes preservaram os originais e repetiram a montagem em pastas vazias com as aulas 11 e 12 corrigidas. Os 42 arquivos de cada montagem coincidiram com os do percurso final, inclusive a permissão do atalho. Os três identificaram a terceira leitura de Ana sem outra dificuldade relevante. A revisão das variações pelos estudantes nessa última passagem foi por leitura.

Os três revisores técnicos conferiram as últimas mudanças. A coordenação executou novamente as etapas 11 e 12, com 18 e 19 testes respectivamente, e a federação com as quatro pessoas. A variação da consulta compilou com avisos tratados como erros, falhou pelo marcador de consulta e a classe passou após a restauração. As páginas finais em português têm identificação `e6ad37571183`.

A prova é local, com agentes, dados de demonstração e serviços descartáveis. Não mede a experiência de estudantes humanos nem o comportamento de um provedor de produção. Não houve publicação.
