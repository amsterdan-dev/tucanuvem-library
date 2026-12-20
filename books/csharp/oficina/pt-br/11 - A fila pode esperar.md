# 11. A fila pode esperar

— A ficha diz que sim, mas o carro ainda não apareceu na televisão.

O painel da equipe atualiza entre uma chamada e outra. Bia quer saber se precisa telefonar de novo para o cliente. Antes de escrever código, responda onde ela deve conferir a autorização e por quanto tempo o painel pode ficar desatualizado.

## Duas perguntas, dois formatos

A decisão de liberar exige a fotografia atual e as regras da ordem. A tela da equipe precisa apenas de número e versão, um cartão por liberação. Vamos tornar o atraso visível com uma atualização manual. O painel deste exercício é um registro de liberações. Ele ainda não acompanha início ou conclusão dos serviços.

A solução mais curta seria consultar `liberacoes` diretamente. Com poucos dados e a mesma necessidade de atualização, eu começaria por aí. Bia propôs um ensaio para quando a tela puder ficar desconectada. Vamos simular uma cópia de leitura separada e medir o que ela obriga a fazer.

**Em `src/Dados/Banco.cs`, substitua**

```csharp
                versao INTEGER NOT NULL CHECK(versao > 0)
            );
            """;
        cmd.ExecuteNonQuery();
```

**Por**

```csharp
                versao INTEGER NOT NULL CHECK(versao > 0)
            );
            CREATE TABLE IF NOT EXISTS painel (
                ordem TEXT PRIMARY KEY, versao INTEGER NOT NULL
            );
            """;
        cmd.ExecuteNonQuery();
```

**Arquivo `src/Dados/Painel.cs`**

```csharp
namespace Dados;

public sealed record Cartao(Guid Ordem, int Versao);

public sealed class Painel(Banco banco)
{
    public int Atualizar()
    {
        using var db = banco.Abrir();
        using var cmd = db.CreateCommand();
        cmd.CommandText = """
            INSERT INTO painel(ordem, versao)
            SELECT ordem, versao FROM liberacoes WHERE true
            ON CONFLICT(ordem) DO NOTHING
            """;
        return cmd.ExecuteNonQuery();
    }

    public IReadOnlyList<Cartao> Ler()
    {
        using var db = banco.Abrir();
        using var cmd = db.CreateCommand();
        cmd.CommandText = "SELECT ordem, versao FROM painel ORDER BY ordem";
        using var row = cmd.ExecuteReader();
        var lista = new List<Cartao>();
        while (row.Read()) lista.Add(new Cartao(Guid.Parse(row.GetString(0)), row.GetInt32(1)));
        return lista;
    }
}
```

`Atualizar` lê os recibos confirmados. O [UPSERT do SQLite](https://www.sqlite.org/lang_upsert.html) ignora uma ordem já inserida. O `WHERE true` evita a ambiguidade entre a palavra ON de uma junção e o começo da cláusula de conflito após um SELECT. A chave por ordem continua válida porque a liberação é definitiva.

O retorno conta cartões inseridos nessa passagem. Cada execução percorre a origem toda. Se o volume crescer, mediremos esse custo antes de criar um marcador incremental. Nesse caso precisaríamos garantir também que uma falha entre gravar o cartão e avançar o marcador não perdesse trabalho.

**Arquivo `tests/Checks/PainelTests.cs`**

```csharp
using Aplicacao;
using Dados;
using Orcamentos;
using Xunit;

public class PainelTests
{
    [Fact]
    public void PainelPodeAtrasarSemDesfazerDecisao()
    {
        using var lab = new Laboratorio();
        var balcao = lab.Balcao();
        var painel = new Painel(lab.Banco);
        var id = balcao.Abrir(new Escopo("Tensor", 18500)).Id;
        balcao.Aceitar(id, 1);
        Assert.Equal(0, painel.Atualizar());
        balcao.Receber(id, new Parecer(id.ToString(), 1, "AUT"));

        Assert.True(balcao.Consultar(id).Liberada);
        Assert.Empty(painel.Ler());
        Assert.Equal(1, painel.Atualizar());
        Assert.Equal(0, painel.Atualizar());
        Assert.Equal(new Cartao(id, 1), Assert.Single(painel.Ler()));
    }

    [Fact]
    public void DuasOrdensLiberadasEOutraAguardando()
    {
        using var lab = new Laboratorio();
        var balcao = lab.Balcao();
        var painel = new Painel(lab.Banco);
        var a = balcao.Abrir(new Escopo("Correia", 18000)).Id;
        var b = balcao.Abrir(new Escopo("Tensor", 18000)).Id;
        var c = balcao.Abrir(new Escopo("Bomba", 40000)).Id;
        balcao.Revisar(b, 1, new Escopo("Tensor", 18500));
        balcao.Aceitar(a, 1);
        balcao.Aceitar(b, 2);
        balcao.Aceitar(c, 1);
        balcao.Receber(b, new Parecer(b.ToString(), 2, "AUT"));
        balcao.Receber(a, new Parecer(a.ToString(), 1, "AUT"));
        Assert.Equal(2, painel.Atualizar());
        Assert.Equal(0, painel.Atualizar());
        var cartoes = painel.Ler();
        var esperados = new[] { new Cartao(a, 1), new Cartao(b, 2) };
        Assert.Equal(esperados.OrderBy(x => x.Ordem), cartoes.OrderBy(x => x.Ordem));
        Assert.DoesNotContain(cartoes, x => x.Ordem == c);
        Assert.False(balcao.Consultar(c).Liberada);
    }

    [Fact]
    public void ReconstroiSomenteLiberacoesConfirmadas()
    {
        using var lab = new Laboratorio();
        var balcao = lab.Balcao();
        var painel = new Painel(lab.Banco);
        var id = balcao.Abrir(new Escopo("Correia", 18000)).Id;
        balcao.Revisar(id, 1, new Escopo("Tensor", 18500));
        balcao.Receber(id, new Parecer(id.ToString(), 2, "AUT"));
        balcao.Aceitar(id, 2);
        balcao.Abrir(new Escopo("Bomba", 40000));
        painel.Atualizar();
        using var db = lab.Banco.Abrir();
        using var cmd = db.CreateCommand();
        cmd.CommandText = "DELETE FROM painel";
        cmd.ExecuteNonQuery();
        Assert.Empty(painel.Ler());
        var ficha = new Arquivo(lab.Banco).Obter(id);
        Assert.Equal(1, painel.Atualizar());
        Assert.Equal(new Cartao(id, 2), Assert.Single(painel.Ler()));
        Assert.Equal(ficha, new Arquivo(lab.Banco).Obter(id));
        Assert.Equal(2, Assert.Single(lab.VersoesLiberadas(id)));
    }
}
```

```bash
# Máquina
./m only PainelTests
./m test
```

Confira três casos e 57 no total. Em uma das bancadas, o cliente já autorizou três reparos. Só dois receberam a confirmação da garantia. Antes de ler o teste, escreva num papel qual cartão deveria aparecer para cada ordem. Na primeira atualização, procure a correia na versão 1 e o tensor na versão 2. Na segunda, espere zero cartões novos. Uma consulta que copiasse só o primeiro resultado conseguiria passar com uma ordem liberada. Com duas, faltaria um cartão. Pare na primeira leitura vazia depois da cobertura. Naquele instante a ordem já está liberada. A próxima atualização bem-sucedida faz o painel convergir. Sem alguém para acioná-la, o atraso pode ser indefinido. Um prazo de um minuto exigiria agendamento, observação do atraso e ação quando a atualização falhasse.

## O que dá para reconstruir

Em `ReconstroiSomenteLiberacoesConfirmadas`, apagamos apenas a projeção de um banco temporário. Ela volta a partir dos recibos. Experimente reconstruir a descrição do primeiro orçamento a partir dos mesmos dados. Falta informação.

Separar o modelo de escrita do de leitura é a ideia de [CQRS](https://martinfowler.com/bliki/CQRS.html). Aqui os dois usam o mesmo arquivo. Para [Event Sourcing](https://learn.microsoft.com/en-us/azure/architecture/patterns/event-sourcing), a sequência de eventos persistidos precisaria ser a fonte para reconstruir o estado. A oficina conserva o estado atual e os recibos de liberação. Nunca registrou todas as revisões. A existência de uma classe chamada `ClienteAceitou` não resolve essa lacuna.

## Exercício · Atualizar duas vezes

Troque `DO NOTHING` por `DO UPDATE SET versao=excluded.versao`. Observe a contagem na segunda passagem. Depois desfaça a troca.

**Resposta comentada.** Dois dos três testes falham. No primeiro cenário, a lista continua com um único cartão e a segunda execução afeta uma linha. No cenário com dois cartões, afeta duas. Nenhum dos painéis recebeu uma liberação nova. A interface prometeu contar entradas novas. Verificar apenas o tamanho final da lista deixaria passar a mudança de significado. Bia pode consultar o atendimento agora e atualizar o painel depois.

## O que sobreviveu ao apagão?

Bia apagou os cartões de teste e atualizou o painel. A versão 2 reapareceu. Isso prova que alguém liberou o serviço outra vez? Que vestígios você procuraria?

**Resposta comentada.** Compare a ficha com seu controle antes e depois de atualizar. Depois conte os recibos da ordem e leia a versão. A ficha continua igual, há um único recibo da versão 2 e voltou a existir um cartão. O método leu uma decisão antiga. Se o recibo também tivesse desaparecido, essa consulta não saberia recuperar a data nem as circunstâncias da decisão.

**A seguir** · [12. Dois terminais no balcão](12%20-%20Dois%20terminais%20no%20balc%C3%A3o.md)
