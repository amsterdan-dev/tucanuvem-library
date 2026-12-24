# 15. A última consulta da versão anterior

O telefone toca no último dia da convivência. A pessoa do relatório mensal quer saber se ainda poderá buscar a letra antiga amanhã. O painel do balcão passou a semana sem erros. Isso basta para dispensar a coluna?

Volte à lista de consumidores do capítulo 2. Uma semana sem falhas mede pouco sobre um relatório executado no último dia útil. Se o responsável ainda usa a coluna, dê prazo para migrar a consulta e acompanhe uma execução. O plano mais seguro hoje pode ser adiar a remoção.

## Use a falha antiga como testemunha

Nosso ensaio assume que todos os consumidores ativos já foram migrados. A versão anterior continua disponível apenas para testar uma hipótese. Se conseguirmos executá-la normalmente depois da remoção, talvez o teste esteja ligado a outra base ou a coluna ainda exista.

Em `aulas/15.cs`, defina em `Atual` as rotas que usam `Nova` e `Baixar`. Aqui queremos provar que o servidor consegue iniciar depois do corte. Por isso `Aula15` chama `Contrair` antes de abrir o servidor. No plantão da aula 16, o servidor novo já estará atendendo antes da remoção e continuará atendendo depois dela.

Estude agora as dependências do banco. Cada gatilho depende de sua função e a restrição compara os dois campos. Por exemplo, remova `bloquear_turno` antes de `recusar_turno()`. Retire os objetos temporários na ordem que dispensa exclusões em cascata. Mantenha a lista de estados permitidos e a obrigatoriedade de preenchimento.

```csharp
static partial class Legado
{
    static async Task Contrair(NpgsqlConnection db)
    {
        await using var tx = await db.BeginTransactionAsync();
        await Alterar(db,"""
            set local lock_timeout='2s';
            drop trigger bloquear_turno on ficha;
            drop function recusar_turno();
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
        string fora = await Codigo(() => Alterar(db,"update ficha set estado='ok' where id=45"));
        string nulo = await Codigo(() => Alterar(db,"update ficha set estado=null where id=45"));
        if (fora != "23514" || nulo != "23502" || await Estado(db,45) != "pronta")
            throw new Exception("as duas proteções de estado precisam continuar");
        string antigo = await Codigo(() => Anterior(42));
        await using var app = Servidor();
        Atual(app);
        using var tela = await Cliente(app);
        int n = await Diferencas(tela,[Nao,Sim,Nao,Nao,Sim,Ausente]);
        if (await Pedir(tela,99) != 409)
            throw new Exception("controle da retirada sem ficha depois do corte");
        if (await Ler(tela,44) != Nao || await Pedir(tela,44) != 409 || await Estado(db,44) != "lavando")
            throw new Exception("a tela e a retirada discordam sobre a 44");
        int baixa = await Pedir(tela,42);
        var disputa = await Task.WhenAll(Pedir(tela,45), Pedir(tela,45));
        Array.Sort(disputa);
        Console.WriteLine($"sem selo={string.Join(",",disputa)}");
        Exigir(disputa.SequenceEqual([204,409]) && await Ler(tela,45) == Nao &&
            await Estado(db,45) == "entregue","disputar depois de retirar a coluna");
        var uso = erro ? antigo : await Codigo(() => Nova(42));
        Console.WriteLine($"dependência antiga={antigo} uso={uso} baixa={baixa}");
        if (antigo != "42703" || n != 0 || baixa != 204 || (erro && uso != antigo) ||
            await Ler(tela,42) != Nao || await Pedir(tela,42) != 409)
            throw new Exception("controle da contração");
        Exigir(uso == "aceito", "retirar a coluna somente depois dos consumidores");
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

Antes da disputa, tente gravar `ok` e depois um valor nulo na ficha 45. A lista de estados continua recusando a primeira escrita com `23514`. A obrigatoriedade da coluna recusa a segunda com `23502`. Confira se a ficha permaneceu pronta. Se testássemos apenas as baixas corretas, a remoção acidental de uma dessas proteções passaria despercebida.

Repita o pedido de retirada da 99. Mesmo sem a coluna antiga, espere 409 na baixa e 404 na consulta. Confira também a 44. A tela avisa que ainda não está pronta. Tente a retirada pelo endereço da API mesmo assim. A resposta deve ser `409` e o registro deve continuar na lavagem. A tela orienta a pessoa, enquanto o banco precisa recusar a mudança mesmo quando alguém envia o pedido diretamente.

Repita a disputa da 45 pela rota real do laboratório. As chamadas podem chegar em qualquer ordem. `Task.WhenAll` espera as duas terminarem. Aqui, sem a barreira das aulas 12 e 14, não sabemos se as duas chegaram a se sobrepor. Já sem a coluna e sem o gatilho, a resposta ordenada deve continuar em 204 e 409. Desde a inversão, a proteção depende de todos os gravadores respeitarem a condição no estado. Para aceitar outro programa com acesso direto à tabela, seria preciso verificar quais transições ele pode fazer.

## Quanto tempo podemos esperar

O bloco abre uma transação. `SET LOCAL` limita a espera de aquisição de um bloqueio naquela transação a dois segundos. Não é prazo máximo para toda a mudança. Se uma das instruções falhar, não confirmamos o conjunto. [Bloqueios explícitos no PostgreSQL](https://www.postgresql.org/docs/18/explicit-locking.html) ajudam a entender por que a alteração da tabela pode concorrer até com leitores. Planeje uma janela adequada e observe sessões longas. Não force a remoção de dependências desconhecidas.

Depois do `CommitAsync`, voltar ao aplicativo herdado exige uma nova intervenção. Uma opção é corrigir a versão compatível com o esquema restante. Outra é reconstruir o formato necessário e validar os leitores antes de devolver o tráfego. A grafia original das letras já não está na tabela. Faça essa distinção também num catálogo que precise conservar códigos fiscais históricos. Uma restrição de retenção pode mudar a decisão de descarte.

---

[Uma candidata que dispensa o texto](14%20-%20Uma%20candidata%20que%20dispensa%20o%20texto.md) · [Sumário](Sum%C3%A1rio.md) · [O plantão da troca](16%20-%20O%20plant%C3%A3o%20da%20troca.md)
