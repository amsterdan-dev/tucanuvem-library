# 10. Uma árvore de duas alturas

A organização por endereços ficou rápida para procurar A, mas agora a equipe pede todas as chaves entre 20 e 40. Como caminhar pelas chaves em ordem sem ordenar o diário inteiro a cada pergunta?

Agrupe chaves ordenadas em páginas. Mantenha acima delas uma forma de decidir em qual página começar. Uma árvore B de produção organiza muitas páginas com ramificação alta para reduzir acessos. Nosso modelo tem uma lista de folhas e um diretório de um nível. Ele isola a decisão sobre limites, sem implementar uma árvore balanceada completa.

![A chave 30 pertence à folha direita. A escolha de incluir a igualdade muda o caminho da consulta.](imagens/aula10.png)

A chave 30 pertence à folha direita. A escolha de incluir a igualdade muda o caminho da consulta.

Cada folha aceita três chaves. Inserir 30 depois de 10, 20 e 40 força a divisão em duas folhas. A segunda começa em 30. A função de rota lê o mínimo da próxima folha como separador. Ao encontrar uma chave igual ao limite, precisa seguir para a direita. O diretório é percorrido linearmente para que a condição fique à vista.

### Arquivo `aulas/10Folhas.cs`

```csharp
public sealed class DuasCamadas
{
    private readonly List<List<int>> folhas=[[]];
    public int Paginas => folhas.Count;
    private int Rota(int chave,bool estrito=false)
    {
        var i=0;
        while(i+1<folhas.Count)
        {
            int limite=folhas[i+1][0];
            if(estrito ? chave<=limite : chave<limite) break;
            i++;
        }
        return i;
    }
    public void Inserir(int k)
    {
        int i=Rota(k);
        var f=folhas[i];
        if (f.Contains(k)) return;
        f.Add(k);
        f.Sort();
        if (f.Count<=3) return;
        folhas.Insert(i+1,f.GetRange(2,2));
        f.RemoveRange(2,2);
    }
    public bool Contem(int k,bool estrito=false) => folhas[Rota(k,estrito)].Contains(k);
}

public sealed class Folhas() : Etapa(10, "achou,2", "perdeu,2")
{
    public override Task<string> Medir(Mesa mesa, bool risco)
    {
        var arvore=new DuasCamadas();
        foreach(var k in new[]{10,20,40,30}) arvore.Inserir(k);
        var ok=arvore.Contem(30,risco);
        return Task.FromResult($"{(ok?"achou":"perdeu")},{arvore.Paginas}");
    }
}
```

## Faça a prova

As duas execuções criam duas folhas. A comparação errada perde apenas a chave na fronteira. Procurar 10 e 40 daria confiança enganosa. Um índice real ainda precisa lidar com páginas cheias no diretório, gravações concorrentes e recuperação depois de uma queda.

```bash
docker compose run --rm -T dev bash montar aula 10
docker compose run --rm -T dev bash montar erro 10
docker compose run --rm -T dev bash montar aula 10
```

```text
10 OK | achou,2 | alvo achou,2
10 DIVERGIU | perdeu,2 | alvo achou,2
10 OK | achou,2 | alvo achou,2
```

Com o atalho, rode `./m aula 10`, depois `./m erro 10` (saída 42) e novamente `./m aula 10`.

## Agora é com você

Onde procuraria o intervalo de 20 inclusive até 40 exclusivo? Como encerraria a busca?

## Uma forma de conferir

A chave inicial está na primeira folha. Leia 20, avance à seguinte e leia 30. Ao encontrar 40, pare. Manter elos entre folhas facilita esse avanço. A forma da árvore resolve a localização. A convenção sobre o limite final pertence à consulta.

[Páginas de uma árvore B do PostgreSQL](https://www.postgresql.org/docs/18/btree.html)

---

[O endereço do último registro](09%20-%20O%20endere%C3%A7o%20do%20%C3%BAltimo%20registro.md) · [Sumário](Sum%C3%A1rio.md) · [A escrita muda de direção](11%20-%20A%20escrita%20muda%20de%20dire%C3%A7%C3%A3o.md)
