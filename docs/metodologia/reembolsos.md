# Reembolsos · auditoria do projeto e do livro

19/12/2026 · Acervo `256f067` · Leitor `818e5e6` · [Projeto de referência](../../books/csharp/reembolsos/project/README.md) · [Sumário local](../../books/csharp/reembolsos/pt-br/Sum%C3%A1rio.md) · [Critérios de revisão](escrita.md#como-revisar)

**Diagnóstico na base anterior.** Manteria o projeto e a história da corrida. O leitor pode observar quanto custa mudar o formato de um recibo e por que uma segunda entrada precisa respeitar a mesma regra. Para a próxima etapa, recomendo corrigir o tratamento do caminho vazio no importador, fortalecer quatro provas e dar ao leitor mais oportunidades de formular uma decisão por conta própria.

**O que significa o resultado.** A aplicação desta revisão passou nas quatro provas adicionais. Para medir a capacidade dos 63 testes existentes, alterei uma regra de cada vez em cópias descartáveis. Cada versão incorreta também passou nos 63. As quatro falhas induzidas abaixo pertencem a essas cópias. O encerramento com o argumento vazio ocorreu no programa original.

[Projeto](#1-projeto-de-referência) · [Contraprovas](#quatro-defeitos-que-os-63-casos-aceitaram) · [Livro](#2-livro-e-percurso-do-estudante) · [Capítulos](#revisão-por-capítulo) · [Amostras](#três-amostras-de-revisão) · [Ordem de correção](#ordem-de-correção)

## 1. Projeto de referência

### Onde fica a decisão

Lia pode pedir o reembolso da despesa 41 pelo celular. Uma lista da loja pode trazer a mesma despesa. O cadastro fixa o valor em 4.280 centavos. Quantas vezes o sistema pode confirmar que acabou de registrar o pagamento?

1. A [API](../../books/csharp/reembolsos/project/src/Api/Program.cs) e a [entrada do lote](../../books/csharp/reembolsos/project/src/Lote/Entrada.cs) escolhem a identidade de laboratório e de onde veio o pedido. O adaptador de [importação](../../books/csharp/reembolsos/project/src/Importacao/Importar.cs) interpreta as linhas. Nenhuma linha escolhe o valor.
2. [Solicitar](../../books/csharp/reembolsos/project/src/Aplicacao/Solicitacoes/Solicitar.cs) verifica a titularidade antes de informar repetição. A [despesa](../../books/csharp/reembolsos/project/src/Dominio/Despesa.cs) autoriza uma transição no objeto que está em memória. Outra execução pode ter obtido outro objeto ainda em aberto.
3. [Registro](../../books/csharp/reembolsos/project/src/Infra/Registro.cs) usa a chave do pagamento para decidir qual das duas escritas venceu. Insere a auditoria na mesma transação. Quem perde a gravação deve informar repetição mesmo quando seu objeto aceitou o pedido.
4. A consulta de [extrato](../../books/csharp/reembolsos/project/src/Infra/Extrato.cs) conserva pagamentos de antes da auditoria. Para a segunda via, [Emitir](../../books/csharp/reembolsos/project/src/Aplicacao/Comprovantes/Emitir.cs) só chama o formatador se [a consulta](../../books/csharp/reembolsos/project/src/Infra/Pagamentos.cs) achar o lançamento daquele titular. Essa divisão permite mudar a frase do recibo sem tocar na regra de reembolso.

**Manter.** O exemplo de uma leitura que já envelheceu, o teste de reversão da transação e os dois programas realmente publicados em Release têm funções diferentes. O primeiro isola a disputa, o segundo verifica o que persistiu depois da falha e os executáveis revelam se as configurações apontam para o mesmo arquivo. O laboratório usa identidades simuladas e um cadastro fixo. Não há transferência bancária nem autenticação real.

### O que executei

Linux, Docker Engine 29.10.2, Compose 5.8.1, SDK 10.0.405, imagens de execução ASP.NET Core 10.0.16, Microsoft.Data.Sqlite 10.0.16 e xUnit v3 4.0.4. Em uma cópia limpa, usei o [roteiro do projeto](../../books/csharp/reembolsos/project/README.md#primeira-partida) com nome Compose exclusivo, porta local dinâmica e usuário 1000. Bash e Compose coordenaram os ensaios. SDK, banco, clientes, ferramentas de revisão e navegador rodaram em contêineres.

| Ensaio | Resultado observado | O que permite concluir |
| --- | --- | --- |
| `./m up`, restauração, `./m build -warnaserror`, `./m test --no-build --minimum-expected-tests 63` | 63 aprovados, 0 ignorados. Compilação com 0 erros e 0 avisos. O SDK avisou separadamente sobre verificação de workloads | A versão fixada recompõe a solução. Os pacotes foram restaurados nesta bancada |
| `./m dotnet new classlib --dry-run -o "meu recibo"`, `./m mapa` e `./m only` | Caminho com espaço preservado, seis verificações do mapa, três de `CanaisTests` e saída 8 para uma classe inexistente | A CLI livre funciona e o filtro vazio é identificável |
| API e lote sobre o arquivo de estudo | Na 41, sem identidade deu 401, Rui recebeu 403, Lia recebeu 200 e a repetição deu 409. O lote de Lia informou `Repetido, Repetido, Proibido, Invalida, Registrado`. Na segunda execução, a quinta linha passou a `Repetido`. Ambas terminaram com 3 | Compare as linhas. O código de saída sozinho não separa a primeira execução da segunda |
| Segunda via, recarga e retomada | 41 com R$ 42,80 por `Http` e 43 com R$ 8,70 por `Arquivo`. Rui recebeu 404 ao pedir o recibo da 43. Troquei “Despesa” por “Gasto” e desfiz a edição. O recibo mudou e voltou. A suíte e a parada seguida de nova subida preservaram o hash do banco | Os testes não alteraram aquele arquivo. Após a retomada, reli o extrato e os dois comprovantes. A sessão de Watch foi encerrada pela parada do contêiner |
| `./m wire` | O primeiro ensaio simultâneo ficou sem rede automática. Encerrei a bancada criada para esta prova e repeti em série. O cliente aguardou a API, conferiu os dois sentidos de chegada e encerrou com 0 | Os processos independentes concordam sobre os lançamentos no volume local. O ensaio ordena os pedidos. A simultaneidade é outra prova |

### Defeito reproduzido no original

**Prioridade alta para o contrato da CLI.** Em [Entrada.Rodar, linhas 13 a 43](../../books/csharp/reembolsos/project/src/Lote/Entrada.cs#L13-L43), a guarda conta os argumentos e confere o nome da pessoa. Se a variável que guarda o nome do arquivo está vazia, as aspas conservam um segundo argumento. `File.OpenText` rejeita a cadeia vazia com `ArgumentException`. A exceção escapa antes de criar o registro. Reproduzi na etapa 6 reconstruída e na versão final.

Com a bancada ligada, na raiz da cópia de estudo, compare as entradas. Use o serviço de desenvolvimento e desative a gravação de despejos de memória nesse processo de teste.

```bash
docker compose exec -T dev bash -c '
  ulimit -c 0
  dotnet run --project src/Lote -- lia
  echo "sem argumento $?"
  arquivo=""
  dotnet run --project src/Lote -- lia "$arquivo"
  echo "argumento vazio $?"
'
```

| Entrada observada | Resultado |
| --- | --- |
| Falta o caminho | Orientação e código 2 |
| Caminho `""` | Exceção sem tratamento. O shell da bancada registrou 134. Esse número descreve o ambiente do ensaio |
| Nome de arquivo inexistente | Mensagem de acesso e código 4 |
| Arquivo existente com zero linhas | Código 0, sem linhas de relatório |

**Como fechar.** Validar o nome vazio antes de abrir o arquivo. Recomendo tratá-lo como erro de uso, com código 2. Testar que a fábrica do registro nem foi chamada. Manter separados o caso de um caminho válido ausente e o de um arquivo vazio. Uma captura genérica de exceções ocultaria erros distintos. Repetir no capítulo 6, no executável final e em `./m lote`. Só o caminho realmente vazio foi medido. Uma política para nomes formados por espaços merece decisão explícita.

### Quatro defeitos que os 63 casos aceitaram

**Prioridade alta para as garantias de correção.** As mutações abaixo ficaram fora do repositório do projeto. Cada rodada começou com o código original. O controle anterior e o posterior passaram nos 63 casos e nos quatro adicionais. Repeti ainda `./m wire` com a troca isolada do operador por `lia`. O ensaio de Release aprovou a 42 de Rui com HTTP 200 e terminou com código 0, sem apontar a atribuição incorreta. Em cada uma das quatro versões incorretas, os 63 continuaram aprovados e só a pergunta correspondente falhou.

| Mudança deliberada | Por que os casos originais deixam passar | Evidência que distingue as versões |
| --- | --- | --- |
| Em `Solicitar`, respeitar o retorno falso de `TentarGravar` só no canal `Interno` | [A disputa das tarefas](../../books/csharp/reembolsos/project/tests/Checks/FalhaTests.cs#L58-L76) chama o adaptador diretamente. [Os dois canais](../../books/csharp/reembolsos/project/tests/Checks/CanaisTests.cs) entram no caso de uso em sequência. O segundo já encontra uma despesa paga | `GanhadorAssociado` segura as duas leituras em aberto antes de liberar a escrita. Na cópia errada, as duas respostas são `Registrado`. Exigir uma de cada tipo e conferir se o canal do único pagamento de 4.280 centavos é o da resposta vencedora |
| Em `Registro`, sempre carimbar `lia` | [O teste de auditoria](../../books/csharp/reembolsos/project/tests/Checks/AuditoriaTests.cs) confere Lia. Os demais podem observar um pagamento de Rui sem conferir seu operador | `TitularDiferente` registra a 42 de Rui por arquivo e repete por HTTP. Encontrou `lia:Arquivo` em vez de `rui:Arquivo`. A primeira origem deve permanecer |
| Em `Pagamentos`, manter os filtros mas devolver o menor valor pago ao titular | [Os exemplos de emissão](../../books/csharp/reembolsos/project/tests/Checks/EmitirTests.cs) trabalham com um único pagamento. A [prova de rede](../../books/csharp/reembolsos/project/scripts/rede.sh) pede o recibo da 43, justamente o menor dos dois | `DoisValores` paga 43 e 41 para Lia e pede 41, 43 e 41. O primeiro recibo dizia “Despesa 41 \| R$ 8,70”. Conferir código, valor e recusa para Rui. A prova adicional verifica a quantidade final. Na revisão, comparar também as linhas antes e depois |
| Em `Importar`, consumir toda a sequência antes de devolvê-la | [Os testes de importação](../../books/csharp/reembolsos/project/tests/Checks/ImportarTests.cs) chamam `ToArray` antes de conferir os resultados. A fotografia final é igual | `SoUmaLinha` mede antes da enumeração, depois de um avanço e ao final. Na versão incorreta a primeira consulta já encontrou a 41 paga |

**Repetição em Docker.** Na raiz do acervo com o histórico de `256f067` disponível, rode o comando a seguir. O [executor](provas/reembolsos/conferir.sh) monta a referência e as provas para leitura. O [roteiro interno](provas/reembolsos/contraprovas.sh) só altera fontes em uma pasta temporária do contêiner. [Perguntas.cs](provas/reembolsos/Perguntas.cs) traz os quatro testes. A barreira coordena duas leituras reais antes da tentativa de gravação, sem exigir uma ordem de chegada ou medir vazão.

```bash
bash docs/metodologia/provas/reembolsos/conferir.sh
```

Esta reprodução documenta a revisão auditada. Quando os testes passarem a integrar a suíte do livro, a condição de que os 63 aceitem os defeitos deve deixar de valer. Guarde esse resultado como histórico. Não enfraqueça a suíte para manter a demonstração funcionando.

### Um limite da transação

**Cenário adicional, com esquema modificado.** Provoquei duas falhas em um banco temporário, com efeitos diferentes.

- Com o gatilho `RAISE(ABORT, ...)` na 41, o lote 43, 41, 999 devolveu 5 e preservou a 43. Retirei o gatilho e repeti o arquivo inteiro. O relatório trouxe `Repetido`, `Registrado` e `Inexistente`, com saída 3.
- Com um gatilho `BEFORE INSERT` na auditoria da 42 que executava `RAISE(IGNORE)`, o lote de Rui informou `Registrado` e saída 0. A consulta por junção externa mostrou o pagamento sem operador. Retirei o gatilho e repeti. O lote retornou `Repetido` com saída 3 e o registro de auditoria continuou ausente.

O segundo gatilho não existe no projeto distribuído. Ele mostra o limite de [confirmar sem conferir o retorno da segunda instrução](../../books/csharp/reembolsos/project/src/Infra/Registro.cs#L38-L49). Para ensinar uma garantia mais forte, exigir uma linha de auditoria afetada antes do `Commit`, verificar a reversão e decidir como os dois programas comunicariam essa falha. O lote de hoje traduz especificamente `SqliteException`. Lançar outro tipo sem planejar a tradução mudaria o contrato de saída.

## 2. Livro e percurso do estudante

### A primeira leitura

Li primeiro as duas versões do sumário. A base `256f067` abre com a corrida e a importação do turno. Falta dizer ao leitor que a lista também contém a corrida. Alguém pode entender que a equipe apenas leu o pedido de Lia ou que o arquivo se refere a outras despesas. As três interpretações produzem previsões diferentes antes de a programação entrar na história.

O [sumário que já estava editado localmente](../../books/csharp/reembolsos/pt-br/Sum%C3%A1rio.md) resolve o problema. Apresenta o serviço que a empresa precisa, liga o celular à lista e permite calcular R$ 85,60 contra R$ 42,80. O próximo passo passa a ser uma tarefa pequena e observável, tocar duas vezes no botão. **Conservaria essa abertura.** Ao apresentar o arquivo no capítulo 6, vale retomar a pergunta da primeira página.

Continuam três pontos editoriais.

- **Quem está usando o sistema?** No capítulo 6, Paulo, do financeiro, importa uma lista da loja com o nome `lia`. O capítulo 4 acaba de explicar que só o titular pode agir. Neste piloto, Paulo conduz o ensaio representando Lia. A empresa não concedeu uma autorização geral ao financeiro. A linha da 42 serve para mostrar a diferença. Dizer isso antes do primeiro comando evita ensinar por acidente que uma lista mista recebe uma identidade coletiva.
- **Como retomar?** O sumário menciona o extrator de `project/`. Essa pasta é privada. Quem segue as aulas consegue construir todos os arquivos, mas não tem uma retomada pública pronta. O Python da imagem do capítulo 1 também é justificado pela reconstrução privada. Recomendo uma retomada ao fim do 6 e outra ao fim do 10 com as pastas montadas do texto, sem banco, perfil ou artefatos. Informar o que o estudante precisa executar para criar os dados de cada exercício.
- **Quem assina?** A ficha e o primeiro título coincidem. Falta `- **Autora:** Tucanuvem` no sumário da obra própria. O idioma é `pt-br`. Encontrei a capa e nenhum anexo de código na edição. A atribuição das leituras técnicas está junto às decisões. Preservar a capa e as referências. Não fiz nova apuração independente da cadeia de direitos.

### Ensaios em ordem de leitura

1. Parti do texto da edição com a nova abertura local. Em uma bancada que só recebeu o roteiro de leitura e os arquivos da edição, apliquei em ordem os marcadores **Arquivo**, **Em …, substitua** e **Por**. A montagem começou com 12 arquivos e terminou com 47. Depois comparei os arquivos finais com a referência, byte a byte. A sintaxe dos 27 blocos de terminal marcados foi conferida em Bash. Nenhum bloco livre do livro foi executado como roteiro no computador.
2. Na cópia do acervo rodei `bash .github/validar-livro.sh reembolsos`. O [extrator oficial](../../books/csharp/reembolsos/project/scripts/etapas.py) e o [validador](../../books/csharp/reembolsos/project/scripts/validar.sh) conferiram a referência e as contagens. O roteiro exige que a alteração de cada capítulo seja percebida pelo teste previsto e com o sinal previsto. A prova de rede de Release é separada desse comando.
3. Extraí o fim do 7 em outra cópia. O diretório coincidiu com o que montei só com o livro. Uma segunda extração foi recusada com saída 1 e preservou os arquivos. Os três casos de canais passaram sobre o material extraído.
4. Executei os programas montados nas etapas 6, 7, 8, 10 e 12. Mantive o mesmo banco entre 7 e 12. Em seguida repeti a aula 12 com outro banco vazio, sem descartar o primeiro.

| Quando | Linha 1, despesa 41 | Linha 5, despesa 43 | O que mudou |
| --- | --- | --- | --- |
| 6, primeiro processo | Registrado | Registrado | Começa sem lançamentos |
| 6, segundo processo | Registrado | Registrado | O segundo dicionário não conhece o primeiro |
| 7, arquivo de banco novo | Registrado | Registrado | Os dois pagamentos sobreviverão ao encerramento do processo |
| 7, outra execução | Repetido | Repetido | A chave já existe |
| 8, mesma base | Repetido | Repetido | A tabela de auditoria existe, mas esses dois pagamentos são anteriores a ela |
| 12, banco novo após o POST da 41 | Repetido | Registrado | O celular chegou antes na 41 e o arquivo chegou antes na 43 |

Em todas essas execuções o lote saiu com 3. A segunda linha repete a 41, a terceira tenta a 42 de Rui e a quarta não fornece o código. No 10 e no 12, o extrato herdado trouxe 41 e 43 com `canal: null` e total de 5.150 centavos. Seria incorreto atribuir a origem `Arquivo` apenas porque sabemos como montamos o ensaio. O programa não recebeu essa informação no 7.

### Quando o terminal fica em branco

**Prioridade alta de didática no capítulo 12, linhas 172 a 211.** O texto orienta escolher outro projeto para repetir do zero, mas deixa implícito que as previsões seguintes dependem disso. Há ainda uma segunda causa de confusão. No banco herdado, o POST da 41 já encontra o pagamento. Na chamada `curl -fsS … | jq .`, observei 409, saída 22 do curl, 0 do jq e 0 para a cadeia no Bash sem `pipefail`. A mensagem de erro apareceu no fluxo de diagnóstico. Não houve documento JSON para exibir.

Sugestão para a aula, com a API já iniciada. Primeiro diga qual resultado esperamos em cada banco. Em seguida use o terminal **dev** para observar o status e ler o corpo apropriado. O subshell mantém as opções do Bash restritas ao exercício. O arquivo temporário separa o corpo do código HTTP. A consulta posterior ao 409 usa o extrato porque o conflito por si só não mostra o valor pago. `pipefail` propaga uma falha do primeiro programa mesmo se o segundo terminar com sucesso. `jq -e` devolve um código diferente de zero se a condição for falsa.

```bash
(
  set -eo pipefail
  base=http://localhost:5570
  corpo=$(mktemp)
  trap 'rm -f -- "$corpo"' EXIT
  status=$(curl -sS -o "$corpo" -w '%{http_code}' -X POST \
      -H 'X-Operador: lia' "$base/despesas/41/reembolsos")
  echo "HTTP $status"
  case "$status" in
    200) jq -e '.codigo == 41 and .centavos == 4280' "$corpo" ;;
    409) curl -fsS -H 'X-Operador: lia' "$base/meus-reembolsos" |
           jq -e '[.[] | select(.codigo == 41)] | length == 1 and .[0].centavos == 4280' ;;
    *) echo "Resposta inesperada" >&2; exit 1 ;;
  esac
)
```

Testei esse bloco na etapa 12. Obtive `HTTP 200` e `true`, depois `HTTP 409` e `true`. Em uma base descartável, simulei também a ausência da auditoria anterior ao capítulo 8. A consulta continuou confirmando o pagamento. Em um projeto novo, a primeira execução confirma a 41. Use essa própria chamada como a etapa do celular. Repeti-la muda o que se deve esperar do próximo POST. Este ensaio substitui a primeira chamada daquela atividade.

### Revisão por capítulo

A coluna de casos traz o total acumulado observado na versão de cada aula. Os 13 estados passaram e os 13 defeitos previstos foram detectados. As propostas de atividade são recomendações para a revisão. A coluna do defeito descreve o que o validador já provocou.

| Aula e casos | Defeito detectado | Passagem a preservar, dificuldade e menor mudança que ensina o porquê |
| --- | --- | --- |
| [01 · Dois pedidos](../../books/csharp/reembolsos/pt-br/01%20-%20Dois%20pedidos%20para%20a%20mesma%20corrida.md) · 4 | Sucesso na segunda chamada | O sinal cai no elevador e a dúvida de Lia é concreta. Antes de introduzir SDK e plataforma de testes, desenhar duas tentativas sobre a mesma 41. Na linha 173, explicar que `TryAdd` decide a inclusão de uma chave. Pedir uma leitura depois de reiniciar o processo e separar esse efeito do filtro vazio |
| [02 · Onde mora a decisão](../../books/csharp/reembolsos/pt-br/02%20-%20Onde%20mora%20a%20decis%C3%A3o.md) · 11 | Marca removida da entidade | Preservar a explicação da regra sem HTTP. Na linha 191, desenhar lado a lado uma instância usada duas vezes e duas instâncias que nasceram abertas. A mesma frase “uma vez” protege coisas diferentes. Pedir a previsão antes de mexer em `Reembolsada` |
| [03 · A seta](../../books/csharp/reembolsos/pt-br/03%20-%20A%20seta%20que%20volta.md) · 15 | Resultado da gravação invertido | Entre as linhas 9 e 224 aparecem caso de uso, porta, adaptador, escopo e composição. Partir da pergunta que `Solicitar` precisa fazer. Mostrar quem declara a interface, quem a implementa e quem escolhe a implementação. Só então nomear cada papel. Separar a seta da chamada e a referência do projeto |
| [04 · Titular](../../books/csharp/reembolsos/pt-br/04%20-%20Lia%20consegue%20pedir%20a%20despesa%20de%20Rui.md) · 20 | Comparação do titular removida | Preservar a escolha explícita sobre revelar existência. Na linha 16, condicionar a privacidade à identidade simulada que permanece fixa. Repetir o mesmo pedido de Rui antes e depois do pagamento de Lia e explicar por que a resposta permanece 403 |
| [05 · Linha inválida](../../books/csharp/reembolsos/pt-br/05%20-%20Uma%20linha%20tenta%20mudar%20o%20pre%C3%A7o.md) · 30 | Propriedade duplicada aceita | A rejeição de um preço enviado é motivada pela expectativa da filial. Explicar `DTO` pela vida curta do objeto. Na linha 120, demonstrar o momento da gravação por três leituras. Materializar logo no teste esconde essa diferença |
| [06 · Arquivo das seis](../../books/csharp/reembolsos/pt-br/06%20-%20O%20arquivo%20das%20seis.md) · 35 | Códigos 0 e 3 invertidos | Antes da linha 178, separar Paulo, a identidade do exercício e a pessoa dona da 42. Fazer o estudante localizar a primeira divergência entre relatório e efeito. Incluir o caminho vazio na tabela de entradas e levar o teste ao executável |
| [07 · Chave compartilhada](../../books/csharp/reembolsos/pt-br/07%20-%20Uma%20chave%20compartilhada.md) · 38 | Zero linhas aceito como sucesso | A linha 301 diferencia a contagem de pagamentos da resposta. Mostrar o mesmo arquivo rodando duas vezes, como no 6. A linha 196 pode sugerir uma instância compartilhada entre processos. Cada programa cria seu próprio `Banco` e ambos apontam para o mesmo arquivo |
| [08 · Auditoria](../../books/csharp/reembolsos/pt-br/08%20-%20Quem%20carimbou%20a%20ficha.md) · 40 | Segunda instrução omitida | Excelente distinção entre esquecer uma instrução e falhar ao executá-la. Na linha 261, preservar um pagamento do 7 e criar outro com Rui. Conferir operador, origem e instante antes e depois de repetir. Distinguir o que a tabela registra de uma auditoria de todas as tentativas |
| [09 · Falha na segunda linha](../../books/csharp/reembolsos/pt-br/09%20-%20O%20lote%20parou%20na%20segunda%20linha.md) · 43 | Falha de armazenamento mapeada para recusa | Na linha 9 a resposta vem quase junto da pergunta. Deixar o aluno preencher o estado de 43, 41 e 999. Repetir depois do conserto. Comparar a prova direta no adaptador com a resposta do caso de uso sob duas leituras abertas |
| [10 · Extrato](../../books/csharp/reembolsos/pt-br/10%20-%20Quanto%20Lia%20tem%20a%20receber.md) · 46 | Junção interna oculta um pagamento antigo | A justificativa da leitura direta e de seu custo é boa. Na linha 121, o desenho linear pode sugerir que a entidade solicita a persistência. Mostrar o retorno a `Solicitar` antes da escrita. Fazer o leitor produzir um extrato misto com uma origem desconhecida |
| [11 · Segunda via](../../books/csharp/reembolsos/pt-br/11%20-%20A%20segunda%20via.md) · 51 | O filtro recebe o titular e o ignora | Preservar a diferença entre aceitar o parâmetro e usá-lo. Na linha 228, pedir três leituras alternadas com dois valores pagos pela mesma pessoa. Comparar o extrato completo antes e depois, além da quantidade. A comparação verifica o estado final. Para demonstrar a ausência de tentativas de escrita seria preciso observá-las diretamente |
| [12 · Custo da mudança](../../books/csharp/reembolsos/pt-br/12%20-%20Quanto%20custa%20mudar%20um%20recibo.md) · 61 | Referência indevida declarada | Manter a previsão dos dois arquivos de produção e o contraste entre XML e dependências compiladas. O texto também compara fatias verticais, abre dois terminais e ensina recarga. Separar essas atividades por resultado. Na primeira, conservar a mesma mudança nas duas alternativas. Na segunda, explicitar o estado inicial e interpretar 409 |
| [13 · Fechamento](../../books/csharp/reembolsos/pt-br/13%20-%20O%20fechamento%20do%20turno.md) · 63 | Emissor anterior ligado ao servidor | A pergunta sobre parcelas transfere o raciocínio para outra regra. Apresentá-la antes da resolução, com pista opcional. Em `rede.sh`, exigir a lista de tuplas de Lia, a ausência da 42 e os dois comprovantes. A soma sozinha aceitaria a troca de dois valores. A prontidão atual só identifica o servidor |

### Três amostras de revisão

Estas passagens são propostas para a próxima etapa. Veja a revisão posterior no fim deste documento.

#### 3 · Quem sabe onde guardar o pagamento?

> Paulo já sabe o que pedir. “Procure a despesa 41. Se ainda estiver em aberto, tente guardar o lançamento.” Agora cubra com a mão o código do dicionário. Que duas perguntas ainda precisam de resposta?
>
> A primeira é “qual é a situação da 41?”. A segunda é “consegui guardar o lançamento?”. Vamos escrever essas duas perguntas no projeto que toma a decisão. Elas viram os métodos `Obter` e `TentarGravar` de `IRegistro`.
>
> Quando a aplicação roda, `Solicitar` chama `Obter` e quem atende é `Memoria`. Abra agora o arquivo de projeto de `Aplicacao`. Como ele consegue compilar sem uma referência a `Infra`?
>
> O compilador precisa conhecer as duas perguntas e os tipos das respostas. Tudo isso já está em `Aplicacao` e `Dominio`. Quem usa o dicionário precisa conhecer o acordo para poder atendê-lo. É por isso que `Infra` tem uma referência a `Aplicacao`. Ao iniciar a API, escolhemos `Memoria` para atender às chamadas. Essa separação nos permitirá experimentar outro lugar para guardar os pagamentos.

**Verificação.** Esconder os nomes dos projetos e pedir duas setas com verbos. Para “chama durante um pedido”, ligar `Solicitar` a `Memoria.Obter` pela interface. Para “declara uma referência ao compilar”, ligar `Infra` a `Aplicacao`. Comparar com os dois arquivos de projeto. Ao transformar o exemplo em aula, preparar dois diagramas Mermaid separados, com texto equivalente e versão renderizada legível no celular.

#### 6 · De quem é a lista?

> A loja mandou a Paulo uma lista com duas despesas de Lia e uma de Rui. Paulo quer testar a parte do programa que já conhece a regra de Lia. Ele vai representar Lia no primeiro ensaio. É isso que significa escrever `lia` no comando.
>
> Antes de executar, anote o que espera da linha 3. A despesa 42 existe e pertence a Rui. Ela precisa desaparecer da lista? Interromper o trabalho? Ou aparecer no relatório com uma explicação?
>
> Execute o arquivo. Compare a terceira e a quarta linhas. Em qual delas o programa conseguiu procurar a despesa?

**Resposta depois da tentativa.** A 42 foi encontrada. Quem está fazendo o pedido não é a pessoa que pagou essa despesa, por isso o resultado é `Proibido`. Na quarta linha o objeto vazio não informa o número. O programa devolve `Invalida` antes de procurar. A última linha continua podendo registrar a 43. Se a empresa quiser que Paulo processe despesas em nome de outras pessoas, terá de definir a autorização para isso. Nesta aula o operador continua sujeito à regra do titular.

#### 11 · Duas cópias do recibo errado

> Lia já recebeu pela corrida de R$ 42,80 e pela despesa de R$ 8,70. Ela pede duas vezes o comprovante da corrida. O teste compara os dois textos e confirma que são iguais. Você aceitaria a entrega?
>
> Prepare uma demonstração que convença Paulo. Ele quer o valor certo no papel e quer ter certeza de que baixar o recibo preservou os lançamentos que já estavam no extrato.

**Pista opcional.** E se o programa imprimisse o número pedido no alto do comprovante e sempre escolhesse o menor valor da pessoa?

**Resposta comentada.** Guarde o extrato com as duas despesas. Peça os comprovantes 41, 43 e 41. Nesta etapa, procure 4.280 centavos na 41 e 870 na 43. Compare também os extratos antes e depois. Uma implementação que escolhe sempre 870 pode imprimir o código certo, devolver duas cópias idênticas e manter exatamente dois pagamentos. Qual dessas três observações detectaria o valor errado? No capítulo seguinte, mantenha a pergunta e altere somente a expectativa de apresentação do valor.

### Conferência do leitor e limites

- Na cópia com o sumário local, `npm ci` e `npm run check` no leitor fixado passaram em Docker com Node 26 e Git. Foram 29 testes aprovados, sem pulos. A conferência editorial reconheceu 21 livros com projeto e sumário. `TEST_R2` permaneceu desativado.
- Abri o leitor local em Chromium com movimento reduzido, tema claro a 360 px e escuro a 1280 px. Em cada percurso conferi a capa, a abertura, o sumário, os 13 capítulos, os 26 links internos do corpo e 26 destinos de navegação anterior ou seguinte. Os 191 blocos exibidos coincidiram com o texto. Copiei com Enter o primeiro bloco de cada capítulo e comparei o conteúdo. A página não ultrapassou a largura da janela em nenhum desses tamanhos.
- Na primeira tentativa de conferir o tema escuro, o ensaio interpretou a ausência do atributo de tema como necessidade de alternar e mudou para o claro. Repeti a prova medindo `color-scheme` no estilo calculado, pois escuro é o padrão do leitor. Esse erro era do teste.
- Os 15 destinos técnicos citados responderam com HTTP 200. Conferi os destinos e a pertinência das referências em relação às passagens. Adicionaria uma referência específica sobre iteradores junto ao experimento do 5. A abertura dos links não certifica todas as afirmações dos autores.
- Os desenhos nas aulas são blocos de texto. Priorizar diagramas de chamadas e referências no 3, de processos e banco no 7 e de transação e falhas no 8. O [guia de didática](../didatica.md#diagramas-em-mermaid) orienta preservar o fonte e explicar as setas. Um desenho não substitui o pedido ao leitor para prever o efeito.
- Não houve publicação, consulta ao bucket, execução hospedada do Actions, ensaio de carga, auditoria de segurança ou leitura-piloto humana. A verificação automatizada não cobriu todas as combinações de largura e tema nem todos os atalhos interativos. Os dados foram fictícios.

### Ordem de correção

1. **Projeto.** Introduzir o cenário do caminho vazio e verificar que falha pelo motivo esperado. Corrigir a validação e repetir os quatro tipos de entrada. Trazer as quatro contraprovas para as etapas em que cada garantia já existe. Conservar os casos que detectam defeitos anteriores. Na rede, conferir a autoria da 42 e os dois recibos de Lia. Decidir se o esquema com gatilho silencioso será apenas um laboratório de limite ou uma garantia adicional.
2. **Reconstrução.** Atualizar texto, referência, total acumulado e matriz de defeitos juntos. Reproduzir a migração de dados do 7 para o 8, o extrato no 10 e a resposta 409 do 12. Conferir cada eventual retomada a partir dos arquivos públicos, em pasta limpa. Repetir o teste dos executáveis e a leitura local.
3. **Didática.** Preservar a abertura local. Introduzir os papéis de Paulo e Lia antes dos comandos. Trocar parte dos exercícios de edição mecânica por decisões e diagnósticos. Fazer o leitor defender onde fica cada regra antes de apresentar a resposta. Conferir a assinatura e as figuras.
4. **Leitura-piloto.** Pedir a uma pessoa nova que explique a duplicidade a partir do sumário, desenhe as duas setas do 3, localize a primeira diferença entre os relatórios do 6 e do 7 e prove o valor do comprovante da 41 com duas despesas pagas. Registrar o primeiro ponto em que precisou consultar uma solução ou pedir ajuda. A aprovação editorial continua em aberto.

## Correção depois da auditoria

**Projeto.** O teste do caminho vazio falhou com `ArgumentException` antes da guarda. Nas etapas 6 e 13, agora o processo devolve 2 para a cadeia vazia, 4 para um nome ausente e 0 para o arquivo sem linhas. A suíte inclui as quatro perguntas da auditoria já nas etapas 5, 8, 9 e 11. A prova do recibo compara o extrato inteiro e a da disputa confronta a resposta com o pagamento por SQL. No ensaio Release, o cliente confere os dois comprovantes, as linhas de Lia e o operador de Rui no volume. O gatilho silencioso, que não existe no esquema distribuído, continua como limite explícito do capítulo 8.

**Livro.** A abertura local foi preservada. As 13 aulas agora distinguem a memória de um objeto, a vida de um processo e o volume. O capítulo 12 verifica tanto a base nova quanto o conflito quando há histórico. Os dois arquivos de retomada são comparados com o código das etapas 6 e 10. Os quatro desenhos renderizados têm [fontes Mermaid](../../books/csharp/reembolsos/project/diagramas).

**Evidências.** A montagem em Docker conferiu 47 arquivos, 13 etapas com avisos tratados como erros, 68 testes no fim e 13 alterações deliberadas reconhecidas. `./m wire` passou. O leitor local validou 21 edições e os 29 testes. Em cada tema o Chromium percorreu as 14 páginas, comparou 193 blocos e usou Enter para copiar o primeiro bloco de cada página. O parecer inicial acima é histórico. Não houve leitura-piloto humana. Consulte o [estado da entrega](ciclos-19.md).
