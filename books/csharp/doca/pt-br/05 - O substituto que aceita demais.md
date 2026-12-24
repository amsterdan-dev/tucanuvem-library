# 5. O substituto que aceita demais

Durante uma manutenção do banco, os testes do importador passaram em milissegundos. Na segunda-feira, o banco recusou a carga CX7 que constava em duas horas diferentes. O substituto rápido tinha guardado apenas as horas.

Uma interface obriga os dois lados a aceitar os mesmos tipos. A garantia sobre o segundo pedido precisa de exemplos observáveis. Chamamos de teste de contrato o que aplica os mesmos estímulos a implementações diferentes e cobra o mesmo efeito.

Em memória, a lista verifica tanto a hora quanto a carga. O bloqueio envolve busca e inclusão. Um bloqueio em cada processo não coordenaria duas cópias do serviço, por isso este adaptador serve como instrumento de estudo. No SQL, a decisão pertence às chaves. Compare a sequência dos resultados antes de perguntar quanto tempo cada caminho leva.

### Arquivo `aulas/05Contrato.cs`

```csharp
public sealed class AgendaMemoria : IAgenda
{
    private readonly List<Pedido> itens = [];
    public Task<bool> Tentar(Pedido pedido)
    {
        lock (itens)
        {
            if (itens.Any(p => p.Hora == pedido.Hora || p.Carga == pedido.Carga))
                return Task.FromResult(false);
            itens.Add(pedido);
            return Task.FromResult(true);
        }
    }
}

public sealed class Contrato() : Etapa(5, "201,409", "201,201")
{
    public override async Task<string> Medir(Mesa mesa, bool risco)
    {
        IAgenda memoria = new AgendaMemoria();
        var casos = new[] { new Programar(memoria), new Programar(new AgendaSql(mesa.Db)) };
        var provas = new List<string>();
        foreach (var caso in casos)
        {
            Mesa.Exigir(await caso.Executar(new Pedido(7, "CX7", "Lua\0Sul")) == 400,
                "empresa com caractere nulo");
            var a = await caso.Executar(new Pedido(7, "CX7", "Lua"));
            Mesa.Exigir(await caso.Executar(new Pedido(7,"VIZ7","Sul")) == 409,
                "dois caminhões na mesma hora");
            var b = await caso.Executar(new Pedido(8, risco ? "CX8" : "CX7", "Mar"));
            provas.Add($"{a},{b}");
        }
        Mesa.Exigir(provas.Distinct().Count() == 1, "adaptadores diferentes");
        return provas[0];
    }
}
```

## Antes de conferir

Antes de comparar os pares, a empresa com `\0` deve receber 400 nos dois caminhos. A reserva válida que vem depois ocupa a hora 7. Quando outra carga pede essa mesma hora, exigimos 409. Remova apenas a comparação de hora da lista em uma cópia e preveja qual controle vai parar. Restaure a condição. O segundo pedido do par impresso pede a hora 8 com a mesma carga. Na variação CX8 tem outra identidade. `Distinct` observa as duas implementações. Se você retirar da lista a comparação de carga, a mensagem será `adaptadores diferentes` e o ensaio parará antes da linha final.

```bash
docker compose run --rm -T dev bash montar aula 05
docker compose run --rm -T dev bash montar erro 05
docker compose run --rm -T dev bash montar aula 05
```

```text
05 OK | 201,409 | alvo 201,409
05 DIVERGIU | 201,201 | alvo 201,409
05 OK | 201,409 | alvo 201,409
```

Com o atalho, rode `./m aula 05`, depois `./m erro 05` (saída 42) e novamente `./m aula 05`.

## Agora é com você

Os dois adaptadores aceitam os textos CX7 e cx7 como diferentes. Quem decide se o teste deve continuar aceitando isso?

## Uma forma de conferir

Pergunte ao emissor dos códigos se a caixa identifica cargas diferentes. Se a resposta for negativa, normalize antes de chamar a porta e defenda a mesma regra no índice de produção. Acrescente o par ao contrato. Dois resultados iguais ainda podem estar igualmente errados.

[Como a Microsoft separa núcleo e infraestrutura](https://learn.microsoft.com/pt-br/dotnet/architecture/modern-web-apps-azure/common-web-application-architectures) · [Conflitos de inserção no PostgreSQL](https://www.postgresql.org/docs/18/sql-insert.html)

---

[Uma segunda porta de entrada](04%20-%20Uma%20segunda%20porta%20de%20entrada.md) · [Sumário](Sum%C3%A1rio.md) · [O recibo se perdeu na estrada](06%20-%20O%20recibo%20se%20perdeu%20na%20estrada.md)
