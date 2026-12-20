# 7. Duas pessoas e um endereço

A mensagem chegou a Bia por engano. Ela conhece o endereço inteiro de um recibo que realmente existe. Ana abre o mesmo endereço em outra mesa. Escolha o resultado para cada pessoa. Em que ponto o pedido de Bia deveria parar?

## Faça o caminho na ordem certa

Em `aulas/07/Program.cs`, encontre `MapGet("/documentos/{codigo:guid}"`. O formato de rota exige um GUID. Isso reduz ambiguidades de interpretação, mas não diz quem conhece o número. O identificador da pessoa surge de `c.User.Identity!.Name!`, depois da exigência de autenticação. O operador `!` informa uma premissa ao compilador. A proteção executável vem de `RequireAuthorization` e da construção da identidade.

```csharp
var titulo = await banco.Titulo(codigo, c.User.Identity!.Name!);
if (titulo == null) return Results.NotFound();
var conteudo = System.Text.Encoding.UTF8.GetBytes(await objetos.Ler(codigo));
```

O título está declarado obrigatório no banco. Por isso o resultado nulo serve para representar a ausência de uma linha acessível. Se o produto passar a aceitar recibos sem título, substitua essa convenção por uma consulta de existência ou por uma projeção com identificador obrigatório. Um detalhe aparentemente cosmético pode fechar a porta para documentos legítimos.

Agora percorra as chamadas.

| Pessoa | Pergunta que o servidor alcança | Resultado |
| --- | --- | --- |
| Visitante sem sessão | Existe uma identidade válida? | 401 |
| Bia com número real de Ana | Existe essa linha no conjunto de Bia? | 404 |
| Bia com número ausente | Existe essa linha no conjunto de Bia? | 404 |
| Ana com seu número | É possível abrir o objeto autorizado? | 200 e conteúdo |

Um 403 seria útil em um diretório compartilhado em que todos já conhecem os itens e precisam solicitar acesso. No balcão, o simples fato de existir um recibo pode ser privado. Escolhemos o mesmo status e corpo vazio para as duas consultas de Bia. Essa aproximação não demonstra tempos iguais. A [categoria API1 da OWASP](https://api-security.owasp.org/editions/2023/en/0x11-t10/) orienta a pensar em cada operação que recebe um identificador. A mesma discussão voltaria em edição, exclusão e exportação em lote.

## O documento muda de intérprete

Quem lê no próprio balcão também corre risco se o navegador interpretar texto como instrução. XSS acontece quando conteúdo não confiável passa a executar no contexto de uma página. O risco depende do destino. Um texto seguro em um nó de texto pode ganhar outro significado em HTML bruto, script ou URL. A [orientação da OWASP para XSS](https://cheatsheetseries.owasp.org/cheatsheets/Cross_Site_Scripting_Prevention_Cheat_Sheet.html) organiza as defesas por contexto.

Devolvemos os bytes UTF-8 com `text/plain`, uma disposição de anexo e o nome constante `recibo.txt`. `nosniff` orienta o navegador a respeitar o tipo declarado nos usos que ele cobre. `private, no-store` restringe o armazenamento em caches HTTP. Essas decisões reduzem formas de interpretação inesperada. A pessoa que baixa ainda pode guardar e encaminhar o arquivo. Uma futura prévia em HTML exigirá codificação apropriada no ponto de inserção, mesmo que o download atual funcione perfeitamente.

## Dê uma chance à hipótese errada

O programa cria um terceiro cliente anônimo e reaproveita os outros dois. Ele lê o mesmo endereço, compara os dois corpos de 404 e inspeciona o sucesso de Ana, inclusive os cabeçalhos. Antes de executar, escreva um defeito que passaria se só houvesse chamadas de Bia.

```bash
docker compose run --rm -T dev bash montar 07 aula
```

Pelo atalho, `./m aula 07` executa a mesma prova. Procure `OK 07 · 401, dois 404 e download reservado` e saída zero.

Se a rota devolvesse sempre 404, Bia não perceberia a diferença. Ana perceberia. Invoque `./m erro 07`. Agora quem pede na linha “outra pessoa” é a própria dona. Procure `regra outra pessoa esperado 404 obtido 200` e volte com `./m aula 07`. O teste separa as identidades. Para demonstrar também quantas chamadas chegaram ao depósito, seria preciso instrumentar `Ler`. O retorno antecipado está visível no código. Os status sozinhos não medem chamadas internas.

## Oficina de representação

Em `Program.cs` da aula 07, o teste de saída verifica que o navegador recebe um anexo. Torne explícita também a escolha de nome. No cabeçalho `Content-Disposition`, procure a propriedade `FileName`. O nome pode vir entre aspas. Retire só as aspas das extremidades antes de comparar com `recibo.txt`. Depois de “saida”, acrescente a comparação.

```csharp
var nome = leitura.Content.Headers.ContentDisposition?.FileName?.Trim('"');
Exigir(nome == "recibo.txt", "nome do anexo");
```

Use `./m aula 07`. Mudar o título do recibo não deve mudar o nome do arquivo transmitido. O formato estável simplifica a emissão do cabeçalho, a custo de produzir nomes repetidos na pasta de downloads.

## Uma regra de saída para o extrato

Uma escola quer mostrar só a data de emissão no extrato da turma. A resposta de download completo já está protegida. O extrato pode devolver o mesmo objeto e deixar que o navegador esconda os campos?

**Comentário.** Projete uma resposta com os campos autorizados e teste o corpo recebido, antes da renderização. Uma coluna escondida ainda viaja ao cliente. Na história da cooperativa, Bia não conseguiu abrir o recibo de Ana. Ela ainda pode disputar espaço no serviço. Vamos escolher qual recurso limitar primeiro.

---

[A caixa longe do banco](06%20-%20A%20caixa%20longe%20do%20banco.md) · [Sumário](Sum%C3%A1rio.md) · [Duas entregas para a última vaga](08%20-%20Duas%20entregas%20para%20a%20%C3%BAltima%20vaga.md)
