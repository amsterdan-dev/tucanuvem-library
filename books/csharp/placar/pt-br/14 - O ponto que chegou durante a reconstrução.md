# 14. O ponto que chegou durante a reconstrução

A cópia começa quando o diário tem três súmulas. Enquanto as equipes ainda estão sendo organizadas, a fiscal acrescenta a quarta. O rascunho tem todos os nomes e passa na conferência de tamanho. A pontuação de Lago continua atrasada.

Qual foi o último lançamento que o processo realmente incorporou à lista? Essa posição, que chamaremos de corte, permite buscar a parte restante sem repetir a partida desde o início.

## Releia o diário como uma sequência

Na primeira etapa obtenha todos os lançamentos confirmados e guarde a versão do último. Aplique os totais em ordem. `SortedSetAddAsync` substitui a pontuação do membro. Repetir o mesmo total não soma pontos, embora aplicar uma versão velha depois de outra nova possa causar retrocesso. A ordem crescente de leitura é essencial.

![Depois da cópia até a versão 3, os lançamentos 4 e 5 precisam ser aplicados antes de publicar a versão 5.](imagens/geracao.png)

O desenho antecipa a final, com dois lançamentos adicionais. Neste exercício basta um para revelar a falha.

## Feche a última janela

Em `aulas/14.cs` o argumento `intervalo` representa o trabalho da mesa durante a montagem. Concluída a parte longa, adquira o mesmo bloqueio que os escritores usam. Busque as versões posteriores ao corte. Publique a lista e libere o bloqueio. A consulta adicional usa outra conexão, que lê os dados já confirmados. Reserve conexões suficientes para evitar esgotar o pool enquanto uma delas aguarda.

```csharp
using StackExchange.Redis;

static partial class Placar
{
    static async Task Projetar(IDatabase db, string k, IEnumerable<Lance> itens)
    {
        foreach (var item in itens)
            await db.SortedSetAddAsync(k, item.Equipe, -item.Total);
    }

    static async Task<long> Reconstruir(IDatabase db, Func<Task> intervalo, bool saltar = false)
    {
        var inicio = await Diario();
        long corte = inicio[^1].Versao;
        await db.KeyDeleteAsync(Nova);
        await Projetar(db, Nova, inicio);
        await intervalo();
        await using var mesa = await Abrir();
        await using var tx = await mesa.BeginTransactionAsync();
        await Valor(mesa, "SELECT pg_advisory_xact_lock(19)");
        var ultimos = await Diario(corte);
        if (!saltar) await Projetar(db, Nova, ultimos);
        await db.KeyRenameAsync(Nova, Ativa);
        await tx.CommitAsync();
        return ultimos.LastOrDefault()?.Versao ?? corte;
    }

    public static async Task Aula14(bool erro, string[] args)
    {
        await Preparar();
        using var rede = await Conexao();
        var db = rede.GetDatabase();
        long v = await Reconstruir(db, () => LanceNovo("corrigir", "lago", 6), erro);
        var linhas = await Quadro(db, Ativa);
        Console.WriteLine($"versão={v} posições={string.Join(",", linhas.Select(x => x.Lugar))}");
        var oficial = await Oficial();
        Exigir(v == 4 && linhas.SequenceEqual(oficial) && linhas.All(l => l.Lugar == 1),
               "correção ignorada");
    }
}
```

```bash
docker compose run --rm -T dev bash montar 14 aula
docker compose run --rm -T dev bash montar 14 erro

./m aula 14
./m erro 14
docker compose run --rm -T dev bash validar 14
```

O resultado correto tem `versão=4 posições=1,1,1`. A contraprova ainda anuncia versão 4 porque encontrou a quarta linha no diário. Porém ela pulou a aplicação do resultado, e Lago continua em terceiro. O verificador compara as três linhas com a consulta oficial. A existência de um marcador atualizado não garante que os dados correspondentes tenham sido aplicados.

## Quanto tempo a mesa espera?

A maior parte da montagem ocorre sem segurar o bloqueio. No trecho final, uma gravação nova precisa aguardar inclusive a comunicação com o Redis. Em uma instalação maior, aplique mudanças em lotes antes do fechamento, limite o tempo de espera e abandone a tentativa se o destino estiver indisponível. Encurte a parte exclusiva. Não mantenha um bloqueio durante um número imprevisível de chamadas remotas.

O bloqueio serializa os escritores participantes. Ele não cria uma transação entre PostgreSQL e Redis. Uma queda depois da troca e antes da confirmação do coordenador pode exigir verificar a versão publicada e reconstruir novamente. Nosso exercício tem um reconstrutor, um torneio não vazio e nenhuma gravação fora do acordo. Um serviço contínuo também precisa consumir o diário depois da troca.

Leve a decisão para um catálogo. Se um produto foi removido durante a construção, uma lista só com os produtos atuais talvez não informe qual item retirar do rascunho antigo. Registre também os eventos de remoção ou substitua a coleção por um recorte que já represente essas ausências.

---

[Construir sem interromper a partida](13%20-%20Construir%20sem%20interromper%20a%20partida.md) · [Sumário](Sum%C3%A1rio.md) · [A final com o painel apagado](15%20-%20A%20final%20com%20o%20painel%20apagado.md)
