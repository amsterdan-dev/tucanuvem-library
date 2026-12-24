# (14/34) Oficina · DDD aplicado com C#

A revisão da edição em português partiu da base local `19ba4b7`. Foram separados o [projeto](../../books/csharp/oficina/project/README.md) e os [13 capítulos](../../books/csharp/oficina/pt-br/Sumário.md). Todos os pareceres independentes são de agentes. Os testes locais usam atendimentos fictícios, arquivos SQLite descartáveis e serviços separados do perfil de estudo.

## Projeto de referência

Na primeira fase, a revisão das regras de negócio encontrou uma inclusão já liberada, sem o recibo da versão. A revisão da persistência demonstrou que uma alteração direta poderia desfazer a liberação e preservar um recibo que o painel ainda apresentaria. Eram chamadas à interface do repositório. O caminho usual pelo balcão já impedia as duas. Acrescentei o caso em que a cópia passada como leitura anterior omite o aceite, apesar de conservar o número do controle. No ensaio da API, a terceira revisão identificou um parecer ambíguo com dois valores de edição e uma contagem desatualizada no manual.

Na cópia de controle, `dotnet build tests/Checks -warnaserror` e `dotnet test --project tests/Checks --no-build --output Detailed` mostraram cinco falhas em 65 casos. A inclusão imprópria, a reabertura e a leitura adulterada foram aceitas. Nos dois caminhos da prova de HTTP, o corpo com a edição repetida recebeu 200 em lugar de 400.

- A abertura confere a fotografia inicial com o atendimento recém-criado. A leitura protege a identidade e a decisão final. A revisão reaproveita a regra do atendimento e cada confirmação preserva o restante da ficha. A verificação do recibo atende tanto a memória quanto o SQLite. A prova de recibo ausente ou trocado parte de um aceite já gravado, para isolar a falta do fato.
- A atualização confere os campos anteriores e o controle dentro da própria escrita condicional. Ficha e recibo continuam na mesma transação. O teste verifica também a nova consulta e a repetição da autorização.
- O leitor de JSON recusa propriedades duplicadas. A prova envia o texto bruto, verifica a recusa e relê as duas decisões. O manual e o atalho do ensaio em rede usam um nome aleatório para evitar reutilizar o ambiente de uma execução interrompida.

A segunda fase técnica revisou separadamente as transições, a concorrência e a superfície HTTP com os atalhos. Os três pareceres encerraram sem nova pendência relevante. Os 65 casos passaram com as mudanças. O ensaio com `compose.rede.yaml` subiu a imagem Release em rede local, rejeitou as decisões antigas, liberou só a versão 2 e terminou com um único cartão no painel.

## Reconstrução pelo texto

As aulas 8 a 13 acompanham as mudanças na leitura, nas duas gravações, nos testes de recibo e no corpo enviado à API. O sumário informa a nova contagem. A montagem do capítulo 13 usa uma rede de ensaio independente. A reconstrução em Docker pelo validador do projeto chegou aos 13 estados, com quatro casos no primeiro e 65 no último. Os testes acusaram as 17 falhas induzidas nas cópias, inclusive o consumo de controle sem mudança e a falta de isolamento entre os domínios.

Cada agente recebeu somente o sumário e as aulas em português. As tentativas foram preservadas antes da comparação. Na primeira leitura (`bce9c3736012`), as três montagens reproduziram os 44 arquivos finais. A coordenação compilou cada uma com avisos como erros e rodou separadamente os 65 casos de `tests/Checks` com sucesso.

- A1 viu que a versão 3 com controle 8 era inalcançável. Em memória chegou a 5 antes do primeiro aceite da terceira versão. A autorização antiga foi recusada e a válida completou a liberação uma vez.
- A2 confirmou esse limite em 18 percursos. Na aula 6 forçou a cobertura a sobreviver à revisão, viu o erro nas duas ordens de chegada e o eliminou ao recuperar a regra. Na aula 13 contou quatro chamadas de `ficha` para três previsões.
- A3 demonstrou que atribuir `true` na revisão da aula 3 até inventava o aceite de quem nunca assinou. Restaurou a regra e verificou a recusa. Também reproduziu o limite da versão 3.

A aula 3 e a tabela do projeto passaram a distinguir forçar um aceite de conservar o anterior. A aula 8 parte da abertura, passa por duas revisões e duas decisões, chega ao controle 4 e pede a previsão antes de um novo aceite. A aula 13 indica os quatro pontos de consulta. A extração de todos os capítulos deu os mesmos arquivos antes e depois desses esclarecimentos.

A segunda turma começou do zero na edição `ed77fa5a5dd0`. B1 e B2 reproduziram a perda de isolamento entre versões ao provocar o erro da aula 6 e o corrigiram em cópias próprias. B2 confirmou o novo cálculo do controle. Os três perceberam que o exercício ainda atribuía a assinatura ao atendente. B3 investigou a escrita sem mudança na aula 8. A resposta explicava a pendência, mas as duas tentativas de gravar novamente depois da liberação também falhavam.

Os 65 casos passaram nas três reconstruções da segunda turma. A última edição (`ab6e735e9fae`) identifica o cliente como autor do aceite e Rui como responsável pelo registro. Explica cada uma das três falhas, o caso que continua verde e a recuperação. Os três agentes reexaminaram as aulas 3 e 8 com suas montagens preservadas. Nenhuma pendência relevante permaneceu. A comparação conferiu novamente os 44 arquivos e as permissões, sem diferença em relação ao texto. Os blocos não mudaram nas três edições. Os 27 destinos de links locais existem.

Na cópia da aula 8 extraída da edição final, retirar só a condição que protege `Salvar` e executar `dotnet test --project tests/Checks --filter-class RecepcaoTests` confirmou três falhas em quatro testes. Restaurada a condição, os quatro passaram. As provas foram locais, sem intervenção na biblioteca pública. A validação não substitui a experiência de uma turma humana.
