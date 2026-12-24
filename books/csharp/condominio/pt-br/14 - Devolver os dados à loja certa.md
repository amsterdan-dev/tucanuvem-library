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
        if (c?.Itens is null) throw new ArgumentException("cópia inválida");
        var itens = new Item[c.Itens.Length];
        for (int n = 0; n < itens.Length; n++)
        {
            var item = c.Itens[n];
            if (item?.Recibo is null) throw new ArgumentException("cópia inválida");
            itens[n] = item with { Recibo = [.. item.Recibo] };
        }
        var privada = c with { Itens = itens };
        if (!Confere(privada, destino)) throw new ArgumentException("cópia inválida");
        await using var db = await Abrir();
        await using var tx = await db.BeginTransactionAsync();
        await Travar(db, destino);
        await Alterar(db, "DELETE FROM fichas WHERE empresa=$1", destino);
        await intervalo();
        if (interromper)
        {
            if (erro) await tx.CommitAsync();
            else await tx.RollbackAsync();
            return;
        }
        foreach (var i in privada.Itens)
            await Alterar(db, "INSERT INTO fichas(empresa,numero,servico,anexo) VALUES ($1,$2,$3,$4)",
                          destino, i.Ficha.Numero, i.Ficha.Servico, i.Recibo);
        await tx.CommitAsync();
    }

    public static async Task Aula14(bool erro, string[] args)
    {
        await Bancada();
        await IncluirOitava();
        var copia = await Exportar("ipe");
        var arquivo = Path.Combine(Pasta("ipe"), "copia.json");
        var original = await File.ReadAllBytesAsync(arquivo);
        async Task<Copia> Reler()
        {
            var bytes = await File.ReadAllBytesAsync(arquivo);
            var salva = JsonSerializer.Deserialize<Copia>(bytes);
            if (!bytes.SequenceEqual(original) || !Confere(salva, "ipe") ||
                salva!.Quantidade != 2 || salva.Itens[0].Ficha != Iniciais[0] || salva.Itens[1].Ficha != Oitava)
                throw new Exception("cópia de recuperação alterada");
            return salva;
        }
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
        var preservada = await Coletar("ipe");
        if (preservada.Quantidade != 2 || preservada.Itens[0].Ficha.Servico != "Engano" ||
            preservada.Itens[1].Ficha != Oitava) throw new Exception("perda antes da troca");
        await Restaurar("ipe", copia, () => Task.CompletedTask, true, erro);
        var antes = await Consultar("ipe");
        Console.WriteLine($"após interrupção={antes?.Ficha.Servico ?? "ausente"}");
        copia = await Reler();
        Console.WriteLine($"no arquivo={copia.Itens[0].Ficha.Servico} e {copia.Itens[1].Ficha.Servico}");
        var vizinha = await Consultar("mare");
        if (vizinha?.Ficha != Iniciais[1] || !vizinha.Recibo.SequenceEqual(Recibo(Iniciais[1])))
            throw new Exception("interrupção alterou a vizinha");
        await using (var leitura = await Abrir())
        await using (var instante = await leitura.BeginTransactionAsync())
        {
            await Definir(leitura, "ipe");
            var total = await Contar(leitura);
            Console.WriteLine($"fichas da Ipê após a interrupção={total}");
            if (total != (erro ? 0 : 2) || (erro && antes is not null))
                throw new Exception("controle da troca incompleta");
            await instante.CommitAsync();
        }
        Exigir(antes?.Ficha.Servico == "Engano", "troca incompleta");
        var intervalo = await Coletar("ipe");
        if (intervalo.Quantidade != 2 || intervalo.Itens[0].Ficha != preservada.Itens[0].Ficha ||
            intervalo.Itens[1].Ficha != Oitava)
            throw new Exception("perda durante a interrupção");
        await Restaurar("ipe", copia, () =>
        {
            copia.Itens[0].Recibo[0] ^= 1;
            var outra = Oitava with { Servico = "Outro" };
            var bytes = Recibo(outra);
            copia.Itens[1] = new(outra, bytes, Impressao(bytes));
            return Task.CompletedTask;
        });
        var depois = await Consultar("ipe");
        Exigir(!Confere(copia, "ipe") && copia.Itens[1].Ficha.Servico == "Outro" &&
               depois is not null && depois.Recibo.SequenceEqual(Recibo(Iniciais[0])),
               "recibo alterado durante a troca");
        Console.WriteLine("recibo preservado após mudança na origem");
        await Reler();
        var completa = await Coletar("ipe");
        if (completa.Quantidade != 2 || completa.Itens[1].Ficha != Oitava)
            throw new Exception("perda depois da troca");
        Exigir(depois?.Ficha == Iniciais[0] && depois.Recibo.SequenceEqual(Recibo(Iniciais[0]))
               && (await Consultar("mare"))?.Ficha == Iniciais[1], "troca incompleta");
    }
}
```

Deixe só a ficha 7 numa cópia que anuncia duas fichas. O erro precisa aparecer **antes** de entrarmos no intervalo. Se chegarmos ao aviso “chegou a apagar”, o programa já executou o `DELETE`. A consulta seguinte ainda deve encontrar Engano e Polimento. Compare o estado atual com a cópia da manhã sem alterar o arquivo.

O `DELETE` restringe explicitamente a remoção à empresa escolhida pelo operador. A [política de linha do PostgreSQL](https://www.postgresql.org/docs/18/ddl-rowsecurity.html) também restringe o que a conta atendente pode alterar. Assim, uma condição esquecida no SQL ainda encontra a barreira do banco. Quem só testa a consulta filtrada pode deixar passar uma conexão de superusuário, que ignora a política. Por isso preservamos a experiência com a consulta sem filtro da aula 05.

## Olhe entre as duas tentativas

```bash
docker compose run --rm -T dev bash montar 14 aula
docker compose run --rm -T dev bash montar 14 erro

./m aula 14
./m erro 14
docker compose run --rm -T dev bash validar 14
```

Imagine fazer outra exportação para conferir se “Engano” foi gravado. Você acabaria de substituir a cópia que contém “Pintura”. Por isso, use `Coletar` para as conferências e guarde os bytes da exportação inicial. Depois da interrupção, `Reler` compara os bytes e verifica as duas fichas do disco. A restauração seguinte parte desse arquivo.

Na primeira restauração, `interromper` faz a transação reverter depois da remoção. Espere `após interrupção=Engano`. Se a remoção for confirmada separadamente, o resultado será `ausente`. A segunda tentativa saudável precisa encontrar a cópia original, devolver Pintura e preservar Revisão. Nas duas variantes procure `no arquivo=Pintura e Polimento`. Ao executar `./m erro 14`, o processo termina em 42 com as fichas da Ipê ausentes do banco. Os dados da Maré e a cópia original da Ipê precisam sobreviver. Ao repetir `./m aula 14` a bancada é criada de novo. Dentro dessa execução correta vemos a reversão da tentativa interrompida e depois a leitura da cópia para concluir a troca. Procure `fichas da Ipê após a interrupção=0` na falha e `fichas da Ipê após a interrupção=2` na execução correta. Consultar apenas a ficha 7 deixaria a situação da 8 em aberto.

Por que queremos preservar um dado errado? Porque uma falha em uma operação de reparo não pode transformar um erro conhecido em perda de dados. Entre as tentativas o atendimento ainda sabe qual ficha procurar. Outra equipe pode investigar, corrigir a cópia ou escolher um recorte diferente.

A próxima restauração pode repor uma ficha perdida e esconder a falha. Antes dela, confira o serviço da 7 e a presença da 8. `Coletar` já confere o recibo de cada uma.

## Qual recibo foi conferido?

A operadora entrega a cópia ao programa e reutiliza a memória para preparar outra tarefa. O banco está protegido pela transação. Mas o que protege o vetor de bytes entre a conferência e a inserção?

Em C#, [copiar um registro com `with`](https://learn.microsoft.com/dotnet/csharp/language-reference/builtin-types/record) preserva referências aos objetos contidos nele, a menos que você os substitua. Se usarmos apenas `c with { }`, a operadora ainda poderá substituir a ficha 8 no vetor compartilhado. Com um vetor novo de itens, ela ainda pode alterar um byte do recibo da 7. A expressão `[.. item.Recibo]` copia os bytes também. Podemos compartilhar `Ficha` neste modelo porque seus valores são texto imutável e número.

A restauração valida a versão privada e usa essa mesma versão na escrita. Durante a pausa depois do `DELETE`, a prova altera um byte no recibo original e troca o segundo item inteiro por um serviço chamado Outro, com recibo e marca coerentes. A primeira adulteração invalida a cópia de entrada. A segunda passaria sozinha por uma conferência de consistência. Ao fim esperamos o recibo de Pintura intacto e a ficha 8 ainda com Polimento.

Para separar as duas falhas, na sua cópia de `aulas/14.cs`, substitua apenas a atribuição a `itens[n]` por `itens[n] = item;` e repita `./m aula 14`. Procure `recibo alterado durante a troca`. Restaure a cópia dos bytes e repita até ler `recibo preservado após mudança na origem`. A proteção custa outra cópia dos recibos em memória. Para arquivos grandes, guarde uma versão imutável, verifique a procedência e mantenha essa versão disponível até terminar. O programa de estudo supõe a origem estável enquanto monta a cópia privada.

## Escolha as perdas que aceita

O bloqueio ordena as escritas. Ele não decide se devemos jogar fora serviços legítimos registrados depois da manhã. Se o cliente corrigiu outra ficha nesse intervalo, restaurar tudo pode ser uma decisão ruim. Compare a cópia com o estado atual, apresente as diferenças e decida entre recompor uma ficha ou substituir a oficina inteira. Exija confirmação do alcance e confira novamente a versão antes da troca.

Quando os anexos ficam em armazenamento externo, uma reversão do banco não reverte a gravação em outro serviço. Prepare objetos imutáveis, valide a nova versão e troque referências numa transação curta. Guarde a anterior até terminar a verificação. No próximo capítulo veremos por que toda cópia adicional precisa também de um plano de saída.

---

[A cópia que só uma empresa pode levar](13%20-%20A%20c%C3%B3pia%20que%20s%C3%B3%20uma%20empresa%20pode%20levar.md) · [Sumário](Sum%C3%A1rio.md) · [A despedida sem apagar a vizinha](15%20-%20A%20despedida%20sem%20apagar%20a%20vizinha.md)
