# 24. O preço atravessa uma fronteira

A equipe financeira quer atualizar o preço sem parar a portaria. Antes de contratar outro servidor, Bruno propõe medir o que muda quando o cálculo sai do processo atual.

Um processo possui memória e ciclo de vida próprios. Para atravessar a fronteira precisamos combinar entrada, saída, duração máxima e comportamento quando o outro lado desaparece. Começamos por um processo filho de uso único. Ele isola uma interrupção e cobra a partida do runtime a cada chamada. Um serviço permanente teria outra curva de custo.

O inicializador de módulo roda antes do programa principal. Só no modo preço ele lê minutos, imprime centavos e termina sem abrir o banco. A aplicação principal fornece argumentos separados, retira a conexão do ambiente do filho e lê uma linha de saída. O prazo pede cancelamento da espera e o código encerra o filho se necessário. Não há publicação independente ainda, pois os dois usam o mesmo binário.

### Arquivo `aulas/24Servico.cs`

```csharp
public static class ProcessoPreco
{
    [System.Runtime.CompilerServices.ModuleInitializer]
    public static void Iniciar()
    {
        var args = Environment.GetCommandLineArgs();
        if (args.Length != 3 || args[1] != "preco") return;
        if (args[2] == "aguardar") Thread.Sleep(15000);
        Console.WriteLine(new BlocoIniciado().Centavos(int.Parse(args[2])));
        Environment.Exit(0);
    }
}

public sealed class Servico() : Etapa(24, "1250", "indisponível")
{
    public static async Task<int?> Consultar(int minutos, bool parar = false)
    {
        using var p = new Process();
        p.StartInfo = new ProcessStartInfo("dotnet")
        {
            UseShellExecute=false, RedirectStandardOutput=true,
            ArgumentList={ "bin/Debug/net10.0/Terminal.dll","preco", parar ? "aguardar" : minutos.ToString() }
        };
        p.StartInfo.Environment.Remove("PG");
        p.Start();
        using var prazo = new CancellationTokenSource(TimeSpan.FromSeconds(8));
        try
        {
            if (parar) p.Kill();
            var linha = await p.StandardOutput.ReadLineAsync(prazo.Token);
            await p.WaitForExitAsync(prazo.Token);
            return p.ExitCode == 0 && int.TryParse(linha,out var centavos) ? centavos : null;
        }
        catch (OperationCanceledException)
        {
            if (!p.HasExited) p.Kill();
            await p.WaitForExitAsync();
            return null;
        }
    }

    public override void Mapear(WebApplication app,Banco db)
    {
        app.MapGet("/simular/{minutos:int:range(0,1440)}",async Task<IResult> (int minutos) =>
            await Consultar(minutos) is int valor ? Results.Ok(valor) : Results.StatusCode(503));
    }

    public override async Task<string> Medir(Mesa mesa, bool risco)
    {
        var valor = await Consultar(31,risco);
        return valor?.ToString() ?? "indisponível";
    }
}
```

## Na bancada

O modo aguardar mantém o filho ocupado para controlar o momento da falha. O cenário interrompido mata o filho antes de aceitar a resposta. Na ausência de resultado válido, a API oferece 503. Cobrar zero tornaria um incidente de disponibilidade em uma decisão de preço. A criação de processos por requisição também exige controle de admissão fora desta bancada. Mantenha o modo de estudo local. A prova chama `Consultar` e força a interrupção do filho. Não mede a expiração dos oito segundos nem observa o 503 pela rede. Prever o status pela rota e observar uma resposta HTTP são verificações diferentes.

```bash
docker compose run --rm -T dev bash montar aula 24
docker compose run --rm -T dev bash montar erro 24
docker compose run --rm -T dev bash montar aula 24
```

```text
24 OK | 1250 | alvo 1250
24 DIVERGIU | indisponível | alvo 1250
24 OK | 1250 | alvo 1250
```

Com o atalho, rode `./m aula 24`, depois `./m erro 24` (saída 42) e novamente `./m aula 24`.

## Agora é com você

Se os preços mudam só uma vez por mês, qual saída mais barata você experimentaria antes de separar o cálculo?

## Uma forma de conferir

Guarde uma tabela versionada com período de validade e aprove a mudança com exemplos de fronteira. A aplicação consulta a versão local e a fatura preserva a versão usada. Isso resolve a mudança de dados. Uma nova fórmula que exige outra linguagem tem custos diferentes e merece outra decisão.

[Como a Microsoft separa núcleo e infraestrutura](https://learn.microsoft.com/pt-br/dotnet/architecture/modern-web-apps-azure/common-web-application-architectures) · [O que preservar num registro de decisão](https://learn.microsoft.com/pt-br/azure/well-architected/architect-role/architecture-decision-record)

---

[A ficha que ninguém consegue ler](23%20-%20A%20ficha%20que%20ningu%C3%A9m%20consegue%20ler.md) · [Sumário](Sum%C3%A1rio.md) · [Um intervalo antes de bater outra vez](25%20-%20Um%20intervalo%20antes%20de%20bater%20outra%20vez.md)
