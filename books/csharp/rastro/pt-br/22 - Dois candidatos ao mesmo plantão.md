# 22. Dois candidatos ao mesmo plantão

A ligação entre postos falhou. A unidade A responde para alguns operadores e B para outros. Ambas querem assumir o despacho. Como evitar duas autorizações simultâneas?

Uma pausa ou um silêncio na rede não provam que o coordenador antigo morreu. A eleição precisa estabelecer autoridade apesar da incerteza. Começamos com um mandato numerado e a regra de um voto por participante por mandato. Exigindo maioria sobre um conjunto fixo, duas vitórias para candidatos diferentes no mesmo mandato exigiriam que pelo menos uma unidade votasse duas vezes.

![As setas sólidas indicam apoios no mandato 7. O eleitor comum recusa um segundo candidato.](imagens/aula22.png)

As setas sólidas indicam apoios no mandato 7. O eleitor comum recusa um segundo candidato.

O eleitor memoriza época e escolha. Um mandato anterior é recusado. Repetir o mesmo pedido de voto é permitido, mas a contagem elimina endereços duplicados. A recebe os votos 0 e 1. B procura 1 e 2. O eleitor 1 preserva sua escolha. B fica com apenas um voto.

### Arquivo `aulas/22Mandato.cs`

```csharp
public sealed class Eleitor
{
    private long epoca=-1;
    private string? voto;
    public bool Apoiar(long atual,string nome)
    {
        if(atual<epoca) return false;
        if(atual>epoca) { voto=null; epoca=atual; }
        voto??=nome;
        return voto==nome;
    }
}

public sealed class Mandato() : Etapa(22, "1", "2")
{
    public override Task<string> Medir(Mesa mesa, bool risco)
    {
        var urnas=new[]{new Eleitor(),new Eleitor(),new Eleitor()};
        var minimo=risco ? 1 : 2;
        int Votos(string nome,params int[] nos) =>
            nos.Distinct().Count(i => urnas[i].Apoiar(7,nome));
        var a=Votos("A",0,1);
        var b=Votos("B",1,2);
        return Task.FromResult(new[]{a,b}.Count(x=>x>=minimo).ToString());
    }
}
```

## Faça a prova

Reduzir o mínimo para um produz dois vencedores. A maioria correta preserva uma vitória neste ensaio. A simulação não implementa Raft. Não há persistência de voto entre reinícios, verificação de avanço do diário, temporizadores ou replicação de decisões. Esses elementos importam para o protocolo completo.

```bash
docker compose run --rm -T dev bash montar aula 22
docker compose run --rm -T dev bash montar erro 22
docker compose run --rm -T dev bash montar aula 22
```

```text
22 OK | 1 | alvo 1
22 DIVERGIU | 2 | alvo 1
22 OK | 1 | alvo 1
```

Com o atalho, rode `./m aula 22`, depois `./m erro 22` (saída 42) e novamente `./m aula 22`.

## Agora é com você

O eleitor 1 esqueceu a escolha após reiniciar no mesmo mandato. Qual sequência a regra local deixaria passar?

## Uma forma de conferir

A já teria dois votos. B poderia receber o voto esquecido de 1 e o de 2. As maiorias se cruzariam em 1, justamente o lugar que perdeu a memória. A escolha precisa sobreviver à reinicialização antes que o voto seja comunicado. O próximo problema surge mesmo sem voto duplicado.

[O papel do coordenador](https://learn.microsoft.com/pt-br/azure/architecture/patterns/leader-election) · [Como o protocolo Raft trata mandatos, eleições e segurança](https://raft.github.io/raft.pdf)

---

[Duas respostas entre três](21%20-%20Duas%20respostas%20entre%20tr%C3%AAs.md) · [Sumário](Sum%C3%A1rio.md) · [Um líder antigo acorda](23%20-%20Um%20l%C3%ADder%20antigo%20acorda.md)
