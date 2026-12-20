# 14. Devolver os dados à loja certa

Chegou a ligação da Ipê. “A ficha dizia Pintura. Troquei o texto por engano. Pode colocar de volta?” Temos a cópia da manhã. Antes de abrir o arquivo, marque duas coisas que uma tentativa malsucedida precisa preservar. A ficha atual, mesmo errada, e todos os registros da Maré.

Vamos aceitar uma interrupção no ponto menos confortável. A operação já apagou os dados que pretende substituir e ainda não inseriu nenhum dos recuperados.

## Estabeleça o alcance da troca

A autorização para executar a manutenção pertence à operação do sistema. Na bancada, o teste é o operador e escolhe o destino por um argumento independente do arquivo. `Confere` valida o destino, o modelo e o conjunto de itens **antes** de abrir a escrita. Um arquivo da Ipê enviado para Maré deve ser recusado mesmo que tenha sido criado pelo nosso próprio programa.

Em `aulas/14.cs` leia `Travar` junto com `Gravar`. As escritas da mesma oficina usam a mesma chave numérica. O [bloqueio consultivo da transação](https://www.postgresql.org/docs/18/explicit-locking.html) organiza os participantes que seguem essa convenção e é liberado no fim da transação. As duas chaves são distintas e pertencem exclusivamente a este exercício.

```csharp
static partial class Condominio
{
    static async Task Travar(NpgsqlConnection db, string empresa)
    {
        await Definir(db, empresa);
        await Valor(db, "SELECT pg_advisory_xact_lock($1)", empresa switch
            { "ipe" => 71L, "mare" => 72L, _ => throw new ArgumentException("empresa") });
    }

    static async Task Gravar(string empresa, string servico)
    {
        await using var db = await Abrir();
        await using var tx = await db.BeginTransactionAsync();
        await Escrever(db, empresa, servico);
        await tx.CommitAsync();
    }

    static async Task Escrever(NpgsqlConnection db, string empresa, string servico)
    {
        await Travar(db, empresa);
        var f = new Ficha(empresa, 7, servico);
        int n = await Alterar(db, "UPDATE fichas SET servico=$1,anexo=$2 WHERE numero=7", servico, Recibo(f));
        if (n != 1) throw new InvalidOperationException("ficha ausente");
    }

    static async Task<Item?> Consultar(string empresa)
    {
        await using var db = await Abrir();
        await using var tx = await db.BeginTransactionAsync();
        await Definir(db, empresa);
        await using var cmd = Comando(db, "SELECT empresa,servico,anexo FROM fichas WHERE numero=7");
        await using var r = await cmd.ExecuteReaderAsync();
        if (!await r.ReadAsync()) return null;
        var bytes = r.GetFieldValue<byte[]>(2);
        return new(new(r.GetString(0), 7, r.GetString(1)), bytes, Impressao(bytes));
    }

    static async Task Restaurar(string destino, Copia c, Func<Task> intervalo,
                                bool interromper = false, bool erro = false)
    {
        if (!Confere(c, destino)) throw new ArgumentException("cópia inválida");
        await using var db = await Abrir();
        await using var tx = await db.BeginTransactionAsync();
        await Travar(db, destino);
        await Alterar(db, "DELETE FROM fichas");
        await intervalo();
        if (interromper)
        {
            if (erro) await tx.CommitAsync();
            else await tx.RollbackAsync();
            return;
        }
        foreach (var i in c.Itens)
            await Alterar(db, "INSERT INTO fichas(empresa,numero,servico,anexo) VALUES ($1,$2,$3,$4)",
                          destino, i.Ficha.Numero, i.Ficha.Servico, i.Recibo);
        await tx.CommitAsync();
    }

    public static async Task Aula14(bool erro, string[] args)
    {
        await Bancada();
        await IncluirOitava();
        var copia = await Exportar("ipe");
        await Gravar("ipe", "Engano");
        try
        {
            await Restaurar("mare", copia, () => Task.CompletedTask);
            throw new Exception("destino aceito");
        }
        catch (ArgumentException e) when (e.Message == "cópia inválida") { }
        try
        {
            var parcial = copia with { Itens = copia.Itens[..1] };
            await Restaurar("ipe", parcial, () => throw new Exception("chegou a apagar"));
            throw new Exception("pacote parcial aceito");
        }
        catch (ArgumentException e) when (e.Message == "cópia inválida") { }
        var preservada = await Exportar("ipe");
        if (preservada.Quantidade != 2 || preservada.Itens[0].Ficha.Servico != "Engano" ||
            preservada.Itens[1].Ficha != Oitava) throw new Exception("perda antes da troca");
        await Restaurar("ipe", copia, () => Task.CompletedTask, true, erro);
        var antes = await Consultar("ipe");
        Console.WriteLine($"após interrupção={antes?.Ficha.Servico ?? "ausente"}");
        Exigir(antes?.Ficha.Servico == "Engano", "troca incompleta");
        var intervalo = await Exportar("ipe");
        if (intervalo.Quantidade != 2 || intervalo.Itens[0].Ficha != preservada.Itens[0].Ficha ||
            intervalo.Itens[1].Ficha != Oitava)
            throw new Exception("perda durante a interrupção");
        await Restaurar("ipe", copia, () => Task.CompletedTask);
        var depois = await Consultar("ipe");
        var completa = await Exportar("ipe");
        if (completa.Quantidade != 2 || completa.Itens[1].Ficha != Oitava)
            throw new Exception("perda depois da troca");
        Exigir(depois?.Ficha == Iniciais[0] && depois.Recibo.SequenceEqual(Recibo(Iniciais[0]))
               && (await Consultar("mare"))?.Ficha == Iniciais[1], "troca incompleta");
    }
}
```

Deixe só a ficha 7 numa cópia que anuncia duas fichas. O erro precisa aparecer **antes** de entrarmos no intervalo. Se chegarmos ao aviso “chegou a apagar”, o programa já executou o `DELETE`. A consulta seguinte ainda deve encontrar Engano e Polimento. Conservamos a cópia original em memória enquanto usamos novas exportações para conferir o banco. Cada exportação substitui o arquivo local da aula. Preserve a cópia de recuperação separadamente em uma operação real.

A instrução `DELETE FROM fichas` chama atenção. Aqui ela depende conscientemente da política de linha aplicada à conta atendente dentro da transação. O superusuário do capítulo 13 seria desastroso nesse ponto. Uma segunda condição explícita por empresa e uma checagem da quantidade esperada são boas defesas extras. Experimente substituir a chamada por `await Alterar(db, "DELETE FROM fichas WHERE empresa=$1", destino);` e mantenha o teste com as duas oficinas.

## Olhe entre as duas tentativas

```bash
docker compose run --rm -T dev bash montar 14 aula
docker compose run --rm -T dev bash montar 14 erro

./m aula 14
./m erro 14
docker compose run --rm -T dev bash validar 14
```

Na primeira restauração, `interromper` faz a transação reverter depois da remoção. Espere `após interrupção=Engano`. Se a remoção for confirmada separadamente, o resultado será `ausente`. A segunda tentativa saudável precisa encontrar a cópia original, devolver Pintura e preservar Revisão.

Por que queremos preservar um dado errado? Porque uma falha em uma operação de reparo não pode transformar um erro conhecido em perda de dados. Entre as tentativas o atendimento ainda sabe qual ficha procurar. Outra equipe pode investigar, corrigir a cópia ou escolher um recorte diferente.

A próxima restauração pode repor uma ficha perdida e esconder a falha. Antes dela, confira o serviço da 7 e a presença da 8. A exportação já confere o recibo de cada uma.

## Escolha as perdas que aceita

O bloqueio ordena as escritas. Ele não decide se devemos jogar fora serviços legítimos registrados depois da manhã. Se o cliente corrigiu outra ficha nesse intervalo, restaurar tudo pode ser uma decisão ruim. Compare a cópia com o estado atual, apresente as diferenças e decida entre recompor uma ficha ou substituir a oficina inteira. Exija confirmação do alcance e confira novamente a versão antes da troca.

Quando os anexos ficam em armazenamento externo, uma reversão do banco não reverte a gravação em outro serviço. Prepare objetos imutáveis, valide a nova versão e troque referências numa transação curta. Guarde a anterior até terminar a verificação. No próximo capítulo veremos por que toda cópia adicional precisa também de um plano de saída.

---

[A cópia que só uma empresa pode levar](13%20-%20A%20c%C3%B3pia%20que%20s%C3%B3%20uma%20empresa%20pode%20levar.md) · [Sumário](Sum%C3%A1rio.md) · [A despedida sem apagar a vizinha](15%20-%20A%20despedida%20sem%20apagar%20a%20vizinha.md)
