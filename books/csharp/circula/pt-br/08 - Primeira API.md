# 8. A primeira API com ASP.NET Core

Até aqui você estava ao lado do programa, digitando no terminal. Agora a bibliotecária quer consultar um exemplar de outro computador. Que informação precisa viajar até o Circula? E como ela vai distinguir uma ficha que não existe de um servidor que não respondeu?

## Mapa do capítulo

- Criar o projeto Web e iniciar o Kestrel.
- Seguir uma requisição HTTP desde a porta local até o JSON.
- Distinguir rota, método, status, cabeçalhos e corpo.

## Mude a entrada do programa

Agora outra aplicação pode pedir dados ao Circula. A CLI chamou métodos com argumentos já na memória. O cliente HTTP envia bytes pela rede. O Kestrel recebe a requisição, o roteamento escolhe um endpoint e o ASP.NET Core converte tipos ou serializa o resultado. A URL que identifica um recurso e a representação entregue ao cliente podem evoluir separadamente do código que guarda o estado.

```bash
# dev A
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
# dev A
dotnet run --project src/Circula.Api --no-launch-profile -- --urls http://0.0.0.0:5086
```

Deixe o servidor em **dev A**. Abra outro terminal na máquina e use o comando abaixo para entrar no mesmo container. Vamos chamar essa sessão de **dev B**.

```bash
# Máquina · segundo terminal
docker compose exec dev bash
```

`--no-launch-profile` deixa o endereço e o ambiente sob nosso controle. O Kestrel escuta nas interfaces do container com `0.0.0.0`. De B, chame `127.0.0.1:5086`, porque os dois terminais compartilham a mesma rede interna. Para abrir no navegador da máquina, o Compose publica a porta apenas em `127.0.0.1`. Se você alterou `CIRCULA_HTTP_PORT`, use esse valor no navegador e mantenha 5086 em B.

```bash
# dev B
curl -i http://127.0.0.1:5086/
curl -i http://127.0.0.1:5086/books/e53a85f2-82cb-4a15-9e10-0c05fa8f7151
curl -i http://127.0.0.1:5086/books/aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa
curl -i http://127.0.0.1:5086/books/lua
```

Observe `200` com texto na primeira chamada e `200` com JSON na segunda. `curl -i` mostra os cabeçalhos. Em `MapGet`, a chave do valor da rota tem o nome do parâmetro `id`. A restrição `:guid` limita o casamento da rota a valores de GUID. Um GUID bem formado sem exemplar entra no handler e recebe `404`. `lua` não casa a rota, então recebe `404` por outro caminho. O cliente vê o mesmo status e o lugar da decisão é diferente.

A resposta JSON, produzida pelo `System.Text.Json` com as opções Web, tem propriedades como `id` e `title` em *camel case*. O cliente entende o contrato sem precisar conhecer `record` ou assemblies. O servidor encaminha várias requisições simultâneas. A variável `moon` é compartilhada e o exemplo só lê. Esse detalhe vira central assim que passarmos a modificar coleções.

## Edite sem sair da API

Pare o servidor em A com Ctrl+C. Inicie o monitor na mesma sessão.

```bash
# dev A
dotnet watch --project src/Circula.Api run --no-launch-profile -- --urls http://0.0.0.0:5086
```

No editor, troque o texto da rota `/` de `Circula` para `Circula em Docker` e salve. Aguarde o aviso em A. Em B, repita `curl -i http://127.0.0.1:5086/`. O texto mudou? O editor salvou na pasta montada, o monitor detectou a alteração e o runtime aplicou a mudança. Algumas edições exigem reiniciar a aplicação. Se o monitor pedir confirmação, aceite o reinício. Restaure o texto, encerre o monitor com Ctrl+C e use de novo `dotnet run` para o restante do capítulo.

A opção `DOTNET_USE_POLLING_FILE_WATCHER` da imagem faz o monitor verificar periodicamente os arquivos. Isso ajuda quando o sistema de arquivos montado não transmite os eventos do editor. [dotnet watch](https://learn.microsoft.com/dotnet/core/tools/dotnet-watch)

## Quem fica com o terminal?

Em **dev A**, você já iniciou o servidor de duas maneiras. Leia as formas completas na máquina. Escolha uma delas na próxima partida. Se a API já está rodando, continue com ela.

```bash
# Máquina
docker compose exec dev dotnet run --project src/Circula.Api --no-launch-profile -- --urls http://0.0.0.0:5086
```

```bash
# Máquina
docker compose exec dev dotnet watch --project src/Circula.Api run --no-launch-profile -- --urls http://0.0.0.0:5086
```

O projeto, a porta interna e a decisão de ignorar o perfil de lançamento são iguais nos dois casos. Vamos guardar esses valores e continuar escolhendo entre uma execução simples e o monitor de mudanças.

**Acrescente em `m`**

```sh
    run)    sem_argumentos "$@"
            dev dotnet run --project src/Circula.Api --no-launch-profile -- --urls http://0.0.0.0:5086 ;;
    watch)  sem_argumentos "$@"
            dev dotnet watch --project src/Circula.Api run --no-launch-profile -- --urls http://0.0.0.0:5086 ;;
```

**Ajuda de `m`**

```text
  run | watch             Iniciar a API uma vez ou acompanhar alterações
```

Use `./m run` ou `./m watch` na **máquina**. Esse terminal assume o papel de A até você pressionar Ctrl+C. Em outro terminal da máquina, `./m shell` abre **dev B** para o `curl`. Se precisar mudar as opções do SDK, mantenha a chamada completa da linha que escolheu e troque apenas `docker compose exec dev dotnet` por `./m dotnet`.

## Acompanhe uma requisição

```bash
# dev B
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

Use o GUID do exemplar que existe e mude somente o método. Antes de executar, escolha entre `404` e `405`.

```bash
# dev B
curl -i -X POST http://127.0.0.1:5086/books/e53a85f2-82cb-4a15-9e10-0c05fa8f7151
```

A rota existe para `GET`, então o roteamento responde `405 Method Not Allowed`. Procure o cabeçalho `Allow`. Se usar `/books/lua`, a restrição de GUID ainda impede que essa rota seja selecionada. Repare na diferença entre endpoint desconhecido e operação indisponível para esse método. Pare o servidor com Ctrl+C antes de trocar os arquivos no [capítulo 9A](09%20-%20Contrato%20HTTP%20e%20modulos.md).

[Minimal APIs no ASP.NET Core](https://learn.microsoft.com/aspnet/core/fundamentals/minimal-apis?view=aspnetcore-10.0)
