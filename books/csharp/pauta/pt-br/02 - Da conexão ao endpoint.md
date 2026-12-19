# 2. Da conexão ao endpoint

O suporte recebeu a captura de tela de um `404`. Uma colega diz que o chamado sumiu. Outra acha que o cliente montou o endereço errado. Como descobrir se o programa chegou a procurar o chamado?

Nossa meta é ligar **uma resposta** a **uma execução no servidor**. No fim você terá uma pista para distinguir falha de conexão, caminho desconhecido e método inadequado.

## Quem recebe o pedido?

O host cuida da inicialização, dos serviços e do encerramento da aplicação. No projeto Web que montamos, [Kestrel](https://learn.microsoft.com/en-us/aspnet/core/fundamentals/servers/kestrel?view=aspnetcore-10.0) é o servidor que escuta a porta e processa HTTP. O cliente pode enviar vários pedidos pela mesma conexão. Para cada pedido a aplicação recebe um `HttpContext`, que reúne a requisição, a resposta e informações daquela execução.

```text
Máquina, navegador → porta publicada → Kestrel no container
dev B, curl        ──────────────────→ Kestrel no mesmo container
                                         ↓
                             roteamento → registro → endpoint
                                             ↑          │
                                             └──────────┘
```

As duas entradas chegam ao mesmo processo. O roteamento procura um destino. O trecho de registro que vamos escrever chama o próximo componente e depois recupera o controle. Esse comportamento é o que permite observar a ida do pedido e a volta da resposta.

Se a bancada estiver desligada, inicie-a com `./m up` na máquina. Pare a API anterior com Ctrl+C. Mantenha B em `dev` ou abra um novo `./m shell` na máquina. Comece com um caso em que o servidor não recebeu nada.

```bash
# dev B
url=http://127.0.0.1:5094/chamados/42
curl -i --connect-timeout 2 "$url"
echo $?
```

Se ninguém estiver escutando nessa porta, espere uma falha de conexão. `--connect-timeout` limita a espera para conectar. Procure a linha de status HTTP. Ela não existe. O código de saída do `curl` descreve o que aconteceu no cliente.

## Observe os dois lados de uma chamada

Um *middleware* pode tomar uma decisão, escrever uma resposta ou passar o controle adiante. Queremos observar inclusive pedidos que não chegam a um manipulador de chamados. Colocaremos o registro logo depois da seleção da rota, antes da execução do destino.

Substitua o programa do capítulo 1. Procure as linhas antes e depois de `await next(context)`.

**Arquivo `src/Pauta.Api/Program.cs`**

```csharp
var builder = WebApplication.CreateBuilder(args);
var app = builder.Build();

app.UseRouting();

app.Use(async (context, next) =>
{
    var request = context.Request;
    var route = (context.GetEndpoint() as RouteEndpoint)?.RoutePattern.RawText;
    var id = context.TraceIdentifier;
    context.Response.Headers["X-Pauta-Id"] = id;
    app.Logger.LogInformation("Entrada {Id} {Method} rota {Route}",
        id, request.Method, route ?? "sem rota");

    await next(context);

    app.Logger.LogInformation("Saída {Id} HTTP {Status}",
        id, context.Response.StatusCode);
});

var ticket = new Ticket("Erro ao imprmir", "normal");

app.MapGet("/chamados/42", () => TypedResults.Ok(ticket));

app.MapPut("/chamados/42", (Ticket edit) =>
{
    ticket = edit;
    return TypedResults.NoContent();
});

app.Run();

record Ticket(string Title, string Priority);
```

`UseRouting` torna explícito o ponto em que precisamos enxergar o endpoint selecionado. O ASP.NET Core também pode inserir o roteamento automaticamente. Escrever essa chamada nos dá controle sobre a posição do observador. `GetEndpoint()` pode devolver um destino que não seja um `RouteEndpoint` ou não devolver nenhum. Nos dois casos o texto de diagnóstico será `sem rota`.

O identificador em `TraceIdentifier` liga as duas mensagens à requisição. Devolvemos uma cópia em `X-Pauta-Id` antes de chamar `next`. Se tentássemos acrescentar um cabeçalho na volta, a resposta já poderia ter começado. O texto entre chaves no log nomeia cada campo. Usamos o padrão da rota e o método. O conteúdo do chamado não precisa aparecer no log.

`await next(context)` aguarda o restante da cadeia sem reservar uma thread para ficar esperando. Na conclusão normal, a linha seguinte consegue ler o status já escolhido. Se um componente lançar uma exceção que ninguém mais à frente tratar, o fluxo não alcançará essa linha. Ao desenhar o tratamento de erros, teremos de decidir onde registrar o status definitivo.

## Leia três respostas sem mudar o programa

Inicie com `./m run` na máquina em A. Depois que a porta abrir, use B.

```bash
# dev B
curl -i "$url"
curl -i http://127.0.0.1:5094/chamados/43
curl -i -X POST "$url"
```

Copie o valor de `X-Pauta-Id` de cada resposta e procure as duas linhas correspondentes em A. Se o terminal ficou cheio, repita uma chamada de cada vez. Por padrão, o `curl` também recebe respostas HTTP de erro sem tratar o status como falha de transporte.

| Pedido | O que procurar em B | O que ocorreu em A |
| --- | --- | --- |
| GET no 42 | `200` e o JSON | O roteamento encontrou o GET e a função leu a variável |
| GET no 43 | `404` | Nenhum caminho registrado para 43. A função do 42 não rodou |
| POST no 42 | `405` e `Allow` | O endereço existe, mas o método não foi mapeado |

O `405` merece cuidado. O roteamento pode escolher um destino interno que apenas responde “método não permitido”. Nosso observador imprime `sem rota` quando não há um padrão de `RouteEndpoint` para mostrar. Use o status e o cabeçalho `Allow` para completar o diagnóstico.

**Resolva o incidente.** Um `404` no 43 prova que o chamado 43 foi apagado? Hoje o programa nem consulta um repositório. Só registramos o endereço literal do 42. Quando aceitarmos um ID variável, teremos de distinguir uma rota que não casou de uma consulta que não encontrou dados.

## Recarregue uma mudança enquanto atende

Pare A com Ctrl+C. Vamos retirar o trabalho de encerrar e iniciar o processo manualmente a cada pequena alteração. Na máquina, execute o comando completo.

```bash
# Máquina
docker compose exec dev dotnet watch --project src/Pauta.Api run --no-launch-profile -- --urls http://0.0.0.0:5094
```

O `watch` monitora o projeto e inicia `run`. O sinalizador de *polling* da imagem ajuda em pastas montadas onde os eventos do editor podem não chegar ao container. Troque o texto `Entrada` por `Chegou` na primeira chamada a `LogInformation` e salve. Aguarde o aviso de atualização. Repita `curl -i "$url"` em B. A nova mensagem em A é a prova de que o método atualizado executou. Restaure o texto. Algumas edições exigem reinício. Se isso acontecer, o chamado em memória volta ao estado inicial.

Já sabemos o que manter fixo. Acrescente o trecho abaixo ao `case` de `m`, imediatamente antes de `help|-h|--help)`. Depois insira a linha de ajuda antes do `HELP` final.

**Acrescente em `m`**

```sh
    watch)  sem_argumentos "$@"
            dev dotnet watch --project src/Pauta.Api run --no-launch-profile -- --urls http://0.0.0.0:5094 ;;
```

**Ajuda de `m`**

```text
  watch                 Acompanhar alterações na API
```

Pare o monitor anterior. Na máquina, use `./m help` e `./m watch`. Se receber “address already in use”, verifique primeiro se outro processo ainda escuta em 5094 dentro de `dev`. Trocar só a porta do navegador não libera a porta interna.

## Exercício · A saída que sumiu

Antes de `await next(context)`, experimente uma saída antecipada apenas para o endereço `/pausa`. Que linhas de log devem aparecer?

```csharp
if (request.Path == "/pausa")
{
    context.Response.StatusCode = 503;
    return;
}
```

```bash
# dev B
curl -i http://127.0.0.1:5094/pausa
```

**Resposta comentada.** A linha de entrada e o cabeçalho já foram produzidos. A resposta termina com `503`. O `return` impede a chamada a `next` e pula o segundo log do nosso observador. Outros componentes ainda podem registrar a conclusão. Retire o trecho e confira o `404`. Esse experimento mostra o efeito da posição de cada instrução no [pipeline de middleware](https://learn.microsoft.com/en-us/aspnet/core/fundamentals/middleware/?view=aspnetcore-10.0).

No capítulo seguinte, vamos perguntar quem guarda o chamado **entre** as requisições. Para rever a ordem de seleção e execução, consulte o [roteamento no ASP.NET Core](https://learn.microsoft.com/en-us/aspnet/core/fundamentals/routing?view=aspnetcore-10.0).

## O mesmo endereço no histórico

Bruno clicou duas vezes. As duas capturas mostram o mesmo caminho e o mesmo status. Qual pista permite procurar a execução de cada tentativa? Ela também identifica a ficha?

**Resposta comentada.** Guarde o identificador da requisição de cada resposta e procure as duas execuções. O caminho pode nomear o mesmo chamado. O identificador acompanha o atendimento de uma tentativa. Se não houver conexão, pode nem existir uma resposta da qual copiar a pista.
