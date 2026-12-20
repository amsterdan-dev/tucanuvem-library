# 20. Dez milhões antes da abertura

Faltam poucos minutos para a abertura. Ana recebe duas mensagens. A primeira diz “dez milhões de linhas”. A segunda diz “dez milhões de decisões”. Se a segunda oferta tiver sido gravada por um centavo, as mensagens continuarão verdadeiras?

Volte à primeira tabela do livro. Uma linha recusada também merece um lugar na prestação de contas. Agora precisamos provar que cada lugar corresponde ao que veio do fornecedor e que uma interrupção não deixa a feira em dúvida.

## Escreva a condição de abertura

1. A remessa tem uma posição por número, começando em um. O conteúdo é o do gerador acordado, com dez milhões de linhas de 512 bytes.
2. Depois da parada, o recibo e o número de posições visíveis por outra conexão coincidem com o limite que escolhemos.
3. Ao final há dez milhões de posições distintas no intervalo certo. Preço, saldo e decisão de cada posição conferem com uma conta independente.
4. A aplicação opera dentro de 512 MiB, com duas CPUs lógicas disponíveis. O servidor de banco tem orçamento separado.

Em `aulas/20.cs`, escreva primeiro a consulta que procura uma divergência. Se ela reutilizasse `Ler` e `Valida`, poderia repetir o defeito investigado. Aqui o banco reconstrói o que deveria existir a partir do número da posição. O domínio sintético nos dá essa vantagem. Em uma remessa real, teríamos de preservar a fonte ou um manifesto de conferência independente.

```csharp
static partial class Esteira
{
    static async Task<long> Divergencias(NpgsqlConnection db, int linhas)
    {
        const string sql = """
            SELECT count(*) FROM ofertas WHERE feira=20 AND (
                numero NOT BETWEEN 1 AND $1 OR saldo <> numero % 11
                OR centavos <> CASE WHEN numero % 997 = 0 THEN -1 ELSE 100 + numero % 900 END
                OR aceita <> (numero % 997 <> 0))
            """;
        await using var cmd = new NpgsqlCommand(sql, db);
        cmd.Parameters.AddWithValue(linhas);
        return (long)(await cmd.ExecuteScalarAsync())!;
    }

    static async Task<string[]> Versoes(NpgsqlConnection db)
    {
        await using var cmd = new NpgsqlCommand(
            "SELECT array_agg(xmin::text ORDER BY numero) FROM ofertas WHERE feira=20", db);
        return (string[])(await cmd.ExecuteScalarAsync())!;
    }

    static async Task Retomar(NpgsqlConnection db, string caminho, string origem)
    {
        await using var fonte = File.OpenRead(caminho);
        var atual = await System.Security.Cryptography.SHA256.HashDataAsync(fonte);
        if (Convert.ToHexString(atual) != origem) throw new InvalidDataException("arquivo trocado");
        fonte.Position = 0;
        using var entrada = new StreamReader(fonte);
        await Importar(db, 20, origem, entrada, default);
    }

    public static async Task Aula20(bool erro, string[] args)
    {
        await using var db = await Abrir();
        await Preparar(db);
        int n = args.Contains("escala") ? 10_000_000 : Tamanho * 3 + 5;
        string caminho = Path.Combine(Pasta, "feira.txt");
        string origem = await CriarArquivo(caminho, n);
        using var pedido = new CancellationTokenSource();
        int limite = n == 10_000_000 ? 1_048_576 : Tamanho;
        bool cancelou = false;
        var tempo = Stopwatch.StartNew();
        var parada = new Stopwatch();
        try
        {
            using var entrada = File.OpenText(caminho);
            await Importar(db, 20, origem, entrada, pedido.Token, marco =>
            {
                if (marco == limite) { parada.Start(); pedido.Cancel(); }
            });
        }
        catch (OperationCanceledException) when (pedido.IsCancellationRequested) { cancelou = true; }
        parada.Stop();
        await using var novo = await Abrir();
        int inicio = await Ultima(novo, 20, origem);
        if (!cancelou || inicio != limite || await Contar(novo, 20) != limite)
            throw new Exception("parada inconsistente");
        Console.WriteLine($"parou={inicio} cancelamentoMs={parada.Elapsed.TotalMilliseconds:F2}");
        bool curta = n == Tamanho * 3 + 5;
        string[] prefixo = curta ? await Versoes(novo) : [];
        if (curta)
        {
            string troca = Path.Combine(Pasta, "troca.txt");
            File.Copy(caminho, troca, overwrite: true);
            using (var alterado = File.OpenWrite(troca))
            {
                // Após o primeiro separador, mude só o primeiro algarismo do preço.
                alterado.Position = 512L * inicio + (inicio + 1).ToString().Length + 1;
                alterado.WriteByte((byte)'9');
            }
            try { await Retomar(novo, troca, origem); throw new Exception("aceitou troca"); }
            catch (InvalidDataException e) when (e.Message == "arquivo trocado") {}
            if (await Ultima(novo, 20, origem) != inicio || await Contar(novo, 20) != inicio)
                throw new Exception("gravou a troca");
            Console.WriteLine("troca recusada sem avançar");
        }
        await Retomar(novo, caminho, origem);
        tempo.Stop();
        if (curta)
        {
            var completada = await Versoes(novo);
            if (!prefixo.SequenceEqual(completada.Take(inicio)))
                throw new Exception("prefixo regravado");
            await Retomar(novo, caminho, origem);
            if (!Enumerable.SequenceEqual(completada, await Versoes(novo)))
                throw new Exception("repetição regravou ofertas");
            Console.WriteLine("prefixo preservado e repetição sem regravação");
        }
        using var processo = Process.GetCurrentProcess();
        Console.WriteLine($"segundos={tempo.Elapsed.TotalSeconds:F2} linhas/s={n / tempo.Elapsed.TotalSeconds:F0} " +
                          $"picoMiB={processo.PeakWorkingSet64 >> 20}");
        if (erro)
        {
            await using var adulterar = new NpgsqlCommand(
                "UPDATE ofertas SET centavos=1 WHERE feira=20 AND numero=2", novo);
            await adulterar.ExecuteNonQueryAsync();
        }
        long total = await Contar(novo, 20);
        int ultima = await Ultima(novo, 20, origem);
        long diferentes = await Divergencias(novo, n);
        Console.WriteLine($"linhas={total} marco={ultima} divergências={diferentes}");
        if (ultima != n || total != n) throw new Exception("registro ausente");
        Exigir(diferentes == 0, "conteúdo adulterado");
    }
}
```

## Ensaie antes de aumentar o volume

```bash
docker compose run --rm -T dev bash montar 20 aula
docker compose run --rm -T dev bash montar 20 erro

./m aula 20
./m erro 20
docker compose run --rm -T dev bash validar 20
```

O caso curto usa 12.293 linhas. A parada ocorre logo após o primeiro lote de 4.096. O pedido de cancelamento parte da própria confirmação, evitando uma corrida contra o relógio. A outra conexão confere a posição durável. O arquivo reabre no início e o leitor pula as posições já confirmadas. Imagine que alguém substitua o arquivo nesse intervalo. A oferta 4.097 custa 597 centavos. Na cópia, ela custa 997. A linha tem o mesmo tamanho e continua no lugar certo. Conferir só a numeração deixaria passar o preço novo.

No ensaio curto, exigimos `troca recusada sem avançar` antes de retomar o original. A leitura da cópia tem de parar com as mesmas 4.096 posições confirmadas. O cálculo percorre o arquivo até o fim. Voltamos ao byte zero da **mesma abertura** para ler o conteúdo conferido. Reabrir pelo nome daria outra oportunidade para a troca. Ainda dependemos de uma fonte que ninguém edite enquanto está aberta. Em um serviço, preserve uma versão imutável desde o recebimento.

Antes de qualquer uma das duas execuções, confira se está no banco descartável desta edição. `Preparar` esvazia as duas tabelas até no teste curto.

A versão defeituosa altera o preço da segunda posição depois da conclusão. O marco e a quantidade continuam iguais. Procure `divergências=1`. A consulta usa a chave primária para excluir duplicatas e flagra qualquer número fora do intervalo. Exatamente N números distintos dentro de 1 até N cobrem o intervalo inteiro. A verificação dos outros campos completa a prova.

### E se ele começar de novo sem avisar?

Imagine apagar as primeiras 4.096 ofertas e reconstruir tudo. A última posição, a soma dos saldos e até os preços poderiam coincidir. Na prova curta, guardamos um sinal a mais. `xmin` identifica a transação que criou a versão daquela linha no PostgreSQL. Ordenamos por posição e comparamos as versões já confirmadas antes e depois da retomada. No reenvio com tudo completo, nenhuma oferta deve ganhar outra versão.

Faça a contraprova só na bancada curta. Chame `await Preparar(db)` dentro de `Retomar`, logo depois de verificar a origem. Espere `prefixo regravado`. Retire a chamada e repita. Essa comparação é local, no mesmo banco e durante o ensaio. Não use `xmin` como recibo permanente nem compare esses valores entre bancos restaurados. A carga grande dispensa os vetores de versões para manter o orçamento de memória.

Ao gerar o arquivo, por que também conferir o comprimento de cada linha? Um registro com 511 bytes seguido de outro com 513 preserva o total de dois registros com 512. A validação de cada linha calcula os bytes sem a quebra e reserva o último para LF.

## Reserve espaço para a feira inteira

A prova grande traz 5.120.000.000 bytes só de entrada. O volume do banco precisa guardar as linhas, o índice e os registros de transação. Deixe uma folga generosa além do tamanho do arquivo. Confira os discos do Docker antes de começar. Use só o banco descartável desta edição. A aula reinicializa as duas tabelas e substitui o arquivo do ensaio. Pare a carga curta e não execute outra aula na mesma bancada durante a prova.

```bash
docker compose run --rm -T dev df -h /home/app/dados
docker compose exec -T db df -h /var/lib/postgresql
docker compose run --rm -T dev cat /sys/fs/cgroup/memory.max
docker compose run --rm -T dev bash montar 20 aula escala
```

O terceiro comando consulta o limite no ambiente Linux com cgroup v2. Nesta bancada respondeu `536870912`. A última chamada também pode ser feita com `./m aula 20 escala`. Escolha uma forma por execução. O programa gera o arquivo, confere o tamanho, calcula a identificação, importa parte dos dados, cancela, retoma e verifica o resultado. O processo pode ficar algum tempo sem escrever no terminal enquanto prepara a entrada.

## Leia uma execução com a nova conferência

| Observação no laboratório | Resultado |
| --- | ---: |
| Marco após interromper | 1.048.576 |
| Tempo entre pedir cancelamento e sair da importação | 8,71 ms |
| Tempo de importação incluindo parada, verificação intermediária e retomada | 206,93 s |
| Vazão sobre as posições finais | 48.326 linhas/s |
| Pico residente do processo .NET | 73 MiB |
| Total e último marco | 10.000.000 |
| Divergências | 0 |

A preparação do arquivo, sua identificação inicial e a conferência SQL final ficaram fora dos 206,93 segundos. Dentro desse intervalo o programa releu os 5.120.000.000 bytes para conferir a origem. A máquina compartilhava recursos com outros testes. Uma medição anterior, sem essa segunda leitura e com outra carga na máquina, levou 40,34 segundos. Podemos atribuir toda a diferença à leitura extra? Para isolar esse custo, teríamos de manter a carga, o arquivo e o ambiente comparáveis e repetir cada cenário. Registre a sua vazão com essa etapa incluída. O ensaio grande dispensa a cópia adulterada do teste curto, mas faz a verificação antes de retomar. O pico é do processo da aplicação. A memória usada pelo PostgreSQL, o cache do sistema e o tempo de baixar imagens exigem outras medidas. A interrupção foi cooperativa logo após confirmar um lote. O teste não corta a energia do banco nem mede o pior tempo possível de cancelamento no meio de uma escrita bloqueada.

Abra uma terceira observação, agora pelo terminal.

```bash
./m sql -c 'SELECT min(numero), max(numero), count(*), count(*) FILTER (WHERE NOT aceita) AS recusas, sum(saldo) FROM ofertas WHERE feira=20'
./m sql -c 'SELECT feira, ultima FROM recibo'
```

No ensaio grande, a primeira posição foi 1, a última foi 10.000.000 e o saldo somou 50.000.005. A cada múltiplo de 997 há um preço negativo, totalizando 10.030 recusas. As 9.989.970 posições restantes passaram. Se o fornecedor esperava que todos os preços fossem aceitos, ainda temos uma conversa a ter com ele. Nenhuma linha ficou sem destino.

## Entregue o plantão

Ana pode aceitar a conferência desta remessa sintética. Para prometer o horário de abertura de todas as lojas faltam a distribuição dos tempos em várias manhãs, concorrência com consultas reais e um orçamento para o banco. O sinal de vida do capítulo anterior é insuficiente para essa promessa. Escreva um parecer separando o que observou, o risco que continua aberto e a próxima decisão que uma medida poderia mudar.

**Última oficina.** Uma transportadora recebe mudanças de endereço. Uma posição substitui outra anterior para a mesma encomenda. Podemos enviar lotes a vários gravadores e usar o maior número confirmado como marco?

**Conferência.** Um lote tardio pode restaurar um endereço antigo e um salto no recibo pode esconder uma faixa inteira. Preserve a ordem por encomenda, controle a versão da alteração e só avance o marco comum sobre um prefixo contínuo de confirmações. Antes de acelerar a escrita, desenhe uma execução em que o segundo lote termina primeiro e prove qual endereço o entregador verá.

Para sair mantendo os dados use `./m down`. Se terminou e deseja descartar **todos os dados desta bancada**, confira primeiro `docker compose ps -a`, o nome do projeto e os dois volumes em `docker compose config --volumes`. Só então use `docker compose down --volumes`. Isso remove o arquivo grande e o banco do projeto selecionado. O material editado na pasta do livro permanece com você.

---

[A demora que a média esconde](19%20-%20A%20demora%20que%20a%20m%C3%A9dia%20esconde.md) · [Sumário](Sum%C3%A1rio.md)
