# 10. Uma caixa a mais no inventário

O monitor mostrou 503 para o envio de Bia. A tela continuou com a contagem anterior. A equipe de armazenamento encontrou um objeto novo. Quem tem razão?

Comece sem o código. Num papel, divida a mesa em três colunas. Uma para documentos confirmados, uma para objetos e uma para eventos de aceite confirmados. A primeira linha do ensaio veio diretamente do banco e tem um objeto, sem evento. Ana ocupou a segunda vaga pela API. Antes da tentativa de Bia, escreva **2, 2, 1**.

## A fronteira de uma promessa

Em `aulas/10/Deposito.cs` há uma variante do envio do capítulo 8. O ponto de ensaio `SimularInterrupcao` é controlado pelo programa de testes. Não há campo HTTP para acioná-lo. Procure o trecho imediatamente depois da gravação no depósito e antes da confirmação do banco.

```csharp
if (SimularInterrupcao)
{
    await tx.RollbackAsync();
    await objetos.Remover(id);
    return Results.StatusCode(503);
}
```

Percorra a história devagar. A inclusão do documento e a inserção em `trilha` usam a mesma conexão e a mesma transação. Outra conexão não vê nenhum deles ainda. A escrita no S3 já terminou. Por um instante, as três colunas que uma pessoa de fora observaria são **2, 3, 1**. O rollback descarta o trabalho do banco. O terceiro objeto continua lá. Só a exclusão explícita o retira.

Chamamos essa segunda operação de compensação. Ela usa o identificador recém-gerado para aquela tentativa, jamais um nome de arquivo fornecido pela pessoa. Se outra tentativa pudesse reutilizar a mesma chave, precisaríamos distinguir versões antes de remover. Esta compensação cabe num caso estreito. A aplicação ainda está viva, sabe que não confirmou a transação e consegue conversar com o depósito.

![Após a gravação do objeto, a falha simulada desfaz a transação e remove o objeto criado. Conferimos se ficaram os dois documentos anteriores. Quando o resultado da confirmação é desconhecido, é preciso conciliá-lo.](imagens/recibos.png)

## Quando remover seria o segundo erro

Troque um detalhe. O banco recebeu o pedido de confirmação e a conexão caiu antes da resposta. É possível que a transação tenha sido confirmada. Apagar o objeto ao capturar qualquer exceção pode deixar uma linha legítima sem conteúdo. Devolver sucesso sem verificar também pode prometer um documento que não foi guardado.

Para lidar com esse cenário, eu mudaria o contrato antes de acrescentar uma repetição automática. Daria à intenção um identificador estável associado à dona e ao conteúdo. Uma tentativa repetida com a mesma intenção consultaria o recibo existente. Registraria o estado pendente de forma durável, reservaria a cota uma vez e usaria uma rotina de conciliação para decidir sobre pendências antigas. Os objetos ficariam inacessíveis até a confirmação. Seria preciso escolher prazo de espera, lidar com resultado desconhecido e guardar evidência das decisões. A bancada atual cria um identificador novo por tentativa. Ela não implementa esse protocolo.

## Qual histórico serve a quem?

A tabela `trilha` registra aceites com identificador, pessoa e ação. Uma chave estrangeira exige um documento correspondente. A chave primária permite um aceite por documento. O modelo é pequeno de propósito. Não cobre uma sequência completa de alterações nem é imutável contra uma conta administrativa.

Para as respostas 404 em `/documentos`, o middleware usa um contador de processo. `Interlocked.Increment` mantém a atualização atômica entre pedidos do mesmo processo. O contador mostra duas recusas anteriores e uma terceira no sentido inverso, sem copiar para o log título, endereço completo, cookie ou texto. Não informa se uma pessoa digitou um número errado. Não sobreviveria a um reinício. Para uma operação real, especifique histórico protegido de recusas, correlação, horário, acesso mínimo, prazo de retenção e destino separado. A [orientação da OWASP sobre logs](https://cheatsheetseries.owasp.org/cheatsheets/Logging_Cheat_Sheet.html) ajuda a revisar tanto as ausências quanto o excesso de informação.

## Por que Bia consegue avançar enquanto Ana espera?

A aula 8 contou os aceites de Ana. Uma fila única para todas as pessoas também passaria naquele teste. Agora queremos observar o custo dessa escolha. Em `aulas/10/Program.cs`, marque a abertura de `guarda` e a linha que desfaz a transação. Entre essas duas linhas, uma conexão independente mantém ocupada a trava usada para a cota de Ana.

1. Ana já preencheu as duas vagas. O novo envio só pode receber `409` depois que o serviço conseguir entrar na seção que confere a cota.
2. A conexão fiscal procura no PostgreSQL uma sessão bloqueada pela conexão de guarda. Se o envio de Ana já terminou, ou se o fiscal não viu a espera dentro do prazo, pare. Encontrar dois documentos no fim ainda permitiria uma fila errada.
3. Com Ana parada, Bia envia a nota. Ativamos a falha conhecida depois da escrita do objeto. Bia recebe `503` e Ana ainda aguarda. **Neste ensaio o erro de Bia é evidência de que ela avançou.** Uma fila geral presa atrás de Ana impediria Bia de chegar a esse ponto.
4. O `finally` libera a trava mesmo se a verificação falhar. Agora a resposta de Ana deve confirmar que a cota já estava completa. Procure `Ana esperou, Bia chegou ao ponto de compensação`. O experimento mede essas duas identidades num banco isolado. Ele não estabelece justiça na fila nem garante que pessoas diferentes jamais compartilhem um valor de hash.

## Refaça o plantão

Primeiro veja o defeito. `./m erro 10` omite a retirada do objeto na montagem temporária. Procure `regra compensacao` e saída 42. Os números do banco continuam certos. O terceiro objeto é a diferença que uma prova só de status perderia. Os recursos exclusivos da execução são liberados ao encerrar a bancada. A medição acontece antes da limpeza.

```bash
docker compose run --rm -T dev bash montar 10 aula
```

Pelo atalho, `./m aula 10` executa a mesma prova. Procure `OK 10 · 503, recuperação, três documentos, três objetos, dois eventos e três 404` e saída zero.

| Momento medido | Documentos | Objetos | Aceites |
| --- | --- | --- | --- |
| Disputa de Ana resolvida | 2 | 2 | 1 |
| Bia recebe 503 com compensação | 2 | 2 | 1 |
| Bia repete com sucesso | 3 | 3 | 2 |
| Ana tenta abrir a via de Bia | 3 | 3 | 2 |

O programa usa `textoBia` nas duas tentativas. Compare o conteúdo antes de interpretar a segunda como repetição. A contagem de 3, 3 e 2 é feita logo após o 201 e novamente depois da recusa a Ana. O retorno 503 representa uma falha conhecida antes do commit. O sucesso posterior não prova idempotência se a resposta de um commit já confirmado se perder.

O teste compara ainda o título e o texto do novo identificador e relaciona cada aceite à dona na tabela de documentos. Bia recebe literalmente `<tabela> e recibo`. Ana recebe 404. O corpo de texto não virou uma prévia HTML. Agora podemos responder à pergunta da primeira página nos dois sentidos.

## E se tiverem devolvido a caixa errada?

Feche a coluna dos totais. Digamos que os recibos guardados sejam 12 e 19. Bia envia o 26. Alguém remove o 12 por engano e deixa o 26. Quantas caixas restam? A qual mesa você deve uma explicação?

**Resposta comentada.** Continuam duas. A dona do 12 perdeu o próprio texto. A comparação que interessa agora é entre os números `{12, 19}` e `{19, 26}`. O 12 falta. O 26 sobrou. Contar as caixas responderia “duas” antes e depois.

No programa da aula 10, procure `vencedor`. As duas entregas de Ana disputam a segunda vaga com textos diferentes. A resposta `201` precisa identificar uma via nova. Consultamos esse número como Ana e comparamos o texto recuperado com o envio vencedor. Se o servidor repetir o primeiro número ou guardar o texto do outro pedido, a contagem sozinha não acusará o erro.

Agora procure `originais`. Antes da falha, lemos os identificadores no banco e no depósito. Em `trocados` simulamos a substituição de um número só numa cópia em memória. `SetEquals` recusa a troca mesmo com a mesma quantidade. Depois do 503 exigimos os dois números originais em ambos os serviços. Depois do 201 acrescentamos exatamente o número que Bia recebeu.

Essa prova ainda aceitaria um texto alterado sob o mesmo número. Por isso também abrimos a via de Bia e comparamos o texto. E há um limite de escala. O depósito do ensaio cabe numa resposta de listagem. Num inventário maior precisaríamos percorrer todas as páginas e definir como lidar com mudanças durante a contagem.

## Oficina de conciliação

Há três documentos, três objetos e dois aceites. Mesmo com esses totais, um aceite poderia estar em nome de uma pessoa errada. E se você também precisasse comprovar o instante em que o aceite aconteceu? Escolha uma propriedade que possa provar com o esquema atual. Depois da asserção “paridade”, acrescente uma verificação por documento, além da contagem da tabela.

```csharp
await using var reciboBia = banco.Fonte.CreateCommand(
    "SELECT pessoa FROM trilha WHERE id=$1 AND acao='aceito'");
reciboBia.Parameters.AddWithValue(novo);
Exigir(await reciboBia.ExecuteScalarAsync() as string == "bia", "aceite individual");
```

Rode `./m aula 10`. A chave primária garante no máximo um evento por documento. O valor encontrado revela o titular registrado. A questão do prazo continua aberta, pois a tabela não grava horário. Uma boa revisão também identifica perguntas que o esquema tornou impossíveis de responder.

## Reconstrua desde o balcão vazio

Na raiz do pacote, execute uma vez a sequência completa. `validar` monta duas cópias novas por capítulo e confere a regra associada ao código 42 antes de aceitar o vermelho. A segunda montagem deve terminar bem. A primeira chamada também precisa das imagens construídas no capítulo 1.

```bash
docker compose run --rm -T dev bash validar
```

Use `./m validar` nas próximas vezes. Espere dez linhas `VERMELHO` e dez linhas `OK`. Para comparar com uma imagem que contém apenas o runtime e a aplicação publicada, ative o perfil de entrega local. `--build` constrói os estágios do Dockerfile, publica em uma pasta da imagem e inicia a bancada final. Nenhum serviço remoto recebe o livro ou a aplicação.

```bash
docker compose --profile entrega run --build --rm -T bancada
```

Espere a mesma linha `OK 10`. É um executável de ensaio que se encerra sozinho. Antes de descartar volumes, confira o nome do projeto que você reservou. Se quiser retornar depois, use `./m parar`.

## Decida sem o roteiro

Um hospital recebe comprovantes fictícios de entrega de equipamento. Duas unidades podem encaminhar a mesma entrega. A equipe quer liberar uma versão que verifica o cookie e conta registros uma vez por noite. Escreva um parecer de seis linhas. Inclua o dano, a fronteira de autorização, uma prova que separa duas falhas, uma alternativa, um custo e a condição de liberação. Só então compare.

**Parecer comentado.** Eu adiaria a abertura. Uma entrega repetida pode tomar duas vagas e um comprovante pode atravessar unidades. A autorização precisa associar pessoa, unidade e entrega. Repetiria a mesma intenção depois de uma resposta perdida e depois tentaria lê-la por outra unidade. Compararia identificadores, conteúdo, registro de aceite e ausência de efeito na segunda unidade. Uma reserva durável com conciliação adiciona estados e trabalho operacional. Uma opção mais simples, para texto pequeno, é manter conteúdo e registro na mesma transação com uma restrição de unicidade para a intenção. Liberaria quando a prova de repetição, as recusas, a restauração e o tratamento de pendências estivessem demonstrados no ambiente escolhido.

O painel verde da abertura continua útil. Agora sabemos que pergunta ele responde e quais perguntas exigem abrir o inventário.

---

[O plantão em que trocamos as chaves](09%20-%20O%20plant%C3%A3o%20em%20que%20trocamos%20as%20chaves.md) · [Sumário](Sum%C3%A1rio.md)
