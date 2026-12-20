# 16. A balança fala em segundos

O relógio da balança registrou 1.801 segundos. A ficha do caixa só aceita minutos inteiros. Quem fica responsável pelo segundo que sobrou?

Se dividirmos o número por 60 e descartarmos o resto, a permanência cairá na faixa gratuita. O erro entra pela fronteira entre equipes, antes de a política de preço executar. Uma camada de tradução protege o significado de um lado das convenções do outro. Costuma ser chamada de camada anticorrupção.

O recibo externo carrega um código, uma duração e a unidade declarada. O adaptador aceita segundos dentro de um dia. Somar 59 antes da divisão implementa a decisão de contar qualquer minuto iniciado. Mantemos essa decisão separada do arredondamento de blocos porque os contratos podem mudar em datas diferentes.

### Arquivo `aulas/16Traducao.cs`

```csharp
public record Recibo(string Codigo,int Duracao,string Unidade);

public sealed class Traducao() : Etapa(16, "31", "30")
{
    public static Conta Adaptar(Recibo r, bool truncar = false)
    {
        if (r.Unidade != "s" || r.Duracao is < 0 or > 86400)
            throw new ArgumentException("recibo inválido");
        return new Conta(r.Codigo,(r.Duracao+(truncar ? 0 : 59))/60);
    }

    public override Task<string> Medir(Mesa mesa, bool risco)
    {
        var msg = new Recibo("L16",1801,"s");
        var conta = Adaptar(msg,risco);
        return Task.FromResult(conta.Minutos.ToString());
    }
}
```

## Na bancada

O minuto calculado é 31. Truncar dá 30. Se o leitor do equipamento começar a enviar milissegundos, rejeitar a unidade permite investigar antes de cobrar. Um valor numericamente plausível expresso na unidade errada pode atravessar uma simples checagem de intervalo.

```bash
docker compose run --rm -T dev bash montar aula 16
docker compose run --rm -T dev bash montar erro 16
docker compose run --rm -T dev bash montar aula 16
```

```text
16 OK | 31 | alvo 31
16 DIVERGIU | 30 | alvo 31
16 OK | 31 | alvo 31
```

Com o atalho, rode `./m aula 16`, depois `./m erro 16` (saída 42) e novamente `./m aula 16`.

## Agora é com você

Com 3.600 e 3.601 segundos, percorra os dois arredondamentos até chegar aos centavos.

## Uma forma de conferir

As durações viram 60 e 61 minutos. Depois da franquia sobram 30 e 31, cobrados como um e dois blocos. A diferença de um segundo corresponde a 1250 centavos. Confirme esse limite com quem responde pelo contrato antes de automatizá-lo.

[Onde traduzir entre dois modelos](https://learn.microsoft.com/pt-br/azure/architecture/patterns/anti-corruption-layer)

---

[A conta que só nasce depois da saída](15%20-%20A%20conta%20que%20s%C3%B3%20nasce%20depois%20da%20sa%C3%ADda.md) · [Sumário](Sum%C3%A1rio.md) · [Quem deve saber da saída](17%20-%20Quem%20deve%20saber%20da%20sa%C3%ADda.md)
