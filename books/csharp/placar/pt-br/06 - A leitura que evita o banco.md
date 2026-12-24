# 6. A leitura que evita o banco

O perfil de Lago aparece na página do torneio, no telão lateral e no aplicativo da torcida. Na maior parte do tempo, os três pedem a mesma pontuação. Qual deles deveria fazer o trabalho de somar as súmulas?

Comece com um cache vazio. Quem recebe a primeira pergunta procura o total no Redis, observa a ausência e consulta a mesa. Depois guarda a resposta para outros pedidos. Esse desenho é conhecido como [cache-aside](https://learn.microsoft.com/en-us/azure/architecture/patterns/cache-aside). O próprio código da aplicação decide quando consultar a fonte e quando preencher o cache.

## Siga três leituras

A primeira leitura deve buscar 12 na mesa. A segunda encontra 12 no Redis. Depois a fiscal acrescenta um ponto. A terceira leitura precisa mostrar 13. Quantas consultas à fonte devemos observar? Duas. Uma no início e outra depois de a correção retirar a antiga resposta de circulação.

Em `aulas/06.cs` use o contador `leituras` para medir a decisão de recorrer ao diário. `IsNull` diferencia a ausência de um valor numérico igual a zero. Uma equipe pode ter jogado e ainda não ter pontuado. Tratar zero como ausência provocaria uma consulta nova a cada visita ao perfil.

```csharp
static partial class Placar
{
    public static async Task Aula06(bool erro, string[] args)
    {
        await Preparar();
        using var rede = await Conexao();
        var db = rede.GetDatabase();
        const string k = "{areia}:perfil:lago";
        await db.KeyDeleteAsync(k);
        int leituras = 0;
        async Task<int> Pontos()
        {
            var valor = await db.StringGetAsync(k);
            if (!valor.IsNull) return (int)valor;
            leituras++;
            int pontos = (await Diario()).Last(x => x.Equipe == "lago").Total;
            await db.StringSetAsync(k, pontos, TimeSpan.FromMinutes(1));
            return pontos;
        }
        int a = await Pontos(), b = await Pontos();
        await LanceNovo("ajuste", "lago", 1);
        if (!erro) await db.KeyDeleteAsync(k);
        int novo = await Pontos();
        Console.WriteLine($"fonte={leituras} valores={a},{b},{novo}");
        Exigir(leituras == 2 && a == 12 && b == 12 && novo == 13, "leitura vencida");
        await LanceNovo("zerar", "lago", -13);
        await db.KeyDeleteAsync(k);
        int antes = leituras;
        int zero = await Pontos(), repetido = await Pontos();
        Console.WriteLine($"zero={zero},{repetido} leituras adicionais={leituras - antes}");
        if (zero != 0 || repetido != 0 || leituras != antes + 1)
            throw new Exception("zero tratado como ausência");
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

Compare `fonte=2 valores=12,12,13` com `fonte=1 valores=12,12,12`. O caso errado usa menos banco e responde uma informação vencida. Uma métrica de acertos de cache isolada premiaria o defeito.

No fim da execução correta, uma retirada de 13 deixa Lago com zero. Invalide a chave e faça duas consultas. Procure `zero=0,0 leituras adicionais=1`. Só a primeira vai à mesa. Se considerarmos o zero uma ausência, a segunda também vai ao diário. A execução com o defeito anterior para antes deste ensaio.

## Mude a ordem e procure a janela

A correção deste exercício confirma o diário antes de retirar a chave. Se removêssemos primeiro, um leitor poderia preencher a ausência com o dado ainda antigo e mantê-lo depois da confirmação. A ordem escolhida também tem um risco. O processo pode terminar depois de gravar o diário e antes de invalidar o Redis. A expiração oferece um limite de permanência da cópia. Um registro de trabalho pendente gravado com a alteração permite repetir a invalidação.

Diferencie duas exigências da torcida. Para uma página de divulgação, alguns segundos de atraso podem ser aceitos se informarmos a última atualização. Para a equipe que acabou de receber um recibo, pode ser obrigatório enxergar pelo menos a versão confirmada. Nesse fluxo, compare a versão da leitura com a do recibo ou consulte diretamente a mesa.

## E quando o membro não existe?

Guardar uma resposta negativa por um intervalo curto pode ajudar quando milhares de clientes procuram uma equipe ainda ausente. Use uma representação distinta de zero e invalide-a no cadastro. Limite a diversidade das chaves aceitas. Um catálogo que cria uma nova entrada para qualquer texto digitado gasta memória com perguntas que ninguém voltará a fazer. No próximo capítulo vamos examinar o que “por um intervalo curto” significa depois de outra gravação.

---

[Um ponto precisa de comprovante](05%20-%20Um%20ponto%20precisa%20de%20comprovante.md) · [Sumário](Sum%C3%A1rio.md) · [O minuto seguinte ao vencimento](07%20-%20O%20minuto%20seguinte%20ao%20vencimento.md)
