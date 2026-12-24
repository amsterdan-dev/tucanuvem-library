# 12. Uma nova empresa e duas versões do banco

Uma terceira oficina, a Sol, acabou de se cadastrar. A dona recebeu a confirmação, mas a tela do plano ainda dá erro. O computador que preparava a conta parou depois de reservar o nome e antes de criar o campo que a tela lê. Ao tentar de novo, ela encontra “nome já utilizado”.

Duas perguntas diferentes foram respondidas com o mesmo sinal. Existe uma reserva para Sol? Existe uma oficina pronta para receber clientes? A primeira resposta pode ser sim e a segunda ainda ser não.

## Desenhe a pausa

Separe o cadastro em três momentos. Primeiro reserve uma identidade única. Depois prepare a estrutura e os valores de que o atendimento depende. Por fim exponha a empresa ao roteamento. Esse preparo é o provisionamento. A mudança da estrutura de uma versão para outra é uma migração.

Na bancada a tabela `clientes` representa o catálogo do operador. O exercício acompanha a Sol nesse catálogo, sem acrescentá-la ao conjunto fixo das duas oficinas do plantão. A Ipê já trabalha com a versão 1. A nova tela da Sol depende da coluna `faixa` e da versão 2.

| Instante | Ipê | Sol |
| --- | --- | --- |
| Antes do cadastro | Pronta na versão 1 | Ausente |
| Depois da reserva | Pronta na versão 1 | Em preparo |
| Depois de retomar | Pronta na versão 1 | Pronta na versão 2 |
| Depois de repetir | Pronta na versão 1 | Uma única linha pronta |

## Faça a repetição ter o mesmo efeito

Em `aulas/12.cs` o ensaio recria exclusivamente a tabela de laboratório. A preparação inicial fica fora do procedimento que queremos repetir. Se apagássemos a tabela a cada tentativa, a segunda chamada nunca encontraria os vestígios da primeira.

```csharp
static partial class Condominio
{
    static async Task Cadastrar(NpgsqlConnection db, bool parar, bool abrirAntes)
    {
        await Alterar(db, """
            INSERT INTO clientes VALUES ('sol',1,false) ON CONFLICT(empresa) DO NOTHING
            """);
        if (abrirAntes) await Alterar(db, "UPDATE clientes SET pronta=true WHERE empresa='sol'");
        if (parar) return;
        await using var tx = await db.BeginTransactionAsync();
        await Alterar(db, """
            ALTER TABLE clientes ADD COLUMN IF NOT EXISTS faixa text;
            UPDATE clientes SET faixa='Básico', versao=2, pronta=true
                WHERE empresa='sol' AND versao=1;
            """);
        await tx.CommitAsync();
    }

    public static async Task Aula12(bool erro, string[] args)
    {
        await using var db = await Abrir("postgres");
        await Alterar(db, """
            DROP TABLE IF EXISTS clientes;
            CREATE TABLE clientes(empresa text PRIMARY KEY, versao int, pronta bool);
            INSERT INTO clientes VALUES('ipe',1,true)
            """);
        await Cadastrar(db, true, erro);
        var apareceu = (bool)(await Valor(db, "SELECT pronta FROM clientes WHERE empresa='sol'"))!;
        await Cadastrar(db, false, false);
        var novas = await Valor(db, """
            SELECT count(*) FROM clientes WHERE empresa='sol' AND pronta AND versao=2 AND faixa='Básico'
            """);
        if (novas is not 1L) throw new Exception("retomada pendente");
        await Alterar(db, "UPDATE clientes SET faixa='Equipe' WHERE empresa='sol'");
        await Cadastrar(db, false, false);
        if (await Valor(db, "SELECT faixa FROM clientes WHERE empresa='sol' AND pronta AND versao=2") is not "Equipe")
            throw new Exception("plano reescrito");
        var antiga = await Valor(db, "SELECT versao FROM clientes WHERE empresa='ipe' AND pronta");
        Console.WriteLine($"na pausa={apareceu} novas={novas} Ipê=v{antiga}");
        if (antiga is not 1 || (erro && !apareceu))
            throw new Exception("controle da abertura e da vizinha");
        Exigir(!apareceu && novas is 1L && antiga is 1, "abertura prematura");
    }
}
```

```bash
docker compose run --rm -T dev bash montar 12 aula
docker compose run --rm -T dev bash montar 12 erro

./m aula 12
./m erro 12
docker compose run --rm -T dev bash validar 12
```

`na pausa=False novas=1 Ipê=v1` é a evidência que procuramos. No cenário defeituoso os valores finais parecem corretos. Só a observação durante a pausa mostra que a Sol ficou acessível cedo demais. Em produção o resolvedor de rotas precisaria consultar a prontidão e validar a versão exigida para a operação.

`ON CONFLICT` evita duplicar a reserva. A condição `versao=1` impede reescrever o contrato depois da migração. A coluna, por sua vez, existe fisicamente para todas as oficinas. A Ipê pode continuar com valor nulo porque o código anterior ainda não exige a novidade. Primeiro ampliamos o esquema, depois preenchemos dados e trocamos o leitor. Tornar o campo obrigatório antes de atualizar a última oficina arriscaria interrompê-la.

Siga no código as três chamadas a `Cadastrar` dentro de uma única execução. A primeira simula a parada com `return`. Se você reiniciar o comando, a aula recriará a tabela e perderá esse estado. A primeira retomada precisa entregar a Sol no plano Básico. Agora ela contrata o plano Equipe. Se o instalador antigo rodar amanhã, a Sol perde a mudança? Remova apenas `AND versao=1` da atualização e rode `./m aula 12`. A terceira chamada volta a gravar Básico e a prova acusa “plano reescrito”. Reponha a condição antes de continuar. Acompanhe também a Ipê. A prova exige `Ipê=v1` inclusive na variação que abre a Sol cedo demais.

## O que verificar antes de liberar

`IF NOT EXISTS` não garante que uma coluna preexistente tenha o tipo correto. Consulte o catálogo do banco ou verifique a migração aplicada. No [manual de ALTER TABLE](https://www.postgresql.org/docs/18/sql-altertable.html) observe também os bloqueios necessários. Uma mudança curta aqui pode esperar atrás de uma transação longa em produção. Estabeleça prazo, meça o tempo de espera e tenha como adiar a ativação. O [guia de implantação de migrações do EF](https://learn.microsoft.com/en-us/ef/core/managing-schemas/migrations/applying) apresenta scripts revisáveis para esse trabalho.

E se a Sol tiver um banco próprio? A criação do banco e a liberação no catálogo não compartilham a transação local. Registre o último passo confirmado, reconheça um banco já criado para a mesma solicitação e confira as tabelas antes de liberar. Uma nova tentativa precisa conseguir continuar a anterior sem se apropriar de um destino alheio.

---

[A última vaga do plano](11%20-%20A%20%C3%BAltima%20vaga%20do%20plano.md) · [Sumário](Sum%C3%A1rio.md) · [A cópia que só uma empresa pode levar](13%20-%20A%20c%C3%B3pia%20que%20s%C3%B3%20uma%20empresa%20pode%20levar.md)
