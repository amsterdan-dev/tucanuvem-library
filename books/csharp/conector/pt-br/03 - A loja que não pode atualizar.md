# 3. A loja que não pode atualizar

No dia em que a equipe resolve encurtar `totalCentavos` para `total`, o gerente pergunta se precisa marcar uma visita à loja. A mensagem ainda diz 790. Será que dá para mudar só no servidor?

## Monte o outro lado sem consultar a API

Um SDK reúne funções e tipos para alguém usar um serviço na própria linguagem. Em vez de ensinar a toda loja a escrever um pedido HTTP do zero, vamos produzir parte desse programa a partir do documento OpenAPI. O gerador lê o caminho, os parâmetros, os modelos e as operações. A equipe da loja decide como usar o resultado.

O `Dockerfile` da bancada separa a geração da compilação de cada consumidor. Confira principalmente o que entra na primeira etapa. O gerador não recebe os arquivos C# que calculam vendas.

```dockerfile
FROM openapitools/openapi-generator-cli:v7.18.0 AS contratos
COPY contratos /entradas
RUN java -jar /opt/openapi-generator/modules/openapi-generator-cli/target/openapi-generator-cli.jar generate \
    -i /entradas/v1.json -g go --additional-properties=packageName=antigo -o /gerados/antigo && \
    java -jar /opt/openapi-generator/modules/openapi-generator-cli/target/openapi-generator-cli.jar generate \
    -i /entradas/v2.json -g typescript-fetch --additional-properties=supportsES6=true -o /gerados/novo

FROM golang:1.27.5-bookworm AS caixa
WORKDIR /caixa
COPY --from=contratos /gerados/antigo .
COPY clientes/caixa.go programa/main.go
RUN go mod edit -module=conector.local/antigo && CGO_ENABLED=0 GOPROXY=off go build -o /cliente ./programa

FROM node:26-bookworm-slim AS painel
WORKDIR /painel
RUN npm install --global --ignore-scripts --no-fund --no-audit typescript@5.9.3
COPY --from=contratos /gerados/novo sdk
COPY clientes/painel.ts .
RUN tsc painel.ts --strict --target ES2022 --module commonjs --outDir /js

FROM mcr.microsoft.com/dotnet/sdk:10.0.405
ENV DOTNET_NOLOGO=1 DOTNET_CLI_TELEMETRY_OPTOUT=1 HOME=/home/app
COPY --from=caixa /cliente /usr/local/bin/caixa
COPY --from=painel /usr/local/bin/node /usr/local/bin/node
COPY --from=painel /js /js
COPY --from=contratos /gerados /gerados
USER app
WORKDIR /home/app
COPY --chown=app:app Conector.csproj packages.lock.json ./
RUN dotnet restore --locked-mode && node --version
WORKDIR /livro
```

`FROM` inicia cada ambiente de construção. Com [compilação em várias etapas](https://docs.docker.com/build/building/multi-stage/), `COPY --from` transfere os arquivos necessários entre eles. O [gerador para Go](https://openapi-generator.tech/docs/generators/go/) recebe o documento antigo e produz o pacote `antigo`. `go mod edit` escolhe um nome local, o mesmo do `import` da loja. O outro gerador prepara o painel do capítulo 6. A versão 7.18.0 está fixada para podermos observar a mesma geração. Uma atualização do gerador também exige nova prova dos consumidores.

No terminal de `./m shell`, use `ls /gerados/antigo` e `grep ConsultarFechamento /gerados/antigo/api_default.go`. Digite `exit` para sair do contêiner. Retome os comandos Docker no terminal da pasta do projeto. Volte ao editor e abra `clientes/caixa.go`. Procure onde o documento se tornou uma função e onde aparece a primeira decisão da loja.

```go
package main

import (
    "context"
    "fmt"
    "os"
    "time"
    antigo "conector.local/antigo"
)

func main() {
    config := antigo.NewConfiguration()
    config.Servers = antigo.ServerConfigurations{{URL: os.Args[1]}}
    cliente := antigo.NewAPIClient(config)
    ctx, encerrar := context.WithTimeout(context.Background(), 5*time.Second)
    defer encerrar()
    dados, _, err := cliente.DefaultAPI.ConsultarFechamento(ctx, 7).Execute()
    if err != nil { panic(err) }
    if dados.Id != 7 { panic("caixa incorreto") }
    fmt.Printf("BRL %d\n", dados.TotalCentavos)
}
```

`NewAPIClient` reúne as operações do pacote. O endereço vem da chamada do laboratório. O contexto limita a espera. A loja pede o relatório 7 e só imprime o total se reconhece a identificação. `panic` é uma saída ruidosa de ensaio, útil para perceber uma falha no processo cliente. Em um caixa em uso, apresente o erro com contexto e preserve o trabalho que ainda precisa ser conciliado.

## Preserve uma testemunha antiga

Em `aulas/03.cs` faça o modo `erro` ativar a opção de renomear apenas na resposta do servidor. Mantenha o documento da loja e o binário do cliente intactos. Se regenerarmos os dois lados a partir do mesmo erro, perderemos a testemunha de como o parceiro instalado se comporta.

```csharp
static partial class Conector
{
    static async Task<(int Codigo, string Saida)> Executar(string comando, string url, string? motivo = null)
    {
        var inicio = new ProcessStartInfo(comando)
        {
            RedirectStandardOutput = true, RedirectStandardError = true, UseShellExecute = false
        };
        if (comando == "node") inicio.ArgumentList.Add("/js/painel.js");
        inicio.ArgumentList.Add(url);
        using var processo = Process.Start(inicio)!;
        var saida = processo.StandardOutput.ReadToEndAsync();
        var detalhes = processo.StandardError.ReadToEndAsync();
        await processo.WaitForExitAsync();
        string primeira = (await detalhes).Split('\n')[0];
        if (processo.ExitCode != 0)
        {
            // O painel escreve a exceção depois do nome do arquivo.
            string resumo = comando == "node" && (await detalhes).Contains("Error: extrato inválido")
                ? "extrato inválido" : primeira;
            Console.WriteLine($"{comando} ({processo.ExitCode}): {resumo}");
        }
        if (motivo != null && (processo.ExitCode == 0 || !primeira.Contains(motivo)))
            throw new Exception("esperava recusa pelo nome do campo");
        return (processo.ExitCode, (await saida).Trim());
    }

    public static async Task Aula03(bool erro, string[] args)
    {
        await using var app = Servidor();
        VersaoUm(app, renomear: erro);
        using var http = await Cliente(app);
        var antigo = await Executar("caixa", app.Urls.Single(),
            erro ? "no value given for required property totalCentavos" : null);
        Console.WriteLine($"Go={antigo}");
        Exigir(antigo == (0, "BRL 790"), "cliente antigo quebrou");
    }
}
```

`ProcessStartInfo` inicia o programa sem passar a URL por um interpretador de comandos. Lemos as duas saídas enquanto ele roda para evitar que um canal cheio impeça a conclusão. O teste exige tanto o código zero quanto o texto `BRL 790`. Em caso de erro mostramos o nome do processo, seu código e a primeira linha de diagnóstico. Para o painel identificamos também a mensagem conhecida de extrato inválido, que pode aparecer depois do nome do arquivo.

```bash
docker compose run --rm -T dev bash montar 03 aula
docker compose run --rm -T dev bash montar 03 erro

./m aula 03
./m erro 03
docker compose run --rm -T dev bash validar 03
```

Leia a primeira linha do diagnóstico do programa Go. No modo `erro`, procure `no value given for required property totalCentavos`. Perder a conexão também impede a venda, mas não prova que a troca do campo quebrou o cliente. Por isso guardamos o motivo da recusa.

O cliente gerado acusou falta da propriedade obrigatória `totalCentavos`. Ele nem chegou a calcular um total. Um cliente mais tolerante poderia preencher o campo com zero. A forma de quebrar depende tanto do documento quanto da biblioteca que o interpreta.

**Oficina.** Volte à última resposta de `VersaoUm` em `aulas/02.cs`. Acrescente `loja = "Centro"` ao objeto que já tem `id` e `totalCentavos`. Preserve o contrato e o binário Go. Antes de rodar `./m aula 02` e `./m aula 03`, preveja se os dois leitores ainda conseguem informar o mesmo valor.

**Comentário.** A prova de C# da aula 2 procura `totalCentavos` no documento e ainda encontra 790. Já o caixa desta imagem recusou a resposta com `json: unknown field "loja"`. Quem encerra o processo com `panic` é o nosso programa Go ao receber o erro do cliente gerado. Um segundo leitor já estava na sua bancada.

Restaure a resposta original e rode as duas aulas de novo. Antes de classificar uma adição como compatível, examine os contratos e os leitores que ainda estão em uso. Mesmo quando ambos aceitam o JSON, o significado de um valor pode mudar. É a próxima prova.

---

[Do papel à primeira resposta](02%20-%20Do%20papel%20%C3%A0%20primeira%20resposta.md) · [Sumário](Sum%C3%A1rio.md) · [Quando o mesmo número muda de sentido](04%20-%20Quando%20o%20mesmo%20n%C3%BAmero%20muda%20de%20sentido.md)
