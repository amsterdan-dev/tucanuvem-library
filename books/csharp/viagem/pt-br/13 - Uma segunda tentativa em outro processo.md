# 13. Uma segunda tentativa em outro processo

“Retomar depois de desligar” é uma afirmação fácil de fazer com uma variável ainda viva no computador. Para saber se a agência realmente consegue voltar, vamos encerrar o programa responsável pelo pagamento sem lhe dar a oportunidade de passar uma variável para o próximo turno.

Antes de executar, responda onde cada fato precisa estar quando a luz voltar. Se a única informação sobrevivente for `cobrar`, a central pode repetir uma cobrança já concluída. O caixa também precisa reconhecer V7.

## Use uma janela diferente da recusa

O primeiro processo grava a etapa da central e o pagamento, depois termina com código 23. Esse código foi escolhido para representar o incidente. Ainda falta avisar à central que pode passar para a emissão. O segundo processo recebe a chave e tenta concluir o trabalho. Ele carrega a mesma aplicação compilada em outra instância do .NET. Aqui montamos apenas o ponto de interrupção entre o caixa e a central. Partimos da etapa `cobrar` já decidida. A bancada desta aula não cria nem verifica o quarto. O plantão completo vem na 16.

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
            if (await Estado("central", args[0]) != "cobrar") return;
            string chave = args.Length == 2 && args[1] == "trocar" ? "V8" : args[0];
            await Iniciar("caixa", chave, "pago");
            if (await Estado("caixa", chave) == "pago")
                await Mudar("central", chave, "cobrar", "embarcar");
            return;
        }
        await Preparar();
        int queda = await Processo("primeiro");
        if (queda != 23 || await Estado("central", "V7") != "cobrar" ||
            await Estado("caixa", "V7") != "pago")
            throw new Exception("queda fora da janela");
        if (await Processo("V8") != 0 || await Estado("caixa","V8") != "ausente")
            throw new Exception("pagamento sem viagem");
        int novo = await Processo("V7", erro ? "trocar" : "retomar");
        await Iniciar("central", "V9", "cobrar");
        await Iniciar("caixa", "V9", "estornado");
        if (await Processo("V9") != 0 || await Estado("central", "V9") != "cobrar" ||
            await Estado("caixa", "V9") != "estornado") throw new Exception("embarque sem pagamento");
        var fase = await Estado("central", "V7");
        Console.WriteLine($"saídas={queda}/{novo} retomada={fase}");
        if (novo != 0 || await Estado("caixa","V7") != "pago" ||
            (erro && (fase != "cobrar" || await Estado("caixa","V8") != "pago")))
            throw new Exception("controle da retomada");
        Exigir(fase == "embarcar" && await Estado("caixa", "V8") == "ausente",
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

O processo pai e os filhos usam `Entrada.txt`. Um filho que termina normalmente também imprime `OK  13`. Confira a saída do pai e `RECUPERADA 13` na validação. Uma linha de sucesso isolada não basta. Vale o mesmo cuidado no plantão da aula 16.

Espere `saídas=23/0 retomada=embarcar`. O 23 identifica a queda intencional, enquanto o zero é a saída de quem retomou a V7. Antes da retomada, um filho tenta agir por V8. Como não encontra uma cobrança pedida pela central, ele retorna sem criar pagamento.

Na variante defeituosa, o filho verifica a autorização para V7 e troca a chave por V8 depois da conferência. A inserção é válida para o caixa. Atualizar a etapa de V8 afeta zero linhas. O filho termina com sucesso técnico, a V7 continua em `cobrar` e há um pagamento indevido em V8. A queda acidental do filho não reproduziria essa sequência.

```bash
docker compose exec -T db psql -U postgres -d viagens -v ON_ERROR_STOP=1 -c 'SELECT * FROM caixa.mov ORDER BY id'
./m sql -c 'SELECT * FROM caixa.mov ORDER BY id'
./m sql -c 'SELECT * FROM central.mov ORDER BY id'
```

Se terminou no erro, execute `./m aula 13` antes de conferir a recuperação. Procure V7 com o valor pago no caixa e a emissão pendente na central, V9 estornada e ainda em `cobrar`, e nenhuma linha de V8. A preparação reinicia as tabelas quando uma nova execução principal começa. Faça as consultas antes de passar ao próximo exercício.

Antes de entregar a viagem ao sucessor, confira os dois lados. O caixa já reconhece o pagamento e a central ainda pede a cobrança. Se o caixa estivesse vazio, o segundo processo poderia pagar pela primeira vez. Veríamos a mesma etapa `embarcar` no fim, com a emissão ainda pendente, sem ter testado a repetição.

Leve agora a V9 da aula 11 para a retomada. Ela tem um registro no caixa, mas o dinheiro já voltou. O filho encontra a mesma chave e não insere outra linha. Só a leitura do estado distingue o pagamento válido de V7 do estorno de V9. O segundo caso permanece em `cobrar` para reconciliação.

## O que acabamos de separar?

O banco e a bancada ficaram ativos. A memória gerenciada do primeiro processo foi perdida. O pai continuou para observar o código de saída e chamar o sucessor. Esse teste reproduz uma troca de processo, sem simular falha de disco, reinício da máquina ou restauração do servidor PostgreSQL. Em uma instalação, um supervisor e um buscador de pendências teriam de assumir o papel do pai.

Pense em um serviço que despacha encomendas. O operador imprimiu a etiqueta e o processo caiu antes de atualizar o painel. Reimprimir uma etiqueta conhecida e contratar um segundo frete têm custos diferentes. Escolha qual identificador deve sobreviver e qual sistema consegue informar o compromisso já assumido. A seguir vamos aprender a seguir uma tentativa sem confundi-la com a identidade comercial que sobrevive a todas elas.

---

[Cancelar também é uma operação](12%20-%20Cancelar%20tamb%C3%A9m%20%C3%A9%20uma%20opera%C3%A7%C3%A3o.md) · [Sumário](Sum%C3%A1rio.md) · [O caminho da solicitação no Aspire](14%20-%20O%20caminho%20da%20solicita%C3%A7%C3%A3o%20no%20Aspire.md)
