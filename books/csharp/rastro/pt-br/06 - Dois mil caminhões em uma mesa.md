# 6. Dois mil caminhões em uma mesa

Nara quer saber como o sistema se comporta na troca de turno. Mandar doze mil cópias da mesma posição seria uma boa representação das viagens de duas mil cargas?

O número de linhas mede só uma dimensão da carga. A distribuição entre veículos muda as disputas por uma chave, o tamanho dos grupos e o benefício dos índices. Vamos separar geração de dados e operação por HTTP. O primeiro passo precisa carregar muitos exemplos sem medir o custo de abrir doze mil pedidos individuais.

`i % frota` distribui as notícias em rodadas. A divisão inteira por frota avança o minuto ao completar uma volta. Para 2 mil identidades e 12 mil amostras teremos seis minutos de observações por veículo. O Npgsql inicia uma operação de cópia binária. Escrevemos os campos na ordem declarada e confirmamos com `CompleteAsync`. Abandonar o importador sem concluir cancela a cópia.

### Arquivo `aulas/06Frota.cs`

```csharp
public sealed class Frota() : Etapa(6, "12000,2000", "12000,200")
{
    public static async Task Lote(Banco db,int frota,int inicio,int total)
    {
        await using var c=await db.Abrir();
        await using var w=await c.BeginBinaryImportAsync("""
            copy diario(id,carga,instante,ponto,decimos) from stdin (format binary)
            """);
        for (var i=inicio;i<inicio+total;i++)
        {
            var l=Relogio.Marco($"sim/{i}",$"FR{i%frota}",i/frota,"via",i%100);
            await w.StartRowAsync();
            await w.WriteAsync(l.Id);
            await w.WriteAsync(l.Carga);
            await w.WriteAsync(l.Instante.UtcDateTime);
            await w.WriteAsync(l.Ponto);
            await w.WriteAsync(l.Decimos);
        }
        await w.CompleteAsync();
    }

    public override async Task<string> Medir(Mesa mesa, bool risco)
    {
        async Task Tamanho(int total)
        {
            var bytes=await mesa.Db.Ler("""
                select pg_table_size('diario') || '+' || pg_indexes_size('diario')
                """);
            Console.WriteLine($"lote acumulado={total}, tabela+índices em bytes={bytes}");
        }
        await Tamanho(0);
        for(var inicio=0;inicio<12000;inicio+=6000)
        {
            var sw=Stopwatch.StartNew();
            await Lote(mesa.Db,risco?200:2000,inicio,6000);
            Console.WriteLine($"COPY ms={sw.Elapsed.TotalMilliseconds:F1}");
            await Tamanho(inicio+6000);
        }
        return await mesa.Db.Ler("""
            select count(*) || ',' || count(distinct carga) from diario where id like 'sim/%'
            """);
    }
}
```

## Quanto cabe no dia

Se cada veículo medir uma vez por minuto sem parar, uma frota de duas mil unidades produzirá 2.880.000 registros em 24 horas. O estudo cobre seis dessas rodadas em duas importações de 6 mil notícias. A primeira começa em zero e a outra em 6 mil. Assim os identificadores não colidem. Não estime bytes por dia apenas pelo tamanho do JSON. Tabela, índices, diário de escrita e retenção das cópias obedecem a políticas diferentes. No terminal, anote as três medições de `Tamanho` ainda dentro do mesmo ensaio. O lado esquerdo do sinal de adição traz a tabela sem os índices, o direito traz os índices da tabela. Subtraia a primeira medição da segunda e a segunda da terceira. Compare os incrementos, lembrando que blocos são alocados em unidades inteiras. Esses números não incluem a tabela de identidades, pendências ou o WAL. A medição inicial pode incluir as notícias das aulas anteriores quando o conjunto roda inteiro.

## Faça a prova

A contagem de códigos de carga distintos separa 2 mil de 200 embora a quantidade de linhas permaneça igual. O cronômetro inclui criar cada objeto e transportar o lote para o banco. Ele não mede tráfego entre dispositivos e API. A geração controlada também evita validar a rota de escrita. Repetir ids de simulação no mesmo esquema provocaria falha de chave.

```bash
docker compose run --rm -T dev bash montar aula 06
docker compose run --rm -T dev bash montar erro 06
docker compose run --rm -T dev bash montar aula 06
```

```text
06 OK | 12000,2000 | alvo 12000,2000
06 DIVERGIU | 12000,200 | alvo 12000,2000
06 OK | 12000,2000 | alvo 12000,2000
```

Com o atalho, rode `./m aula 06`, depois `./m erro 06` (saída 42) e novamente `./m aula 06`.

## Agora é com você

Como representar uma empresa que responde por metade das amostras de uma frota de 2 mil?

## Uma forma de conferir

Reserve 6 mil leituras para um conjunto pequeno de veículos dessa empresa e distribua as restantes entre os demais. Inclua uma coluna de empresa ou mantenha uma relação verificável. Compare máximos por chave, além da contagem total. Uma carga concentrada pode saturar uma partição mesmo com outras ociosas.

[Importação binária pelo Npgsql](https://www.npgsql.org/doc/copy.html) · [Tamanhos de tabela, índices e relação completa](https://www.postgresql.org/docs/18/functions-admin.html)

---

[Dois relatos no mesmo segundo](05%20-%20Dois%20relatos%20no%20mesmo%20segundo.md) · [Sumário](Sum%C3%A1rio.md) · [O caminho que o banco escolheu](07%20-%20O%20caminho%20que%20o%20banco%20escolheu.md)
