# 25. Um intervalo antes de bater outra vez

Durante a troca do programa de preços, duas chamadas falham. Outros operadores continuam apertando o botão. Insistir agora pode consumir a capacidade que o serviço precisa para voltar.

Um disjuntor observa falhas consecutivas e suspende chamadas por algum tempo. Uma repetição tenta recuperar um pedido. Um disjuntor limita o conjunto de pedidos que chegará à dependência. Aqui usamos um relógio fornecido pelo ensaio para discutir os limites sem esperar de verdade.

Em 0 ocorre a primeira falha. Em 1, a segunda fixa liberação em 11. Em 2 o circuito devolve bloqueado sem invocar a função. Em 30 o serviço fictício volta e o contador zera. A resposta bloqueada precisa ser distinguida de falha remota nas métricas. Apenas a segunda consumiu tempo do vizinho.

### Arquivo `aulas/25Disjuntor.cs`

```csharp
public sealed class Circuito
{
    private int falhas;
    private int liberar;
    public async Task<string> Executar(int segundo,Func<Task<int?>> chamar)
    {
        if (segundo < liberar) return "bloqueado";
        var valor = await chamar();
        if (valor.HasValue)
        {
            falhas = 0;
            return valor.Value.ToString();
        }
        if (++falhas >= 2) liberar = segundo+10;
        return "falha";
    }
}

public sealed class Disjuntor() : Etapa(25, "falha,falha,bloqueado,1250", "falha,falha,falha,1250")
{
    public override async Task<string> Medir(Mesa mesa, bool risco)
    {
        var d = new Circuito();
        var lista = new List<string>();
        foreach (var segundo in new[]{0,1,risco?12:2,30})
            lista.Add(await d.Executar(segundo,() => Task.FromResult<int?>(segundo==30 ? 1250 : null)));
        return string.Join(",",lista);
    }
}
```

## Antes de conferir

Mova a terceira chamada para 12. O bloqueio expirou e aparece outra falha, que prolonga a pausa até 22. O modelo funciona em sequência. Ele não limita quantos pedidos de sondagem sairão ao mesmo tempo quando o relógio atingir a fronteira.

```bash
docker compose run --rm -T dev bash montar aula 25
docker compose run --rm -T dev bash montar erro 25
docker compose run --rm -T dev bash montar aula 25
```

```text
25 OK | falha,falha,bloqueado,1250 | alvo falha,falha,bloqueado,1250
25 DIVERGIU | falha,falha,falha,1250 | alvo falha,falha,bloqueado,1250
25 OK | falha,falha,bloqueado,1250 | alvo falha,falha,bloqueado,1250
```

Com o atalho, rode `./m aula 25`, depois `./m erro 25` (saída 42) e novamente `./m aula 25`.

## Agora é com você

Se cem clientes estiverem esperando no segundo 11, o que acrescentaria ao modelo antes de utilizá-lo num serviço concorrente?

## Uma forma de conferir

Permita poucas sondagens durante a meia abertura e coordene a transição com acesso seguro ao estado. Conte separadamente cancelamento pelo usuário, rejeição comercial e falha transitória. Uma política de resiliência mantida e testada costuma ser melhor investimento do que expandir este desenho mínimo.

[Quando interromper chamadas a uma dependência](https://learn.microsoft.com/pt-br/azure/architecture/patterns/circuit-breaker)

---

[O preço atravessa uma fronteira](24%20-%20O%20pre%C3%A7o%20atravessa%20uma%20fronteira.md) · [Sumário](Sum%C3%A1rio.md) · [O preço volta para dentro](26%20-%20O%20pre%C3%A7o%20volta%20para%20dentro.md)
