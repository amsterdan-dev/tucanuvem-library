# 13. Uma segunda tentativa em outro processo

“Retomar depois de desligar” é uma afirmação fácil de fazer com uma variável ainda viva no computador. Para saber se a agência realmente consegue voltar, vamos encerrar o programa responsável pelo pagamento sem lhe dar a oportunidade de passar uma variável para o próximo turno.

Antes de executar, responda onde cada fato precisa estar quando a luz voltar. Se a única informação sobrevivente for `cobrar`, a central pode repetir uma cobrança já concluída. O caixa também precisa reconhecer V7.

## Use uma janela diferente da recusa

O primeiro processo grava a etapa da central e o pagamento, depois termina com código 23. Esse código foi escolhido para representar o incidente. Ainda falta avisar à central que pode passar para a emissão. O segundo processo recebe a chave e tenta concluir o trabalho. Ele carrega a mesma aplicação compilada em outra instância do .NET.

Abra `Entrada.txt`. O primeiro argumento escolhe o caminho didático e os demais seguem para a aula. Em `aulas/13.cs` montamos a chamada com `ArgumentList`. Cada item permanece um argumento independente. Sem argumentos adicionais, o teste pai prepara o cenário e espera os filhos. Com argumentos, a aula executa apenas o turno solicitado.

```csharp
static partial class Viagem
{
    static async Task<int> Processo(params string[] argumentos)
    {
        var info = new ProcessStartInfo("dotnet") { UseShellExecute = false };
        info.ArgumentList.Add(typeof(Viagem).Assembly.Location);
        info.ArgumentList.Add("aula");
        foreach (string a in argumentos) info.ArgumentList.Add(a);
        using var p = Process.Start(info) ?? throw new Exception("sem processo");
        using var prazo = new CancellationTokenSource(TimeSpan.FromSeconds(30));
        try { await p.WaitForExitAsync(prazo.Token); }
        catch (OperationCanceledException) { p.Kill(true); throw; }
        return p.ExitCode;
    }

    public static async Task Aula13(bool erro, string[] args)
    {
        if (args.Length > 0)
        {
            if (args[0] == "primeiro")
            {
                await Iniciar("central", "V7", "cobrar");
                await Iniciar("caixa", "V7", "pago");
                Environment.Exit(23);
            }
            await Iniciar("caixa", args[0], "pago");
            if (await Estado("caixa", args[0]) == "pago")
                await Mudar("central", args[0], "cobrar", "embarcar");
            return;
        }
        await Preparar();
        int queda = await Processo("primeiro");
        if (queda != 23 || await Estado("central", "V7") != "cobrar" ||
            await Estado("caixa", "V7") != "pago")
            throw new Exception("queda fora da janela");
        int novo = await Processo(erro ? "V8" : "V7");
        await Iniciar("central", "V9", "cobrar");
        await Iniciar("caixa", "V9", "estornado");
        if (await Processo("V9") != 0 || await Estado("central", "V9") != "cobrar" ||
            await Estado("caixa", "V9") != "estornado") throw new Exception("embarque sem pagamento");
        var fase = await Estado("central", "V7");
        Console.WriteLine($"saídas={queda}/{novo} retomada={fase}");
        Exigir(queda == 23 && novo == 0 && fase == "embarcar" &&
               await Estado("caixa", "V7") == "pago" && await Estado("caixa", "V8") == "ausente",
               "recomeço do zero");
    }
}
```

```bash
docker compose run --rm -T dev bash montar 13 aula
docker compose run --rm -T dev bash montar 13 erro

./m aula 13
./m erro 13
docker compose run --rm -T dev bash validar 13
```

Espere `saídas=23/0 retomada=embarcar`. Investigue o caso errado antes de olhar a comparação final. O segundo filho recebe V8. A inserção nessa nova identidade é perfeitamente válida para o caixa. Atualizar a etapa de V8 afeta zero linhas. O processo termina com sucesso técnico e a viagem real continua parada.

```bash
docker compose exec -T db psql -U postgres -d viagens -v ON_ERROR_STOP=1 -c 'SELECT * FROM caixa.mov ORDER BY id'
./m sql -c 'SELECT * FROM caixa.mov ORDER BY id'
./m sql -c 'SELECT * FROM central.mov ORDER BY id'
```

Depois da recuperação procure apenas V7, com o valor pago no caixa e a emissão pendente na central. A preparação reinicia as tabelas quando uma nova execução principal começa. Faça as consultas antes de passar ao próximo exercício.

Antes de entregar a viagem ao sucessor, confira os dois lados. O caixa já reconhece o pagamento e a central ainda pede a cobrança. Se o caixa estivesse vazio, o segundo processo poderia pagar pela primeira vez. Veríamos o mesmo embarque no fim, sem ter testado a repetição.

Leve agora a V9 da aula 11 para a retomada. Ela tem um registro no caixa, mas o dinheiro já voltou. O filho encontra a mesma chave e não insere outra linha. Só a leitura do estado distingue o pagamento válido de V7 do estorno de V9. O segundo caso permanece em `cobrar` para reconciliação.

## O que acabamos de separar?

O banco e a bancada ficaram ativos. A memória gerenciada do primeiro processo foi perdida. O pai continuou para observar o código de saída e chamar o sucessor. Esse teste reproduz uma troca de processo, sem simular falha de disco, reinício da máquina ou restauração do servidor PostgreSQL. Em uma instalação, um supervisor e um buscador de pendências teriam de assumir o papel do pai.

Pense em um serviço que despacha encomendas. O operador imprimiu a etiqueta e o processo caiu antes de atualizar o painel. Reimprimir uma etiqueta conhecida e contratar um segundo frete têm custos diferentes. Escolha qual identificador deve sobreviver e qual sistema consegue informar o compromisso já assumido. A seguir vamos aprender a seguir uma tentativa sem confundi-la com a identidade comercial que sobrevive a todas elas.

---

[Cancelar também é uma operação](12%20-%20Cancelar%20tamb%C3%A9m%20%C3%A9%20uma%20opera%C3%A7%C3%A3o.md) · [Sumário](Sum%C3%A1rio.md) · [O caminho da solicitação no Aspire](14%20-%20O%20caminho%20da%20solicita%C3%A7%C3%A3o%20no%20Aspire.md)
