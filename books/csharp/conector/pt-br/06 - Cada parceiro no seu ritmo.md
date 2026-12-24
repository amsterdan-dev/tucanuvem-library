# 6. Cada parceiro no seu ritmo

A primeira loja quer continuar imprimindo o mesmo recibo. Outra rede quer somar vários estabelecimentos sem perder um centavo e quer receber a moeda junto do valor. Se trocarmos o inteiro antigo por um objeto, o programa que já está instalado vai entender?

## Escolha onde dividir o caminho

A versão antiga promete um inteiro de 32 bits. O maior positivo cabe em 2.147.483.647 centavos. A nova representação precisa ir além. Mudar o tipo no mesmo endereço quebraria o código da loja. Vamos manter duas portas de consulta e uma conta de referência para o período em que elas se sobrepõem.

![Os adaptadores de v1 e v2 representam o mesmo fechamento para Go e TypeScript. Ambos devem recuperar 790 centavos.](imagens/contratos.png)

Abra `contratos/v2.json`. A operação `consultarExtrato` usa `/v2/relatorios/{id}`. A resposta exige `id` e `valor`. Desça até o modelo `Valor` e compare a regra abaixo com a descrição antiga.

```json
{
  "unidadesMenores": {
    "type": "string",
    "pattern": "^[0-9]+$",
    "description": "Centavos confirmados em base dez."
  },
  "moeda": {
    "type": "string",
    "enum": ["BRL"]
  }
}
```

O modelo externo exige ambos os campos. Escolhemos uma sequência decimal de dígitos e hoje só aceitamos BRL. Uma moeda nova pode ter outra quantidade de casas. Débitos também exigiriam sinal. Antes de ampliar o acordo, decida como cada consumidor vai lidar com essas possibilidades.

## Force o limite que interessa

O [RFC 8259, seção 6](https://www.rfc-editor.org/rfc/rfc8259.html#section-6) discute a interoperabilidade de números JSON. Um consumidor que representa inteiros com ponto flutuante de precisão dupla consegue distinguir os inteiros consecutivos até determinada faixa. Em torno de 2 elevado a 53, dois valores vizinhos podem virar o mesmo. Converter o número arredondado em texto depois preserva o erro.

Em `clientes/painel.ts`, veja como o [cliente gerado para TypeScript](https://openapi-generator.tech/docs/generators/typescript-fetch/) traz o texto até o código da rede. Validamos os dígitos antes de usar `BigInt`. Observe também que mantemos a unidade no resultado comparado pelo teste.

```typescript
import {Configuration, DefaultApi} from "./sdk/index"
declare const process: {argv: string[]}

async function fechar() {
    const cliente = new DefaultApi(new Configuration({basePath:process.argv[2]}))
    const dados = await cliente.consultarExtrato({id:7}, {signal:AbortSignal.timeout(5000)})
    if (dados.id !== 7 || dados.valor.moeda !== "BRL" ||
        typeof dados.valor.unidadesMenores !== "string" || !/^[0-9]+$/.test(dados.valor.unidadesMenores))
        throw new Error("extrato inválido")
    console.log(dados.valor.moeda + " " + BigInt(dados.valor.unidadesMenores))
}
fechar().catch(erro => { throw erro })
```

Se o servidor enviar `790` em vez de `"790"`, o teste da expressão regular sozinho aprova os dois. O JavaScript converte o número em texto antes de procurar os dígitos. A anotação do TypeScript desaparece ao compilar. Por isso o painel verifica primeiro o tipo que de fato chegou. Com um valor acima do limite seguro, a conversão tardia já pode ter perdido centavos.

## Teste a interseção e depois a diferença

Em `aulas/06.cs` inicie os dois clientes contra a mesma aplicação com as duas versões. Compare a resposta de cada um com o valor no papel. Depois abra uma segunda aplicação com um relatório sintético que só faz sentido para a versão nova. O número escolhido é enorme de propósito. Ele separa dois caminhos de conversão que pareceriam iguais em milhares de pedidos cotidianos.

```csharp
static partial class Conector
{
    static void VersaoDois(WebApplication app, long total, bool arredondar = false)
    {
        app.MapGet("/v2/relatorios/{id}", (int id) =>
        {
            if (id != 7) return Results.NotFound();
            long valor = arredondar ? (long)(double)total : total;
            return Results.Ok(new { id, valor = new {
                unidadesMenores = valor.ToString(CultureInfo.InvariantCulture), moeda = "BRL"
            }});
        });
    }

    static async Task ConferirPares(string url)
    {
        var dupla = await Task.WhenAll(Executar("caixa", url), Executar("node", url));
        Console.WriteLine($"Go={dupla[0]} TypeScript={dupla[1]}");
        if (dupla.Any(x => x != (0, "BRL 790"))) throw new Exception("migração alterou o caixa");
    }

    public static async Task Aula06(bool erro, string[] args)
    {
        await using var app = Servidor();
        VersaoUm(app);
        VersaoDois(app, Diario.Where(v => v.Confirmada).Sum(v => (long)v.Centavos));
        using var http = await Cliente(app);
        await ConferirPares(app.Urls.Single());
        await using var grande = Servidor();
        VersaoDois(grande, 9_007_199_254_740_993L, erro);
        using var limite = await Cliente(grande);
        var leitura = await Executar("node", grande.Urls.Single());
        Console.WriteLine($"extra={leitura}");
        if (leitura.Codigo != 0 || (erro && leitura.Saida != "BRL 9007199254740992"))
            throw new Exception("resposta inesperada no teste de precisão");
        Exigir(leitura == (0, "BRL 9007199254740993"), "precisão perdida");
    }
}
```

```bash
docker compose run --rm -T dev bash montar 06 aula
docker compose run --rm -T dev bash montar 06 erro

./m aula 06
./m erro 06
docker compose run --rm -T dev bash validar 06
```

Para testar o diagnóstico em uma cópia, troque `valor.ToString(CultureInfo.InvariantCulture)` por `valor` na montagem da resposta v2. Execute `./m aula 06`. O painel recusa o número no lugar do texto e o processo termina com erro. Procure `extrato inválido`. Restaure a conversão, repita `./m aula 06` e só então compare com `./m erro 06`.

O valor 9.007.199.254.740.993 virou 9.007.199.254.740.992 no defeito. As duas respostas continham apenas dígitos. Antes de atribuir a perda à conversão, confirme que o processo terminou com código zero e imprimiu exatamente o valor vizinho. Se o cliente sequer conseguiu consultar a API, a prova de arredondamento ainda não aconteceu. Na primeira aplicação, os dois programas continuaram imprimindo `BRL 790` em ambas as execuções. A proteção do antigo e a capacidade adicional do novo exigem exemplos diferentes.

## O custo de manter dois caminhos

As duas consultas do laboratório calculam o mesmo total com expressões próximas. Ao extrair a regra compartilhada, preserve o teste independente do capítulo 4. Uma única regra errada poderia fazer os clientes concordarem entre si e discordarem do caixa. Antes de levar a nova escala ao cliente antigo, defina como recusar um valor fora da faixa. Silenciar o estouro ou truncar o valor quebraria a promessa.

**Transferência.** Um sistema de medidas passa de metros inteiros para milímetros. É suficiente multiplicar tudo por mil e preservar o nome do campo?

**Resposta.** O leitor antigo continuaria mostrando o número como metros. Preserve a interpretação original, indique a unidade nova explicitamente e verifique uma medida que exija a nova precisão. O passo seguinte é avisar a loja sobre o prazo de migração sem cortar seu acesso hoje.

---

[Duas vendas no mesmo instante](05%20-%20Dois%20fechamentos%20no%20mesmo%20instante.md) · [Sumário](Sum%C3%A1rio.md) · [O último dia da versão antiga](07%20-%20O%20%C3%BAltimo%20dia%20da%20vers%C3%A3o%20antiga.md)
