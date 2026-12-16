# 8. A primeira API com ASP.NET Core

## Mapa do capítulo

- Criar o projeto Web e iniciar o Kestrel.
- Seguir uma requisição HTTP desde a porta local até o JSON.
- Distinguir rota, método, status, cabeçalhos e corpo.

## Mude a entrada do programa

Agora outra aplicação pode pedir dados ao Circula. A CLI chamou métodos com argumentos já na memória. O cliente HTTP envia bytes pela rede. O Kestrel recebe a requisição, o roteamento escolhe um endpoint e o ASP.NET Core converte tipos ou serializa o resultado. A URL que identifica um recurso e a representação entregue ao cliente podem evoluir separadamente do código que guarda o estado.

```bash
dotnet new web --framework net10.0 --output src/Circula.Api
dotnet sln Circula.slnx add src/Circula.Api/Circula.Api.csproj
dotnet add src/Circula.Api reference src/Circula.Domain
```

**Arquivo `src/Circula.Api/Program.cs`**

```csharp
using Circula.Domain.Catalog;

var builder = WebApplication.CreateBuilder(args);
var app = builder.Build();

var moon = new Book(Guid.Parse("e53a85f2-82cb-4a15-9e10-0c05fa8f7151"), "O mapa da lua");

app.MapGet("/", () => "Circula");
app.MapGet("/books/{id:guid}", IResult (Guid id) =>
    id == moon.Id ? TypedResults.Ok(moon) : TypedResults.NotFound());

app.Run();
```

```bash
dotnet run --project src/Circula.Api --no-launch-profile -- --urls http://127.0.0.1:5086
```

Deixe o processo aberto e use outro terminal na raiz da solução. `--no-launch-profile` permite controlar endereço e ambiente com o próprio comando. O endereço usa a interface de loopback e só aceita conexões locais.

```bash
curl -i http://127.0.0.1:5086/
curl -i http://127.0.0.1:5086/books/e53a85f2-82cb-4a15-9e10-0c05fa8f7151
curl -i http://127.0.0.1:5086/books/aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa
curl -i http://127.0.0.1:5086/books/lua
```

Observe `200` com texto na primeira chamada e `200` com JSON na segunda. `curl -i` mostra os cabeçalhos. Em `MapGet`, a chave do valor da rota tem o nome do parâmetro `id`. A restrição `:guid` limita o casamento da rota a valores de GUID. Um GUID bem formado sem exemplar entra no handler e recebe `404`. `lua` não casa a rota, então recebe `404` por outro caminho. O cliente vê o mesmo status e o lugar da decisão é diferente.

A resposta JSON, produzida pelo `System.Text.Json` com as opções Web, tem propriedades como `id` e `title` em *camel case*. O cliente entende o contrato sem precisar conhecer `record` ou assemblies. O servidor encaminha várias requisições simultâneas. A variável `moon` é compartilhada e o exemplo só lê; esse detalhe vira central assim que passarmos a modificar coleções.

## Acompanhe uma requisição

```bash
curl -v 'http://127.0.0.1:5086/books/e53a85f2-82cb-4a15-9e10-0c05fa8f7151'
```

Leia primeiro as linhas iniciadas por `>`, que mostram a requisição. Localize o método `GET`, o caminho e o cabeçalho `Host`. Nas linhas com `<`, localize o status `200` e o `Content-Type`. O corpo termina com um objeto que contém `id` e `title`. A porta identifica onde o Kestrel aceita conexões. A rota é decidida dentro da aplicação, depois que a conexão já chegou ao servidor.

O GUID entre as barras faz parte do caminho. Parâmetros como `?limit=2` vão na query string e aparecerão na listagem do catálogo. O corpo JSON chegará nas operações de escrita, acompanhado pelo `Content-Type`. Cabeçalhos também transportam metadados como a credencial que veremos no capítulo 14.

## Veja qual 404 chegou ao seu handler

Troque temporariamente o endpoint de livro pelo trecho abaixo. Reinicie a API antes de repetir os dois casos de `404`.

```csharp
app.MapGet("/books/{id:guid}", IResult (Guid id, ILogger<Program> logger) =>
{
    logger.LogInformation("Consultando o exemplar {BookId}", id);
    return id == moon.Id ? TypedResults.Ok(moon) : TypedResults.NotFound();
});
```

Na chamada com GUID válido e inexistente, o log mostra `Consultando o exemplar`. Com `/books/lua`, a restrição da rota impede que o handler seja chamado. As duas respostas têm o mesmo status, e o log ajuda a localizar a decisão. Reponha o endpoint original antes de seguir.

## Experimento

Rode o servidor e tente acessar a mesma URL com `curl -i -X POST`. A rota existe para `GET`, então o roteamento responde `405 Method Not Allowed`. Repare na diferença entre endpoint desconhecido e operação indisponível para esse método. Pare o servidor com Ctrl+C antes de trocar os arquivos no [capítulo 9A](09%20-%20Contrato%20HTTP%20e%20modulos.md).

[Minimal APIs no ASP.NET Core](https://learn.microsoft.com/aspnet/core/fundamentals/minimal-apis?view=aspnetcore-10.0)
