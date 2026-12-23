# (6/34) Tarifa · TDD e refatoração em C#

Partimos do acervo local `0bceac3`. Seis revisores técnicos divididos em duas fases examinaram o [projeto](../../books/csharp/tarifa/project/README.md), com atenção ao cálculo, ao bilhete HTTP e às ferramentas da bancada. A coordenação cuidou das alterações e provas com Docker. Depois alinhamos o [livro em português](../../books/csharp/tarifa/pt-br/Sumário.md) e organizamos a reconstrução dos 12 capítulos.

## O que as provas distinguiam

- **O exercício desfazia outra correção.** A primeira revisão identificou que restaurar o medidor de `12f` em `12p` retirava a guarda de um dia. Com esse arquivo, a prova `EdgeTests.DuracaoSemDataCabeEmUmDia` falhou por ausência de exceção. Com o medidor de `12p` passou. O exercício agora guarda a versão corrente, repõe essa mesma cópia e verifica a classe de fronteiras antes de experimentar o teto sobre o total.
- **O futuro menor que um minuto.** A segunda revisão propôs truncar os minutos antes de testar se o intervalo era negativo. Em cópia, `dotnet test --project tests/Checks --minimum-expected-tests 68` aprovou todos os casos anteriores apesar da perda de precisão. A entrada um tick depois das 15h UTC agora exige 400 e o tipo de problema HTTP. Em `scripts/exercicios.sh`, os três controles de janela passam com a alteração, mas `PreservaOTick` acusa o 200 inesperado. Com a guarda restaurada, os 17 casos da classe passam. Os três revisores da segunda fase reconferiram a mudança.
- **O cliente aceitava outros contratos.** Um servidor local controlado devolveu 201 com o recibo correto ou 400 com JSON comum. O roteiro antigo aprovou ambos. A nova prova exige 200 nas saídas válidas e confere o formato da resposta de erro. Ela recusa também a impressão de R$ 28,00 junto de 3.400 centavos e aceita o par correto com parâmetro de codificação no tipo do problema. A imagem Release passou em rede interna com `compose.rede.yaml`, com um nome e uma sub-rede reservados para o laboratório. Os comandos dos ensaios agora escolhem identificadores próprios.
- **Limites do cálculo.** Compilamos no SDK sem rede uma tabela independente que recorta cada data civil da guarita e escolhe o preço por faixas. Variamos o minuto de entrada nas 24 horas, a duração e um tick de cada lado das fronteiras válidas. Informamos a entrada em UTC+10 e a saída em UTC. As 36.000 comparações concordaram. Para as permanências de 36 horas com vale, obtivemos 2.800, 3.400, 3.650, 3.900, 4.150 e 4.400 centavos.

## Diagnóstico de leitura · `375b4f4d2e80`

Os identificadores de leitura são os doze primeiros dígitos do SHA-256 das páginas concatenadas em ordem de nome. Cada agente recebeu apenas o sumário e os capítulos em Markdown. As três transcrições automatizadas da primeira turma reproduziram os 26 arquivos ensinados, inclusive as permissões. Cada teste próprio foi executado no Docker sobre uma cópia. A ilustração de datas não acompanhou os textos isolados. Conferimos sua presença na edição.

- `tar_a1` hesitou sobre a retomada de `01g`. Compilou um verificador da cortesia, viu duas diferenças com a regra do capítulo 11 e nenhuma com a regra final. Explicitamos a versão que devolve zero e separamos a data fixa do teste da entrada recente na consulta manual.
- `tar_a2` distinguiu a falta de `Quote` do defeito de divisão inteira. Comparou a cobrança em `DateTimeOffset.MaxValue` e observou que uma alteração apresentada como refatoração mudava também o comportamento fora das datas comerciais. A regra do vale errou em 3.200 centavos antes de aplicar o novo desconto a valores maiores que o limite. A versão final devolveu 2.800.
- `tar_a3` perguntou como distinguir uma falha de asserção da falta de testes. Corrigiu uma previsão própria sobre o horário de entrada. Entre 23h e 00h40 verificou o preço antigo de R$ 15,00 e a recuperação de R$ 13,00 com a linha correspondente no recibo.

Explicamos os códigos de saída, a preparação do protótipo e as trocas que devem ser compiladas juntas no capítulo 11. No capítulo 9, uma consulta com o serviço parado confirmou o falso sucesso do encadeamento com `jq`. Com `set -o pipefail`, a falha de conexão voltou ao terminal.

### Por que apareceu uma etapa a mais

A primeira contagem do projeto deu 54 estados em vez dos 50 indicados nas instruções. Na revisão do capítulo 7, separamos a extração de `SplitDays` em `07e` da mudança de aritmética em `07f`. Os 27 casos comerciais passam nas duas etapas. Na cópia com um teste temporário para onze minutos até a última data, a primeira ainda lança `ArgumentOutOfRangeException`. A segunda calcula 600 centavos. O exemplo mostra que a classificação da mudança depende do comportamento que o contrato promete. Essa mudança levou a segunda turma a 55 etapas.

## Confirmação · `47be35e63813`

Os três novos agentes reproduziram os 26 arquivos da montagem, sem diferenças de bytes, nomes ou execução. Os roteiros editoriais, a licença, o guia da referência e o desenho-fonte ficam fora dos arquivos prometidos ao estudante.

- `tar_b1` retirou o espaço terminal de `L|ISENTO `. Só o caso de zero centavos falhou, na posição 8. Restaurado o arquivo, os cinco testes da impressora passaram. A dúvida foi qual pasta ficaria montada ao rodar o teste da data extrema.
- `tar_b2` perguntou quando acrescentar sessenta minutos à suíte. No desafio, encontrou três falhas e um acerto com a regra antiga, passou nos quatro com sua proposta e confirmou os sete exemplos de `VoucherTests` da referência transcrita. A prévia antecipava parte da solução.
- `tar_b3` distinguiu o nome exportado no terminal da configuração de cada projeto. Reproduziu a exceção no último dia e a recuperação. Verificou os valores de 1.599, 1.600 e 1.601 centavos e observou que o exemplo de última data ficava só na cópia. O roteiro de exercícios agora confere essa comparação inclusive com o medidor final.

Explicamos a seleção de pasta, a retomada e o encerramento de uma cópia. O exemplo de sessenta minutos entra no capítulo 4. A ordem de aplicação dos trechos do capítulo 5 começa pela duração negativa. No capítulo 9 cada um dos dois preços constantes é denunciado por uma das entradas. O desafio ficou disponível no fim do capítulo 11, antes da página com a solução. A nova marca `12n` separa a conferência de 47 casos após a renomeação dos 52 de `12f` com as provas adicionais.

## Decisão · `d8ec30cd832f`

Os três últimos alunos refizeram a transcrição com as páginas revistas. Nenhuma divergência nos 26 arquivos finais ou questão relevante em aberto. Conferimos o estado `04r` em uma cópia. A tentativa de extraí-lo de novo falhou por pasta existente e manteve o arquivo de controle. Duas consultas de configuração do Compose para cada pasta confirmaram os caminhos montados, perfis distintos e as portas configuradas 5540 e 5541, sem publicá-las.

A rotina `bash .github/validar-livro.sh tarifa` passou nas 54 etapas iniciais. Comparamos todos os arquivos dessas etapas nas extrações seguintes. Permaneceram iguais. Executamos em Docker também as etapas novas, `07e` e `12n`, e repetimos a conferência de `07f`. Cruzamos os resultados com o roteiro final. As **56 etapas** correspondem a 22 vermelhas pelos motivos esperados e 34 verdes. A última passou com 69 casos. Rodamos `scripts/exercicios.sh` e repetimos os trechos alterados. As provas locais usam dados fictícios e agentes. Não medem o desempenho de alunos humanos nem usam uma cancela física. Sem envio ao GitHub ou à Railway.
