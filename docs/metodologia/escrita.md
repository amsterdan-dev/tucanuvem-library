# Guia de escrita e revisão da Tucanuvem

Este guia ajuda quem escreve ou revisa os livros da Tucanuvem a explicar assuntos difíceis sem perder a profundidade. Comece pelo que o leitor já entende. Mostre o que ainda falta descobrir e dê a ele uma maneira de verificar se entendeu.

As orientações valem para toda a biblioteca. Os exemplos acompanham [Reembolsos](../../books/csharp/reembolsos/pt-br/Sum%C3%A1rio.md), um sistema que ajuda uma empresa a controlar as despesas dos funcionários. Cada passagem usa a versão do projeto disponível naquele capítulo. São modelos de escrita que você pode adaptar a outras disciplinas.

O [manual editorial](../../EDITORIAL.md) orienta as decisões da obra. O [guia de didática](../didatica.md) ajuda a planejar a aprendizagem. Aqui, consulte a apresentação, as oito situações de escrita e os critérios de revisão conforme a finalidade da passagem.

[Apresentação](#como-apresentar-o-livro) · [Conceitos](#1-conceitos-abstratos) · [Aberturas](#2-abertura-de-capítulo) · [Código](#3-explicação-de-código) · [Arquitetura](#4-decisões-de-arquitetura) · [Diagnóstico](#5-diagnóstico-e-recuperação) · [Exercícios](#6-exercícios-e-desafios) · [Analogias](#7-analogias) · [Transições](#8-encerramento-e-transição) · [Revisão](#como-revisar)

## A voz da Tucanuvem

Converse com o estudante em português brasileiro. Use “vamos” para acompanhar uma construção e “você” para devolver uma decisão ao leitor. Comece pelo assunto. Mantenha o tom de um livro técnico que dá tempo para entender. Explique o que muda, por que muda e o que observar depois.

- **Uma ideia de cada vez.** Separe a definição de uma interface da discussão sobre onde implementá-la. Quando introduzir um termo, ligue-o a uma ação conhecida. Apresente a sigla junto do nome por extenso quando ela for útil.
- **Identifique quem age.** “A API chama o caso de uso” e “o projeto da API referencia a aplicação” respondem a perguntas diferentes. Nomeie o componente e a operação. Troque “isso”, “aqui” e “do lado de dentro” pelo referente quando houver duas interpretações.
- **Dê continuidade aos exemplos.** Preserve nomes, unidades, dados e versão do projeto. Mostre que 4.280 centavos correspondem a R$ 42,80. Explique qualquer alteração que possa mudar o resultado.
- **Escolha perguntas que façam o leitor pensar.** Peça uma previsão que a próxima evidência permita conferir. Se a pessoa precisa adivinhar uma regra ainda inédita, ensine a regra primeiro. Evite sucessões de perguntas e frases que tratam a dificuldade como óbvia.
- **Ajuste o detalhe à novidade.** Na primeira ocorrência, explique a construção e a razão de usá-la. Quando ela voltar, relembre o necessário para a decisão atual e indique onde a explicação completa se encontra.

## Como apresentar o livro

Quem acaba de abrir a obra ainda precisa descobrir **o que vai construir, para quem e por que isso importa**. Dê essa orientação antes de pedir uma previsão. Em um livro sem projeto de software, apresente a tarefa que a pessoa aprenderá a realizar e quem depende do resultado.

1. Explique a finalidade do projeto em linguagem cotidiana. Se o nome do projeto sumir, ainda deve ser possível dizer para que ele serve.
2. Conte o episódio do ponto de vista de quem vive o problema. Diga o que cada pessoa fez, qual informação passou de uma para outra e por que a consequência importa. Confira a ligação entre as frases. Um leitor pode entender todas as palavras e ainda precisar adivinhar o que aconteceu.
3. Passe da situação à aprendizagem. Mostre a primeira versão que o estudante consegue imaginar e a mudança que exigirá uma escolha. Separe os pré-requisitos e as ferramentas numa seção de preparação.
4. **Construa o vocabulário no decorrer do livro.** Primeiro estabeleça a necessidade. Mostre o mecanismo no projeto. Quando o conceito ajudar a explicar o que aconteceu, nomeie-o com precisão e reutilize o termo. Um título pode anunciar a área de estudo sem exigir que o leitor já domine seus conceitos. Explicar várias definições na abertura também sobrecarrega quem ainda tenta entender o problema.

**Exemplo do [sumário de Reembolsos](../../books/csharp/reembolsos/pt-br/Sum%C3%A1rio.md).** Na redação anterior, “o financeiro importou o arquivo do turno” deixava duas dúvidas. O que havia no arquivo? Qual era a relação dele com o pedido pelo celular? A pergunta sobre o extrato dependia de uma informação ausente. Logo depois, “trocar uma dependência” antecipava um conceito sem apresentar as partes do sistema.

> Neste livro, vamos construir o **Reembolsos**, um sistema que ajuda uma empresa a calcular quanto deve devolver a cada funcionário pelas despesas de trabalho.
>
> Lia trabalha em uma das lojas da empresa. Certa manhã, ela precisou chegar mais cedo e pagou R$ 42,80 do próprio bolso por uma corrida de táxi. Como a empresa já havia aprovado essa despesa, Lia pediu o reembolso pelo celular.
>
> No fim do dia, a loja enviou à equipe financeira a lista de despesas dos funcionários. A corrida de Lia também estava na lista. Se o sistema contar o pedido feito pelo celular e a despesa da lista como duas corridas, vai indicar que Lia tem R$ 85,60 a receber. A empresa deve a ela apenas R$ 42,80.
>
> Vamos começar com um caso mais simples. Se Lia tocar duas vezes no botão “Pedir reembolso”, o sistema deve registrar a corrida uma única vez. Depois, quando acrescentarmos a opção de receber a lista da loja, você vai aprender a organizar o código para aproveitar essa mesma regra.

**Como construir o vocabulário.** Deixe que o leitor encontre a mesma ideia em diferentes momentos, com o grau de precisão que o projeto já permite.

| Momento | O que o leitor já viu | Como avançar |
| --- | --- | --- |
| Apresentação | A loja envia uma lista com as despesas do dia | Explique por que a corrida do celular aparece de novo e quanto seria contado em dobro |
| Capítulos 2 e 3 | A regra de reembolso e as partes do programa que a utilizam | Mostre por que um projeto precisa conhecer tipos de outro para compilar. Chame essa relação de dependência e investigue a direção dela |
| Capítulo 5 | A lista de despesas e a regra para tratar um pedido | Mostre uma linha do arquivo. Explique como o programa lê o número da despesa e o encaminha à regra existente. Dê nome a esse processo de importação |
| Capítulo 6 | A leitura de várias linhas | Mostre como iniciar a importação pelo terminal e distinguir o relatório que o funcionário lê do código de saída que o agendador recebe |

**Ao revisar**, esconda o título, a lista de capítulos e as explicações posteriores. Um leitor recém-chegado consegue explicar a tarefa da empresa, reconhecer por que a corrida aparece duas vezes e dizer o que vai aprender a construir? Se faltar uma premissa, reponha-a. Se a resposta exigir uma aula sobre uma tecnologia futura, adie o termo e mantenha o problema.

## 1. Conceitos abstratos

Apresente o objetivo, a dificuldade que a solução direta criaria, a mudança e seu efeito. Dê um nome ao princípio quando já houver um exemplo ao qual associá-lo.

**Exemplo do [capítulo 3](../../books/csharp/reembolsos/pt-br/03%20-%20A%20seta%20que%20volta.md).** Uma frase como “a aplicação depende de uma abstração” deixa em aberto o que o estudante precisaria mudar no projeto.

> Queremos poder trocar a forma de armazenar as despesas sem alterar a regra de reembolso. Se a classe `Solicitar` usasse diretamente a classe `Memoria`, o projeto `Aplicacao` precisaria de uma referência a `Infra`, onde `Memoria` foi declarada.
>
> Vamos definir em `Aplicacao` a interface `IRegistro`. Ela permite que a aplicação consulte uma despesa e tente gravar um lançamento. Para implementar essa interface, `Infra` passa a referenciar `Aplicacao`.
>
> Durante a execução, a chamada `registro.Obter(codigo)` ainda pode executar o método de `Memoria`. O que mudou foi a direção da referência entre os projetos. Esse é um exemplo do princípio da inversão de dependência.

**Ao revisar**, peça que a pessoa desenhe uma seta com o sentido de “chama” e outra com o de “referencia”. Se as duas parecerem contraditórias, explique como a API escolhe a implementação ao iniciar.

## 2. Abertura de capítulo

Aqui você já pode recorrer ao que o leitor construiu. Dê um título que anuncie a matéria. Retome uma conquista, mostre uma limitação específica e explique o que o estudante aprenderá a decidir. No primeiro capítulo, parta de algo que o público já conhece. Uma situação concreta cabe em poucas frases, mesmo sem diálogo ou personagem.

**Exemplo do [capítulo 4](../../books/csharp/reembolsos/pt-br/04%20-%20Lia%20consegue%20pedir%20a%20despesa%20de%20Rui.md) com um título possível.**

> **Controle de acesso aos reembolsos**
>
> No capítulo anterior, implementamos a consulta de uma despesa e o registro do reembolso. Já conseguimos impedir que o mesmo pagamento seja registrado duas vezes. Ainda assim, Lia consegue solicitar o reembolso da despesa 42, que pertence a Rui.
>
> A autenticação verifica a identidade de quem faz o pedido. A autorização determina se essa pessoa pode realizar a operação solicitada. Mesmo depois de identificar Lia, precisamos verificar se a despesa pertence a ela.
>
> Neste capítulo, vamos simular a identidade no laboratório e implementar a regra de autorização. Vamos decidir onde verificar o titular para que a regra também proteja pedidos que cheguem por outro caminho.

**Ao revisar**, leia apenas a abertura. É possível dizer o que o sistema já faz, qual pedido ele aceita indevidamente e o que será implementado? Confira se o texto distingue simulação de autenticação real.

## 3. Explicação de código

Primeiro explique por partes. Depois acompanhe uma execução da mesma versão com dados concretos. Em trechos longos, alterne blocos e explicação. Mantenha instruções completas de montagem no livro, distinguindo código executável, recortes e alternativas.

**Exemplo do [capítulo 5](../../books/csharp/reembolsos/pt-br/05%20-%20Uma%20linha%20tenta%20mudar%20o%20pre%C3%A7o.md).** Este é um recorte de `Importar.Executar` para comentar depois da implementação.

```csharp
var codigo = Ler(texto);
var resultado = codigo is int id
    ? solicitar.Executar(id, operador).Situacao
    : (Situacao?)null;
yield return new Retorno(numero, codigo, resultado);
```

> O método recebe um leitor de texto e o nome do operador. Seu retorno, `IEnumerable<Retorno>`, representa uma sequência de resultados. A chamada a `Executar` cria essa sequência. A leitura do arquivo começa quando o consumidor pede o primeiro elemento.
>
> A cada linha, `Ler` devolve um código inteiro ou `null`. A expressão `codigo is int id` verifica se existe um inteiro e, nesse caso, dá a ele o nome `id`. Só então chamamos `solicitar.Executar`. Se o formato for inválido, o resultado recebe o valor `null`.
>
> A instrução `yield return` entrega o resultado da linha e suspende a execução do método. Ao pedir o próximo elemento, o consumidor permite que o laço avance.

Com Lia e um registro de pagamentos vazio, siga estas três linhas.

| Entrada | Código devolvido | Resultado do caso de uso | Efeito |
| --- | --- | --- | --- |
| `{"despesa":41}` | 41 | `Registrado` | Registra o reembolso da despesa 41 |
| `{"despesa":41,"centavos":1}` | `null` | `null` | O campo extra invalida a linha antes da chamada |
| `{"despesa":43}` | 43 | `Registrado` | A leitura prossegue e registra a despesa 43 |

**Ao revisar**, interrompa o consumo após o primeiro resultado. O texto deve permitir prever que a linha da despesa 43 ainda está por ler. Confira os valores de retorno separadamente dos rótulos que um programa possa imprimir depois.

## 4. Decisões de arquitetura

Compare soluções implementáveis para a mesma necessidade. Mostre como cada uma funciona e submeta ambas à mesma mudança. Explique o benefício, o custo aceito e em que situação seria razoável rever a escolha.

**Exemplo do [capítulo 10](../../books/csharp/reembolsos/pt-br/10%20-%20Quanto%20Lia%20tem%20a%20receber.md).** A API devolve o extrato do funcionário. Um objeto de transferência de dados (DTO) próprio da API permitiria decidir separadamente os nomes dos campos enviados ao cliente.

| Alternativa | Implementação ilustrativa | Manutenção |
| --- | --- | --- |
| Devolver o resultado da consulta | `Results.Ok(extrato.Listar(pessoa))` | Um único formato para a consulta e a resposta |
| Criar um DTO da API | Converter cada item com `new ReembolsoResponse(item.Codigo, item.Centavos, item.Canal)` | A API define os campos e mantém a conversão |

> Suponha que a equipe renomeie `Centavos` para `ValorEmCentavos` em `LinhaExtrato`. Com a configuração de JSON da aula, o campo da resposta direta muda de `"centavos": 4280` para `"valorEmCentavos": 4280`. O aplicativo que procura `centavos` perde o valor.
>
> Se o DTO da API conservar a propriedade `Centavos`, podemos ler o valor de `item.ValorEmCentavos` ao criar a resposta. O aplicativo continua recebendo `centavos`.
>
> No nosso exemplo, a mesma equipe pode atualizar a tela e a API juntas. Vamos reutilizar `LinhaExtrato` e poupar a manutenção de duas estruturas iguais. Se outro consumidor precisar atualizar o aplicativo em um calendário próprio, teremos um motivo concreto para separar os formatos.

**Ao revisar**, procure uma consequência observável para o cliente e uma condição que mude a recomendação. A tabela organiza a comparação. O exemplo revela por que a diferença importa.

## 5. Diagnóstico e recuperação

Ensine a provocar uma falha controlada e a investigar o sintoma que apareceria fora do teste. Mostre o estado antes e depois. Explique o que cada verificação permite concluir, inclusive quando a causa ainda é incerta.

**Exemplo do [capítulo 9](../../books/csharp/reembolsos/pt-br/09%20-%20O%20lote%20parou%20na%20segunda%20linha.md).**

> O programa encerrou a importação com o código 5, que indica uma falha de armazenamento. O arquivo trazia, nessa ordem, as despesas 43, 41 e 999. Antes de reenviar o arquivo, precisamos saber se alguma linha foi confirmada.
>
> No banco temporário de teste, configuramos um gatilho, uma instrução que o SQLite executa quando ocorre um evento. Ele interrompe a inserção da auditoria da despesa 41. Assim conseguimos observar o que acontece quando o programa já tentou gravar o pagamento e ainda precisa confirmar a transação.

| Hipótese | Como verificar | Resultado explicado |
| --- | --- | --- |
| A falha desfez o arquivo inteiro | Consultar o pagamento da 43 em outra conexão | A 43 continua paga. A transação dessa linha já terminou |
| O pagamento da 41 ficou sem auditoria | Consultar a 41 após a falha | A despesa continua em aberto. A transação foi encerrada sem confirmação |
| O programa examinou a 999 e a recusou | Conferir a interrupção no laço e o relatório | O erro encerrou o processamento antes da terceira linha. A ausência no relatório, sozinha, seria insuficiente |

> Corrigida a causa, retome pela 41 e inclua a linha da 999. Confira o relatório e os pagamentos. Se a posição se perdeu, a chave única impede um segundo lançamento interno para a 43. Um serviço externo de pagamentos precisaria de garantias próprias.

**Ao revisar**, confira se o teste reproduz a falha prevista, se a primeira linha serve de controle e se o leitor consegue escolher por onde retomar. A [validação do projeto](../validacao.md) deve identificar as recuperações efetivamente executadas.

## 6. Exercícios e desafios

Diminua a ajuda conforme o estudante ganha autonomia ao longo do livro. Uma ferramenta inédita pode exigir novo apoio. Distribua as modalidades de acordo com o que o leitor já consegue fazer. Deixe as pistas opcionais e a resolução comentada depois da tentativa.

**Três maneiras de trabalhar a segunda via do [capítulo 11](../../books/csharp/reembolsos/pt-br/11%20-%20A%20segunda%20via.md).** Escolha a adequada à etapa ou mude a situação entre as atividades para que a resposta anterior ainda deixe uma decisão a tomar.

1. **Exercício guiado.** Entregue o teste até a segunda leitura do comprovante. Peça ao estudante que compare os textos, procure a despesa 41 e confira o extrato de Lia. Explique o papel de cada verificação depois da tentativa.
2. **Exercício com requisitos.** Solicite uma prova de que Lia consegue baixar duas cópias idênticas do comprovante da 41 e continua com um único lançamento. Peça que o estudante escolha as verificações. Se precisar, ofereça primeiro uma pista sobre consultar o extrato e depois outra sobre `Assert.Single`.
3. **Desafio profissional.** Apresente uma revisão de código em que a única verificação é `Assert.Equal(primeira, segunda)`. O financeiro quer evidência de que a emissão preserva os pagamentos. Pergunte se o teste basta. Peça uma implementação defeituosa que passaria nele, uma prova mais forte e uma justificativa.

**Exemplo de resolução comentada.** Dois textos iguais poderiam ser dois comprovantes da despesa errada. Procure o código 41 no documento. Mesmo com o documento correto, compare os lançamentos antes e depois dos downloads em um cenário isolado. Se já havia um pagamento, o extrato final deve preservar o código 41 e os 4.280 centavos. Contar um único registro deixaria passar uma troca de valor. Essa comparação demonstra o estado final. Para afirmar que nenhuma escrita foi tentada, seria preciso observar também as chamadas de gravação.

**Ao revisar**, cubra a solução. O enunciado permite saber quando o trabalho está correto? Na resposta, aceite alternativas que demonstrem a mesma propriedade. Explique por que uma solução plausível ainda falharia.

## 7. Analogias

Use a menor comparação que resolva a dificuldade. Se um exemplo do próprio projeto já permite prever o resultado, siga com ele. Uma comparação breve pode esclarecer uma ideia nova. Quando várias operações precisam ser entendidas em conjunto, desenvolva a analogia, mostre estados intermediários e volte ao projeto.

**Exemplo do [capítulo 8](../../books/csharp/reembolsos/pt-br/08%20-%20Quem%20carimbou%20a%20ficha.md).** Para explicar a atomicidade, comece pelo compromisso assumido pelo sistema.

> Cada novo pagamento precisa de um registro de auditoria. Vamos gravar os dois na mesma transação. Assim, as duas alterações são confirmadas juntas ou ambas são desfeitas. Essa propriedade se chama atomicidade.

Se ainda for difícil entender como uma instrução pode ter sido executada e seu efeito depois desaparecer, desenvolva o exemplo de uma transferência de R$ 100 entre contas no mesmo banco de dados.

| Momento | Ana | Carlos |
| --- | ---: | ---: |
| Antes da operação | R$ 500 | R$ 200 |
| Após o débito, dentro da transação em curso | R$ 400 | R$ 200 |
| Se o crédito falhar e a transação for desfeita | R$ 500 | R$ 200 |
| Se o crédito funcionar e a transação for confirmada | R$ 400 | R$ 300 |

As duas últimas linhas representam desfechos alternativos. Em Reembolsos, o primeiro passo grava o pagamento e o segundo grava a auditoria. Se o segundo falhar, sair da transação sem `Commit` desfaz o primeiro. A comparação cobre operações da mesma transação. Uma transferência entre serviços independentes exige outra análise.

**Ao revisar**, remova a analogia por um instante. A explicação técnica ainda deve identificar a garantia e seus limites. Use [Mermaid](../didatica.md#diagramas-em-mermaid) se os caminhos possíveis forem mais fáceis de seguir em um desenho.

## 8. Encerramento e transição

Feche a questão da abertura. Recapitule a capacidade adquirida e cite a evidência que a sustenta. Quando o próximo capítulo resolver uma limitação observável, dê ao leitor a oportunidade de descobri-la. Mostre um diagrama se a mudança de relações ajudar a entender o próximo passo. Escolha os recursos conforme o assunto.

**Exemplo entre os capítulos [6](../../books/csharp/reembolsos/pt-br/06%20-%20O%20arquivo%20das%20seis.md) e [7](../../books/csharp/reembolsos/pt-br/07%20-%20Uma%20chave%20compartilhada.md).**

> Aprendemos a processar solicitações pelo terminal usando a mesma regra de reembolso que a API utiliza. Na importação do arquivo `turno A.jsonl`, a primeira linha registrou a despesa 41. A segunda tentativa, no mesmo arquivo, apareceu como `Repetido`.
>
> O que você espera encontrar na primeira linha se executar o programa outra vez com o mesmo arquivo? Compare os dois relatórios.

| Linha do arquivo | Primeira execução | Segunda execução |
| --- | --- | --- |
| 1 · despesa 41 | `Registrado` | `Registrado` |
| 2 · despesa 41 | `Repetido` | `Repetido` |
| 5 · despesa 43 | `Registrado` | `Registrado` |

> Cada execução cria um dicionário vazio. A segunda linha encontra o pagamento que a primeira acabou de registrar. Quando o programa termina, ele perde esse histórico.
>
> No próximo capítulo, vamos guardar os pagamentos em um arquivo SQLite compartilhado com a API. Para verificar a mudança, repetiremos a importação. Dessa vez, esperamos encontrar `Repetido` já na primeira linha da segunda execução.

**Ao revisar**, confira a previsão na etapa seguinte. Para esta amostra, o programa devolve o código 3 em ambos os capítulos porque o arquivo também contém recusas. É o resultado por linha que distingue as implementações. Se desenhar o antes e o depois, represente cada processo com sua própria instância e mostre qual armazenamento é compartilhado. No último capítulo, feche com uma aplicação independente do que o leitor aprendeu e com os limites da solução.

## Como revisar

1. **Localize a passagem.** Leia a partir da última etapa que o estudante conseguiu realizar. Identifique qual decisão ou previsão ele precisa fazer e qual orientação se aplica à passagem. Use [contraprovas de outras obras](exemplos.md) para variar o contexto.
2. **Encontre o primeiro salto.** Marque o termo, a mudança de estado ou a premissa que o autor usou antes de ensinar. Registre uma interpretação plausível e a evidência que a distingue da conclusão esperada.
3. **Faça a menor correção suficiente.** Preserve explicações que já funcionam. Pode bastar nomear quem chama quem, mostrar uma entrada intermediária ou explicar um resultado. Refaça a leitura sem recorrer ao projeto privado para preencher lacunas.
4. **Separe as evidências.** Registre o que foi lido, executado ou observado por outra pessoa. Uma suíte verde comprova o comportamento coberto pelos testes. A clareza depende de a passagem ensinar como chegar à conclusão. Para uma revisão por obra, guarde também o que ficou pendente.

### Exemplo de parecer

**Local e dificuldade.** Capítulo 5, após `Importar.Executar`. “O arquivo é processado quando chamamos o método” levaria a esperar pagamentos antes de percorrer os resultados.

**Correção e prova.** Explique a primeira solicitação de um elemento. Em um registro vazio, obtenha a sequência e confira que a 41 continua em aberto. Consuma apenas a primeira linha válida. A 41 deve estar paga e a 43 deve continuar em aberto. Percorra o restante e confira a 43. Se o parecer se baseou apenas na leitura, identifique essa sequência como teste proposto.

Uma passagem que permite uma conclusão errada ou impede a montagem requer correção. Quando o comportamento está certo, mas falta a ligação entre causa e efeito, explicite essa ligação. Registre opções de estilo separadamente. Evite exigir todos os formatos em todas as seções.
