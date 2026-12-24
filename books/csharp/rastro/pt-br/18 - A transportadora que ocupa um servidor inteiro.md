# 18. A transportadora que ocupa um servidor inteiro

Quatro servidores aguardam trabalho. O painel mostra que um está saturado enquanto três ficam vazios. No papel, o número total de veículos cabe na frota.

Distribuir dados entre servidores independentes acrescenta roteamento, falhas de comunicação e consultas que podem cruzar donos. Chamamos cada parte de fragmento ou shard. Antes de levantar servidores, vamos isolar a escolha da chave. Uma simulação local já consegue revelar uma chave ruim.

A função percorre os caracteres e produz um inteiro sem sinal com transbordamento deliberado. O resto da divisão escolhe um dos quatro índices. É uma função didática e estável para os valores do ensaio. Para uma chave com um único caractere, o resultado depende do código desse caractere. Usamos as doze letras de A até L. A tem código 65 e sobra 1 ao dividir por quatro. D tem código 68 e vai para a posição zero. Continue a conta até L.

### Arquivo `aulas/18Divisao.cs`

```csharp
public sealed class Divisao() : Etapa(18, "3,3,3,3", "12,0,0,0")
{
    public static int No(string carga,int quantidade)
    {
        uint h=0;
        foreach(var c in carga) h=unchecked(h*31+c);
        return (int)(h%(uint)quantidade);
    }

    public override Task<string> Medir(Mesa mesa, bool risco)
    {
        var n=new int[4];
        for(int i=0;i<12;i++) n[No(risco ? "D" : ((char)('A'+i)).ToString(),4)]++;
        return Task.FromResult(string.Join(",",n));
    }
}
```

## Faça a prova

A distribuição uniforme entrega três itens por posição. Repetir D em todas as amostras concentra doze no primeiro índice. Nenhuma função determinística que mande todos os registros de uma mesma chave ao mesmo dono elimina por si só uma chave quente. A prova conta itens. O peso por item ainda pode variar.

```bash
docker compose run --rm -T dev bash montar aula 18
docker compose run --rm -T dev bash montar erro 18
docker compose run --rm -T dev bash montar aula 18
```

```text
18 OK | 3,3,3,3 | alvo 3,3,3,3
18 DIVERGIU | 12,0,0,0 | alvo 3,3,3,3
18 OK | 3,3,3,3 | alvo 3,3,3,3
```

Com o atalho, rode `./m aula 18`, depois `./m erro 18` (saída 42) e novamente `./m aula 18`.

## Agora é com você

Se uma carga sozinha produzir metade dos eventos, como distribuir a escrita e o que custará ler?

## Uma forma de conferir

Uma divisão adicional por período ou faixa de sequência permite encaminhar subconjuntos a donos diferentes. A consulta de histórico reunirá resultados e precisará de uma regra de ordem global. Para posição atual, estime se o custo de atualizar um agregado único recriaria o ponto de saturação.

[Como avaliar uma chave de distribuição](https://learn.microsoft.com/pt-br/azure/architecture/patterns/sharding)

---

[A fronteira do meio-dia](17%20-%20A%20fronteira%20do%20meio-dia.md) · [Sumário](Sum%C3%A1rio.md) · [Acrescentar uma máquina muda o mapa](19%20-%20Acrescentar%20uma%20m%C3%A1quina%20muda%20o%20mapa.md)
