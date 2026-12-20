# 4. Um recibo de mil e vinte e quatro bytes

O balcão anuncia “até 1.024”. Bia envia 513 letras e recebe uma recusa. O formulário contou letras, o banco reservou bytes e a equipe de redes mediu o pedido inteiro. Quem precisa corrigir o contador?

Marque no desenho do primeiro capítulo onde o byte é medido. Primeiro passam cabeçalhos e corpo JSON. Depois que o JSON vira um objeto, sobram duas cadeias relevantes. Só uma contém o texto a guardar.

## Escolha o contrato mais estreito que resolve o caso

A cooperativa só precisa de declarações de texto. Um arquivo multimídia exigiria outro projeto de validação, isolamento e distribuição. Em `aulas/04/Recibo.cs` escreva a declaração do tipo, com os atributos do arquivo, antes de implementar seu predicado.

```csharp
[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public record Recibo(string Titulo, string Texto)
```

O atributo instrui o desserializador a rejeitar propriedades desconhecidas. Assim a tentativa de escolher `dona` recebe 400. A alternativa de ignorar campos extras facilita clientes mais novos falando com servidores antigos. Aqui preferimos descobrir cedo que um cliente acredita ter permissão para escolher outra pessoa. É preciso coordenar a evolução do contrato. A decisão final continua em quem grava o registro.

Outro pedido traz `url`. A cooperativa quer “facilitar” permitindo indicar um documento remoto. Ao buscar esse endereço o servidor emprestaria sua posição na rede a uma escolha externa. Esse é o problema de SSRF. Neste produto, retire a faculdade de escolher o destino. Não há cliente de importação remota, e o endereço do depósito virá da configuração interna. Uma sequência que parece um endereço ainda pode ser guardada como texto inerte.

Se a importação virar requisito, desenhe outro fluxo, com conectores aprovados, destino determinado pela aplicação, política de saída, controle de redirecionamentos e limites de resposta. A [orientação da OWASP sobre SSRF](https://cheatsheetseries.owasp.org/cheatsheets/Server_Side_Request_Forgery_Prevention_Cheat_Sheet.html) ajuda a distinguir esse produto daquele que estamos construindo.

## Qual dos dois lotes chegou?

Imagine que a tela de conferência leia a primeira ocorrência de cada nome. Um único recibo chega assim ao balcão.

```json
{"titulo":"via","texto":"lote 31","texto":"lote 32"}
```

A tela mostra o lote 31. Se a API escolher a última ocorrência, a pessoa vai conferir um lote e guardar outro. Os dois textos cabem no limite e o nome `texto` pertence ao contrato. Qual verificação ainda pode distinguir as entradas depois que sobra apenas uma string?

A [seção 4 da RFC 8259](https://www.rfc-editor.org/rfc/rfc8259.html#section-4) recomenda nomes únicos e descreve diferenças entre leitores de JSON. No .NET 10, [`AllowDuplicateProperties`](https://learn.microsoft.com/dotnet/api/system.text.json.jsonserializeroptions.allowduplicateproperties?view=net-10.0) permite repetições por padrão. Veja onde o construtor de `Laboratorio`, em `aulas/01/Base.cs`, escolhe a política da nossa API.

```csharp
Config.Services.ConfigureHttpJsonOptions(o =>
    o.SerializerOptions.AllowDuplicateProperties = false);
```

Essa configuração vale para a [leitura de JSON nas APIs mínimas](https://learn.microsoft.com/aspnet/core/fundamentals/minimal-apis/parameter-binding?view=aspnetcore-10.0#configure-json-deserialization-options-globally). Ao encontrar os dois valores, o desserializador sinaliza um erro e a rota responde 400 antes de chamar `Aceitavel`. A regra alcança também a entrada de usuários. Outra chamada a `JsonSerializer.Deserialize` com opções próprias precisa tomar sua própria decisão.

Em `aulas/04/Program.cs`, procure `duplo`. O teste envia o JSON escrito à mão. Se criássemos um `Recibo` e o serializássemos para testar, a repetição já teria desaparecido. Na sua cópia de estudo, troque somente o `false` dessa opção por `true` e execute no Bash da raiz dessa mesma cópia, onde fica `compose.yaml`.

```bash
docker compose run --rm -T dev bash montar 04 aula
```

Procure `regra texto duplo esperado 400 obtido 204` e saída 42. Esse 204 demonstra que o pedido passou. A prévia não devolve o texto, portanto o código sozinho não identifica qual valor venceu. Restaure `false` e repita. Quando abrirmos a rota de gravação, enviaremos os mesmos bytes com a ficha válida e contaremos os registros e objetos que restaram.

## Faça duas contas à mão

`Aceitavel` rejeita texto vazio e caracteres de controle, exceto a quebra de linha LF no conteúdo. O limite do título usa `Length`, ou seja, unidades UTF-16. Um nome com emoji pode consumir mais de uma unidade por símbolo percebido. O limite do conteúdo usa `Encoding.UTF8.GetByteCount`. A letra `á` precomposta do teste ocupa dois bytes em UTF-8.

| Entrada em `Texto` | Conta | Decisão depois da leitura do JSON |
| --- | --- | --- |
| 512 cópias de `á` | 512 × 2 = 1.024 | Cabe |
| 513 cópias | 513 × 2 = 1.026 | Excede |
| Uma linha só com espaços | Pequena | Falta informação |

No transporte, a mesma letra pode viajar representada por uma sequência JSON escapada. Por isso o Kestrel em `Base.cs` tem uma barreira separada de 16.384 bytes no corpo. Ela atua antes que um campo enorme consuma a memória destinada à leitura normal. Em um serviço exposto, alinhe esse orçamento ao do proxy e considere tempo, cabeçalhos e número de requisições. Veja como a [OWASP trata o recebimento de arquivos](https://cheatsheetseries.owasp.org/cheatsheets/File_Upload_Cheat_Sheet.html). Para um PDF, verificar somente a extensão deixaria sem resposta o problema do conteúdo ativo.

## Antecipe a primeira recusa

No `Program.cs` desta aula, `POST /validar` devolve 204 quando o contrato é aceito e 422 quando o objeto foi lido e falhou na regra. Não há gravação ainda. O cliente `Corpo(17000)` atravessa a primeira barreira de tamanho antes da regra de negócio. A expectativa para esse caso é 413. Já `extra` e `remoto` falham ao transformar JSON em `Recibo` e recebem 400.

```bash
docker compose run --rm -T dev bash montar 04 aula
```

Pelo atalho, `./m aula 04` executa a mesma prova. Procure `OK 04 · campos, URL, 1024 bytes e limite HTTP` e saída zero.

A resposta 204 da prévia não reserva espaço e não concede licença para gravar depois. A rota de gravação precisará repetir a política. Teste o desvio de dois bytes com `./m erro 04`. O limite passa temporariamente para 1.026 e a entrada de 513 letras escapa. Veja `regra bytes esperado 422 obtido 204` e refaça `./m aula 04`.

## O mesmo símbolo, duas medidas

Em `aulas/04/Program.cs`, localize `Limite`. Antes de rodar a aula outra vez, cubra os códigos de resposta de `titulo exato` e `titulo excedente`. A primeira etiqueta leva 58 letras a e o símbolo 🐾. A segunda leva 59 e o mesmo símbolo. Qual delas passa?

O símbolo ocupa duas unidades UTF-16. Os comprimentos medidos por `Length` são 60 e 61. A primeira passa com `204` e a segunda recebe `422`. O leitor vê apenas uma pegada no fim de cada sequência. Especificar “sessenta caracteres” no formulário deixaria a equipe sem saber como reproduzir a medida.

Agora procure `quebra no corpo`. Um texto pode ocupar duas linhas. Um título que carregamos para uma única linha da lista não admite essa quebra. A bancada troca o lugar do mesmo caractere de controle, o LF, e exige `204` no texto e `422` no título. O limite de bytes do corpo continua valendo nas duas situações.

## Oficina de fronteiras

A prova de 513 letras saltou de 1.024 para 1.026 bytes. Imagine que uma implementação aceite até 1.025. Crie um caso que revele esse erro e acrescente-o depois de `Corpo(513)` no programa da aula 04. Use uma letra de um byte para não saltar a fronteira.

```csharp
var vizinho = new Recibo("via", new string('á', 512) + "a");
var json = System.Text.Json.JsonSerializer.Serialize(vizinho);
await Http(ana, "POST", "/validar", 422, "primeiro byte excedente", json, ta);
```

Repita com `./m aula 04`. Agora mude provisoriamente o limite na sua cópia de `Recibo.cs` para 1.025. Espere que só o novo vizinho denuncie o erro. Restaure 1.024 antes de avançar.

## Decida o que mostrar a Bia

Uma versão mobile conta cada tecla para mostrar o espaço restante. Dê um exemplo de erro sem usar acentos. Depois escolha entre cortar o texto e pedir que a pessoa o revise. Que evidência visual ajudaria?

**Comentário.** Um emoji ou uma colagem inteira em um gesto desmonta a contagem de teclas. Meça a codificação do conteúdo atual, apresente o orçamento em bytes, explique a divergência e preserve o rascunho. Cortar silenciosamente pode alterar o valor de uma declaração. O servidor mantém a palavra final. Um texto aceito ainda precisa atravessar SQL sem que um apóstrofo mude a conversa.

---

[Um pedido feito em meu nome](03%20-%20Um%20pedido%20feito%20em%20meu%20nome.md) · [Sumário](Sum%C3%A1rio.md) · [O apóstrofo e a segunda chave](05%20-%20O%20ap%C3%B3strofo%20e%20a%20segunda%20chave.md)
