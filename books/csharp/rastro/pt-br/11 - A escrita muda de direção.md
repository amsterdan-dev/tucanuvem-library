# 11. A escrita muda de direção

Os aparelhos voltaram de uma área sem sinal. Milhares de valores chegam em poucos segundos. Precisamos reorganizar uma página no disco para cada mudança?

Uma alternativa mantém as novidades em memória e descarrega blocos ordenados. Depois reúne blocos em segundo plano. Essa é uma ideia central nas estruturas LSM. A ordem entre blocos indica qual versão vence. A ordem interna das chaves ajuda a localizar um valor dentro do bloco. São ordens diferentes.

![As setas mostram a ordem da busca. Para A, a leitura termina antes de chegar ao segmento antigo.](imagens/aula11.png)

As setas mostram a ordem da busca. Para A, a leitura termina antes de chegar ao segmento antigo.

A classe guarda o segmento mais novo na posição zero. Primeiro descarregamos A igual a 1 e B igual a 7. Depois vem A igual a 9. A leitura correta visita primeiro o bloco recente. A compactação junta os pares e usa `TryAdd` para manter a primeira ocorrência. O laboratório usa dicionários em memória como segmentos imutáveis por convenção.

### Arquivo `aulas/11Segmento.cs`

```csharp
public sealed class Camadas
{
    private SortedDictionary<string,int?> memoria=new(StringComparer.Ordinal);
    private readonly List<SortedDictionary<string,int?>> segmentos=[];
    public int Quantidade=>segmentos.Count;
    public void Por(string chave,int? valor) => memoria[chave]=valor;
    public void Descarregar()
    {
        segmentos.Insert(0,memoria);
        memoria=new(StringComparer.Ordinal);
    }
    public int? Buscar(string chave,bool antigo=false)
    {
        if(memoria.TryGetValue(chave,out var topo)) return topo;
        foreach(var s in antigo ? segmentos.AsEnumerable().Reverse() : segmentos)
            if(s.TryGetValue(chave,out var valor)) return valor;
        return null;
    }
    public void Juntar()
    {
        var unido=new SortedDictionary<string,int?>(StringComparer.Ordinal);
        foreach(var s in segmentos)
            foreach(var par in s) unido.TryAdd(par.Key,par.Value);
        segmentos.Clear();
        segmentos.Add(unido);
    }
}

public sealed class Segmento() : Etapa(11, "9,1", "1,1")
{
    public override Task<string> Medir(Mesa mesa, bool risco)
    {
        var armazem=new Camadas();
        armazem.Por("A",1);
        armazem.Por("B",7);
        armazem.Descarregar();
        armazem.Por("A",9);
        armazem.Descarregar();
        var valor=armazem.Buscar("A",risco);
        armazem.Juntar();
        Mesa.Exigir(armazem.Buscar("A")==9,"compactação");
        return Task.FromResult($"{valor},{armazem.Quantidade}");
    }
}
```

## O que observar

Percorrer os segmentos do mais antigo ao mais novo devolve 1. A compactação ainda recupera 9 porque tem sua própria ordem correta. O segundo número informa quantos segmentos restaram. Em disco haveria custo de reescrever dados repetidamente e de consultar diversos arquivos antes da compactação.

```bash
docker compose run --rm -T dev bash montar aula 11
docker compose run --rm -T dev bash montar erro 11
docker compose run --rm -T dev bash montar aula 11
```

```text
11 OK | 9,1 | alvo 9,1
11 DIVERGIU | 1,1 | alvo 9,1
11 OK | 9,1 | alvo 9,1
```

Com o atalho, rode `./m aula 11`, depois `./m erro 11` (saída 42) e novamente `./m aula 11`.

## Agora é com você

Quando o valor de A ainda está em memória, o que deve vencer? O que acontece se o processo cair?

## Uma forma de conferir

A consulta verifica a memória primeiro. Se o processo cair agora, todo o exemplo desaparece. Numa implementação persistente, o segmento já gravado sobreviveria e a memória recente precisaria de outra fonte para recuperação. Vamos construir uma parte desse mecanismo.

[Arquivos e compactação no LevelDB](https://github.com/google/leveldb/blob/main/doc/impl.md)

---

[Uma árvore de duas alturas](10%20-%20Uma%20%C3%A1rvore%20de%20duas%20alturas.md) · [Sumário](Sum%C3%A1rio.md) · [O valor apagado que volta](12%20-%20O%20valor%20apagado%20que%20volta.md)
