# 15. A última consulta da versão anterior

O telefone toca no último dia da convivência. A pessoa do relatório mensal quer saber se ainda poderá buscar a letra antiga amanhã. O painel do balcão passou a semana sem erros. Isso basta para dispensar a coluna?

Volte à lista de consumidores do capítulo 2. Uma semana sem falhas mede pouco sobre um relatório executado no último dia útil. Se o responsável ainda usa a coluna, dê prazo para migrar a consulta e acompanhe uma execução. O plano mais seguro hoje pode ser adiar a remoção.

## Use a falha antiga como testemunha

Nosso ensaio assume que todos os consumidores ativos já foram migrados. A versão anterior continua disponível apenas para testar uma hipótese. Se conseguirmos executá-la normalmente depois da remoção, talvez o teste esteja ligado a outra base ou a coluna ainda exista.

Em `aulas/15.cs` instale uma rota só com `Nova` e `Baixar`. Em seguida estude as dependências do banco. O gatilho chama a função e a restrição compara os dois campos. Retire os objetos temporários na ordem que dispensa exclusões em cascata. Mantenha a lista de estados permitidos e a obrigatoriedade de preenchimento.

```csharp
static partial class Legado
{
    static async Task Contrair(NpgsqlConnection db)
    {
        await using var tx = await db.BeginTransactionAsync();
        await Alterar(db,"""
            set local lock_timeout='2s';
            drop trigger manter on ficha;
            alter table ficha drop constraint corresponde;
            alter table ficha drop column selo;
            drop function espelhar();
            drop function decifrar(text);
            """);
        await tx.CommitAsync();
    }

    static void Atual(WebApplication app)
    {
        Balcao(app,Nova);
        app.MapPost("/retiradas/{id:int}", async (int id) =>
            Results.StatusCode(await Baixar(id)));
    }

    public static async Task Aula15(bool erro, string[] args)
    {
        await using var db = await Abrir();
        await Migrar(db);
        await Inverter(db);
        await Contrair(db);
        string antigo = await Codigo(() => Anterior(42));
        await using var app = Servidor();
        Atual(app);
        using var tela = await Cliente(app);
        int n = await Diferencas(tela,[Nao,Sim,Nao,Nao,Sim,Ausente]);
        int baixa = await Pedir(tela,42);
        var uso = erro ? antigo : await Codigo(() => Nova(42));
        Console.WriteLine($"dependência antiga={antigo} uso={uso} baixa={baixa}");
        Exigir(antigo == "42703" && uso == "aceito" && n == 0 && baixa == 204 &&
            await Ler(tela,42) == Nao && await Pedir(tela,42) == 409, "retirar a coluna somente depois dos consumidores");
    }
}
```

```bash
docker compose run --rm -T dev bash montar 15 aula
docker compose run --rm -T dev bash montar 15 erro

./m aula 15
./m erro 15
docker compose run --rm -T dev bash validar 15
```

A consulta anterior recebe `42703`, coluna inexistente. Essa falha foi provocada deliberadamente e é capturada pelo ensaio. A rota atual responde aos seis casos da caracterização e consegue realizar uma baixa. A segunda tentativa recebe conflito. No defeito simulamos a presença de um consumidor ainda dependente do caminho antigo. A mesma falha que servia como testemunha agora impede aprovar o corte.

## Quanto tempo podemos esperar

O bloco abre uma transação. `SET LOCAL` limita a espera de aquisição de um bloqueio naquela transação a dois segundos. Não é prazo máximo para toda a mudança. Se uma das instruções falhar, não confirmamos o conjunto. [Bloqueios explícitos no PostgreSQL](https://www.postgresql.org/docs/18/explicit-locking.html) ajudam a entender por que a alteração da tabela pode concorrer até com leitores. Planeje uma janela adequada e observe sessões longas. Não force a remoção de dependências desconhecidas.

Depois do `CommitAsync`, voltar ao aplicativo herdado exige uma nova intervenção. Uma opção é corrigir a versão compatível com o esquema restante. Outra é reconstruir o formato necessário e validar os leitores antes de devolver o tráfego. A grafia original das letras já não está na tabela. Faça essa distinção também num catálogo que precise conservar códigos fiscais históricos. Uma restrição de retenção pode mudar a decisão de descarte.

---

[Uma candidata que dispensa o texto](14%20-%20Uma%20candidata%20que%20dispensa%20o%20texto.md) · [Sumário](Sum%C3%A1rio.md) · [O plantão da troca](16%20-%20O%20plant%C3%A3o%20da%20troca.md)
