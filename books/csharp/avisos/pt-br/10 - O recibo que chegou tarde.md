# 10. O recibo que chegou tarde

O novo fornecedor aceita consultar o histórico por ID, mas cobra por envio e não deduplica pedidos. A central obteve sucesso no POST e caiu antes de concluir a reserva. A mensagem voltou para a fila. Como descobrir o que aconteceu sem pagar por uma segunda entrega?

## Consulte uma evidência independente

O `GET` precisa responder sobre o efeito de uma operação identificada. Acrescente ao transporte uma leitura pelo cliente simples. Um 404 deixa a pergunta em aberto. Outras falhas técnicas continuam visíveis a quem chamou. Um fornecedor real precisaria especificar atraso de atualização, retenção do histórico e significado do recibo.

**Em `src/Fluxo/Transporte.cs`, substitua**

```csharp
        resposta.EnsureSuccessStatusCode();
    }
}
```

**Por**

```csharp
        resposta.EnsureSuccessStatusCode();
    }

    public async Task<Prova?> Consultar(Guid id, CancellationToken ct)
    {
        using var http = fabrica.CreateClient("simples");
        using var resposta = await http.GetAsync($"historico/{id}", ct);
        if (resposta.StatusCode == System.Net.HttpStatusCode.NotFound) return null;
        resposta.EnsureSuccessStatusCode();
        return await resposta.Content.ReadFromJsonAsync<Prova>(ct);
    }
}

public sealed record Prova(string Texto, bool ComChave, int Tentativas, int Efeitos);
```

Nossa regra de conciliação só atua em reservas incertas. O histórico deve ter um efeito, o mesmo texto e o contrato sem chave. Qualquer divergência pede revisão. Repare que `revisar` é a orientação ao operador. O banco conserva `incerto` até obter uma prova suficiente.

**Arquivo `src/Fluxo/Conciliar.cs`**

```csharp
namespace Fluxo;

public sealed class Conciliar(Banco banco, Transporte transporte)
{
    public async Task<string> Executar(Guid id, CancellationToken ct)
    {
        var local = banco.Consultar(id);
        if (local is null) return "ausente";
        if (local.Estado != "incerto") return local.Estado;
        var prova = await transporte.Consultar(id, ct);
        if (prova is null) return "incerto";
        if (prova.Efeitos != 1 || prova.ComChave || prova.Texto != local.Aviso.Texto)
            return "revisar";
        banco.Concluir(id);
        return "concluido";
    }
}
```

**Em `src/Central/Comandos.cs`, substitua**

```csharp
            return 0;
        }
        return 2;
    }
```

**Por**

```csharp
            return 0;
        }
        if (args is ["conciliar", var busca] && Guid.TryParse(busca, out var operacao))
        {
            Console.WriteLine(await new Conciliar(banco, transporte).Executar(operacao, ct));
            return 0;
        }
        return 2;
    }
```

Quando já existe conclusão, a consulta local basta. Isso permite executar a conciliação novamente. O teste pede a decisão duas vezes e confere no provedor quantas chamadas de envio realmente ocorreram.

**Arquivo `tests/Checks/ConciliacaoTests.cs`**

```csharp
using Fluxo;
using Xunit;

public class ConciliacaoTests
{
    [Theory]
    [InlineData(0, "incerto")]
    [InlineData(1, "concluido")]
    [InlineData(2, "revisar")]
    public async Task ConsultaSemReenviar(int quantidade, string esperado)
    {
        var ct = TestContext.Current.CancellationToken;
        using var lab = new Laboratorio();
        using var remoto = new Parceiro();
        var a = lab.Novo(false);
        Assert.Equal("enviar", lab.Banco.Reservar(a));
        for (int i = 0; i < quantidade; i++) await remoto.Transporte.Enviar(a, ct);
        var servico = new Conciliar(lab.Banco, remoto.Transporte);
        Assert.Equal(esperado, await servico.Executar(a.Id, ct));
        Assert.Equal(esperado, await servico.Executar(a.Id, ct));
        var estado = lab.Banco.Consultar(a.Id)!.Estado;
        Assert.Equal(quantidade == 1 ? "concluido" : "incerto", estado);
        if (quantidade > 0)
            Assert.Equal(quantidade, (await remoto.Conferir(a.Id, ct)).Tentativas);
    }

    [Fact]
    public async Task DivergenciaExigeRevisao()
    {
        var ct = TestContext.Current.CancellationToken;
        using var lab = new Laboratorio();
        using var remoto = new Parceiro();
        var a = lab.Novo(false);
        lab.Banco.Reservar(a);
        await remoto.Transporte.Enviar(a with { Texto = "Diferente" }, ct);
        var servico = new Conciliar(lab.Banco, remoto.Transporte);
        Assert.Equal("revisar", await servico.Executar(a.Id, ct));
        Assert.Equal("incerto", lab.Banco.Consultar(a.Id)!.Estado);
    }
}
```

## Marque a hora da queda

Deixe `./m provedor` rodando em A. Como ele observa apenas o projeto web, faça as mudanças acima em `Fluxo`, `Central` e `Checks`. Durante a experiência, evite editar o provedor. Use uma fila sem as cópias da aula anterior e um ID novo.

```bash
# Máquina B
./m only ConciliacaoTests
./m test
id=10000000-0000-0000-0000-000000000002
./m central novo "$id" sem "Retorno confirmado"
./m central publicar
./m central consumir aceito || echo "$?"
./m central consumir
./m central estado "$id"
./m central conciliar "$id"
./m central conciliar "$id"
```

Espere 39 testes. A primeira leitura termina com 92. Na reentrega, `incerto` aparece no consumidor e na consulta local. A cópia pode sair da fila porque a necessidade de investigar já está durável na entrada. As duas conciliações devolvem `concluido`. Se a leitura inicial voltar `vazio` imediatamente após a queda, aguarde o broker perceber o fechamento e repita apenas `consumir`.

## E se o provedor esquecer

Um reinício do simulador entre o envio e a consulta apaga a prova. Em produção, o fornecedor pode ter uma janela de retenção menor que o tempo de investigação. Registre o ID, a hora e a tentativa de consulta em uma fila de atendimento restrita. Defina quem pode autorizar um novo envio. Nosso piloto deixa essa decisão fora da automação.

**Desafio.** Considere três retornos do histórico. Um 404, dois efeitos para o texto correto e um efeito para outro texto. Qual deles libera o reenvio?

**Resposta comentada.** Nenhum. O primeiro conserva a dúvida. Os demais pedem revisão. Faça a consulta tratar 404 como conclusão e rode a classe. O caso com zero tentativas denuncia o falso sucesso. Restaure a regra antes de avançar.

**A seguir** · [11. Uma mensagem que sempre falha](11%20-%20Uma%20mensagem%20que%20sempre%20falha.md)
