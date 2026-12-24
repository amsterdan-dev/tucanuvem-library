# 7. O recibo que não chegou

A cliente pediu a poltrona 3. O guichê perdeu a conexão antes de mostrar o recibo. Lia abre outra tela e vê a cadeira ocupada. Pela própria cliente? Por alguém do outro guichê? O desenho de uma cadeira ocupada cabe nas duas histórias.

Se a primeira venda foi gravada, tentar uma nova compra e mostrar apenas “lugar ocupado” faria a cliente ir embora sem o ingresso que já reservou. Precisamos poder perguntar pelo resultado daquele pedido.

Combinemos um protocolo. Antes de enviar, o cliente cria e guarda a chave da operação junto com o pedido. Para tentar **a mesma coisa**, reenvia os mesmos dados à mesma sessão. A API devolve o recibo original. Mudar lugar, alvo ou versão esperada exige uma nova decisão do cliente.

![Na mesma sessão, procure a operação. Se já existe e o pedido confere, devolva o recibo. Se o pedido mudou, recuse. Se não existe, avalie a venda.](imagens/segunda-via.png)

## Dois caminhos para o mesmo resultado

**Em `src/Api/Bilheteria.cs`, substitua**

```csharp
    {
        var fatos = await banco.Listar(id, ct);
        var fato = Escrita.Repor(fatos).Decidir(pedido);
        if (fato is null) return null;
        if (!await banco.Adicionar(id, fato, ct)) return null;
        return fato.Recibo;
    }
}
```

**Por**

```csharp
    {
        var fatos = await banco.Listar(id, ct);
        var anterior = fatos.SingleOrDefault(f => f.Operacao == pedido.Operacao);
        if (anterior is not null)
        {
            Escrita.Repor(fatos.TakeWhile(f => f.Versao <= anterior.Versao));
            return Confirmar(anterior, pedido);
        }

        var fato = Escrita.Repor(fatos).Decidir(pedido);
        if (fato is null) return null;
        if (await banco.Adicionar(id, fato, ct)) return fato.Recibo;

        var atual = await banco.Listar(id, ct);
        var vencedor = atual.SingleOrDefault(f => f.Operacao == pedido.Operacao);
        if (vencedor is null) return null;
        Escrita.Repor(atual.TakeWhile(f => f.Versao <= vencedor.Versao));
        return Confirmar(vencedor, pedido);
    }

    private static Recibo? Confirmar(Fato? f, Pedido p)
    {
        if (f is null) return null;
        var original = new Pedido(f.Operacao, f.Lugar, f.Versao - 1, f.Cancelada);
        return original == p ? f.Recibo : null;
    }
}
```

Primeiro procuramos a chave entre os fatos aceitos. Antes de devolver uma segunda via, conferimos o histórico até a versão do recibo. Isso vale também quando outro guichê acabou de ganhar a disputa. Um cancelamento gravado com a compra errada não vira prova só porque o pedido recebido repete os mesmos campos. A conferência custa uma passagem pelo trecho correspondente da lista já carregada. Na aula 12 criaremos esse defeito no banco de testes. Só depois vale comparar o estado atual com a expectativa. A reserva da versão 1 pode ter sido cancelada na versão 2 e mesmo assim precisamos responder à repetição original com o recibo 1. Esse papel confirma o que aconteceu à operação. Para saber se a cadeira continua ocupada, consulte a sessão.

Há ainda o caso de duas tentativas que começam juntas. As duas leituras podem vir vazias. Quem perder a inserção faz uma nova consulta. No [isolamento Read Committed](https://www.postgresql.org/docs/18/transaction-iso.html), um novo comando pode enxergar uma transação concorrente que já confirmou a mudança. A nova leitura permite reconhecer a chave vencedora.

Reconstruímos `Esperada` subtraindo um da versão do fato. Isso só funciona pelo acordo de um evento por comando, com comparação exata da versão. Se amanhã um comando gerar vários eventos, guarde uma representação estável do pedido e o resultado na mesma transação. Aqui recusas não consomem a chave. Um pedido recusado por esperar a versão 1 pode ser aceito depois que o fluxo chegar a 1.

O número da operação vale dentro de uma sessão. Experimente reutilizá-lo amanhã. A sessão de hoje já vendeu os lugares 3 e 4. Na sessão de amanhã, o mesmo número pede o lugar 1. Os dois recibos dessa operação podem dizer versão 1. Para saber a qual compra cada um se refere, guarde também a sessão. As duas listas de lugares livres permitem conferir se uma venda interferiu na outra.

Uma segunda via pressupõe eventos que conseguimos ler. `Banco.Listar` decodifica todas as linhas da sessão antes de procurar a operação. Mesmo uma linha posterior com formato desconhecido ou identificador vazio interrompe essa leitura. Quando a lista é legível, `Repor` confere as regras de negócio até a versão do recibo pedido.

**Arquivo `tests/Checks/RepeticaoTests.cs`**

```csharp
using Xunit;

public class RepeticaoTests
{
    private readonly Guid id = Guid.NewGuid();
    private readonly Pedido p = new(Guid.NewGuid(), 3, 0);

    [Fact]
    public async Task DepoisDeLiberar()
    {
        var ct = TestContext.Current.CancellationToken;
        await using var fonte = Banco.Abrir("provas");
        var banco = new Banco(fonte);
        var loja = new Bilheteria(banco);
        var liberar = new Pedido(Guid.NewGuid(), 3, 1, p.Operacao);
        var r = await loja.Executar(id, p, ct);
        Assert.NotNull(r);
        var s = await loja.Executar(id, liberar, ct);
        Assert.NotNull(s);
        Assert.Equal(r, await loja.Executar(id, p, ct));
        Assert.Equal(s, await loja.Executar(id, liberar, ct));
        Assert.Equal(2, (await banco.Listar(id, ct)).Count);
        Assert.Contains(3, (await loja.Ver(id, ct)).Livres);

        var nova = new Pedido(Guid.NewGuid(), 3, 2);
        Assert.Equal(new Recibo(nova.Operacao, 3), await loja.Executar(id, nova, ct));
        var outro = new Bilheteria(new Banco(fonte));
        Assert.Equal(r, await outro.Executar(id, p, ct));
        Assert.Equal(s, await outro.Executar(id, liberar, ct));
        Assert.Null(await outro.Executar(id, liberar with { Cancelar = nova.Operacao }, ct));
        Assert.DoesNotContain(3, (await outro.Ver(id, ct)).Livres);
        var fatos = await banco.Listar(id, ct);
        Assert.Equal(3, fatos.Count);
        Assert.Equal(nova.Operacao, fatos.Last().Operacao);
    }

    [Fact]
    public async Task CorpoAlterado()
    {
        var ct = TestContext.Current.CancellationToken;
        await using var fonte = Banco.Abrir("provas");
        var loja = new Bilheteria(new Banco(fonte));
        await loja.Executar(id, p, ct);
        Assert.Null(await loja.Executar(id, p with { Lugar = 4 }, ct));
        Assert.Null(await loja.Executar(id, p with { Esperada = 1 }, ct));
        Assert.Null(await loja.Executar(id, p with { Cancelar = Guid.NewGuid() }, ct));
    }

    [Fact]
    public async Task Gemeos()
    {
        var ct = TestContext.Current.CancellationToken;
        await using var fonte = Banco.Abrir("provas");
        var banco = new Banco(fonte);
        var loja = new Bilheteria(banco);
        var respostas = await Task.WhenAll(
            Enumerable.Range(1, 8).Select(_ => loja.Executar(id, p, ct)));
        Assert.All(respostas, r => Assert.Equal(new Recibo(p.Operacao, 1), r));
        Assert.Single(await banco.Listar(id, ct));
    }

    [Fact]
    public async Task RecusaNaoConsomeChave()
    {
        var ct = TestContext.Current.CancellationToken;
        await using var fonte = Banco.Abrir("provas");
        var loja = new Bilheteria(new Banco(fonte));
        var depois = new Pedido(Guid.NewGuid(), 4, 1);
        Assert.Null(await loja.Executar(id, depois, ct));
        await loja.Executar(id, p, ct);
        Assert.NotNull(await loja.Executar(id, depois, ct));

        var outra = Guid.NewGuid();
        var outroLugar = p with { Lugar = 1 };
        var outraVia = await loja.Executar(outra, outroLugar, ct);
        Assert.Equal(new Recibo(p.Operacao, 1), outraVia);
        Assert.Equal(outraVia, await loja.Executar(outra, outroLugar, ct));
        Assert.Equal(new Recibo(p.Operacao, 1), await loja.Executar(id, p, ct));
        var primeiraSessao = await loja.Ver(id, ct);
        var segundaSessao = await loja.Ver(outra, ct);
        Assert.Equal([1, 2], primeiraSessao.Livres);
        Assert.Equal([2, 3, 4], segundaSessao.Livres);
    }
}
```

```bash
# Máquina
./m only RepeticaoTests
./m test
```

Espere trinta aprovações. Oito requisições idênticas devem receber o mesmo recibo. Só uma linha representa a venda.

## O recibo continua valendo como ingresso?

Siga `DepoisDeLiberar` com um papel. Chame a primeira reserva de A, o cancelamento de B e a segunda reserva de C. Dobre o papel depois de cada linha. Na parte visível, marque quem pode se sentar agora.

| Operação aceita | Posição na história | Poltrona 3 |
| --- | --- | --- |
| A reserva | 1 | Reservada por A |
| B cancela A | 2 | Livre |
| C reserva | 3 | Reservada por C |

Outro guichê recebe novamente A. Precisa devolver o recibo 1. Recebe B e devolve o recibo 2. Nenhum dos dois pedidos acrescenta uma linha. Para saber se A ainda dá direito à cadeira, leia também o cancelamento. Um comprovante de venda não resolve o controle de entrada.

Agora mantenha o número de B e troque só o alvo de A para C. Responder com o recibo de B faria o atendente acreditar que cancelou C. É por isso que conferimos `Cancelar` mesmo quando o lugar, a operação e a versão esperada coincidem. O último fato ainda precisa pertencer a C.

## Rode a API de verdade

```bash
# Máquina A
docker compose exec dev env StaticWebAssetsEnabled=false DOTNET_WATCH_SUPPRESS_BROWSER_REFRESH=1 dotnet watch --project src/Api run --no-launch-profile -- --urls http://0.0.0.0:5600
```

O prefixo `env` configura apenas o processo de desenvolvimento. Como esta API só fornece JSON, dispensamos recursos estáticos e a atualização automática de páginas no navegador. Isso evita um aviso do SDK ao buscar o manifesto de arquivos estáticos no Linux. A recarga de código C# continua ativa.

Aguarde a mensagem de escuta. Abra outro terminal na pasta.

```bash
# Máquina B
./m shell
```

```bash
# dev
id=$(cat /proc/sys/kernel/random/uuid)
op=$(cat /proc/sys/kernel/random/uuid)
url="http://localhost:5600/sessoes/$id"
curl -fsS "$url" | jq
```

Confira os quatro lugares. Com o servidor ligado, altere temporariamente `Range(1, 4)` em `Consulta.cs` para `Range(1, 5)`. Salve, aguarde o recarregamento e repita o `curl`. Você vê cinco lugares, embora o escritor continue rejeitando o 5. Restaure o 4 e confirme o resultado antes de prosseguir.

```bash
# dev, no mesmo shell
for tentativa in 1 2; do
    curl -fsS --json "{\"operacao\":\"$op\",\"lugar\":3,\"esperada\":0}" "$url/comandos" | jq
done
curl -fsS "$url" | jq
exit
```

Os dois recibos têm a mesma operação e versão 1. O mapa perdeu um único lugar. Encerre a API em A com Ctrl+C. Agora adicione o atalho.

**Em `m`, substitua**

```bash
        [ "$#" -eq 1 ] || { echo 'Informe uma classe de teste' >&2; exit 2; }
        dev dotnet test --project tests/Checks --filter-class "$1" --minimum-expected-tests 1 ;;
    help|-h|--help)
        cat <<'HELP'
```

**Por**

```bash
        [ "$#" -eq 1 ] || { echo 'Informe uma classe de teste' >&2; exit 2; }
        dev dotnet test --project tests/Checks --filter-class "$1" --minimum-expected-tests 1 ;;
    watch) fixed "$@"; dev env StaticWebAssetsEnabled=false DOTNET_WATCH_SUPPRESS_BROWSER_REFRESH=1 dotnet watch --project src/Api run --no-launch-profile -- --urls http://0.0.0.0:5600 ;;
    help|-h|--help)
        cat <<'HELP'
```

**Em `m`, substitua**

```bash
  test [opções]       Executar a suíte em dev
  only Classe         Executar uma classe e exigir pelo menos um teste
HELP
        ;;
```

**Por**

```bash
  test [opções]       Executar a suíte em dev
  only Classe         Executar uma classe e exigir pelo menos um teste
  watch               Recarregar a API na porta 5600
HELP
        ;;
```

```bash
# Máquina A
./m watch
```

Se aparecer “address already in use”, confira se a execução anterior terminou. Pare a API antes das próximas compilações. O arquivo de símbolos `src/Api/bin/Debug/net10.0/Api.pdb` fica na pasta compartilhada para quem quiser investigar o código com um depurador compatível.

**Experimente.** Em `Confirmar`, compare apenas as operações. `CorpoAlterado` mostra o risco de prometer o lugar 4 com um recibo do 3. Restaure a comparação do pedido completo.

**A seguir** · [8. O mapa que mente por alguns segundos](08%20-%20O%20mapa%20que%20mente%20por%20alguns%20segundos.md)
