# 7. O turno da manhã

Ao abrir a oficina, Bia encontra uma ordem liberada ontem. Ela confere o papel e liga o computador. A campainha que avisa a equipe deve tocar outra vez?

Nós mesmos poderíamos causar esse ruído. Bastaria carregar a ficha chamando `Aceitar` e `Receber` de novo. Além de inventar acontecimentos nesta manhã, teríamos de fabricar seis revisões para chegar à edição 7.

![A consulta recupera as duas marcas de ontem. Só há nova liberação se a decisão que faltava completar o par hoje.](imagens/amanha.png)

## Escolha o que atravessa a noite

Desenhe dois envelopes. No primeiro, coloque os dados indispensáveis para tomar a **próxima** decisão. No segundo, coloque o que alguém precisaria para auditar **todas** as decisões anteriores. Tente responder quanto custava a edição 3 olhando apenas o primeiro.

**Arquivo `src/Aplicacao/Estado.cs`**

```csharp
using Execucao;

namespace Aplicacao;

public sealed record Estado(Guid Id, int Versao, string Servico, int Centavos,
    bool Aceita, bool Coberta)
{
    public bool Liberada => PoliticaDeLiberacao.Permite(Aceita, Coberta);
}
```

Escolhemos guardar o primeiro envelope. `Estado` registra uma fotografia imutável do atendimento. Para saber se ele está liberado, consultamos a mesma política que a ordem usa. Guardar ainda um terceiro indicador permitiria gravar “liberada” junto de “sem cobertura”.

O uso de uma única marca de aceite para os dois contextos só funciona porque a aplicação aplica o fato local imediatamente. Uma fila entre eles permitiria uma proposta já aceita e uma ordem ainda sem o aceite. Nesse desenho precisaríamos distinguir o que cada lado sabe.

## Retome sem repetir comandos

**Em `src/Orcamentos/Proposta.cs`, substitua**

```csharp
        Id = id;
        Escopo = escopo;
    }

```

**Por**

```csharp
        Id = id;
        Escopo = escopo;
    }

    public static Proposta Retomar(Guid id, int versao, Escopo escopo, bool aceita)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(versao);
        return new Proposta(id, escopo) { Versao = versao, Aceita = aceita };
    }

```

**Em `src/Execucao/Ordem.cs`, substitua**

```csharp
        if (id == Guid.Empty) throw new ArgumentException("Ordem sem número.", nameof(id));
        Id = id;
    }

```

**Por**

```csharp
        if (id == Guid.Empty) throw new ArgumentException("Ordem sem número.", nameof(id));
        Id = id;
    }

    public static Ordem Retomar(Guid id, int versao, bool aceite, bool cobertura)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(versao);
        return new Ordem(id) { Versao = versao, TemAceite = aceite, TemCobertura = cobertura };
    }

```

As operações de fábrica dão nome à diferença entre abrir e retomar. O construtor continua protegendo a identidade da entidade. A fábrica confere que a edição é positiva e só a própria classe atribui os campos privados.

**Em `src/Aplicacao/Atendimento.cs`, substitua**

```csharp
    }

    public ReparoLiberado? Aceitar(int versao)
    {
```

**Por**

```csharp
    }

    private Atendimento(Estado foto)
    {
        var escopo = new Escopo(foto.Servico, foto.Centavos);
        proposta = Proposta.Retomar(foto.Id, foto.Versao, escopo, foto.Aceita);
        ordem = Ordem.Retomar(foto.Id, foto.Versao, foto.Aceita, foto.Coberta);
    }

    public static Atendimento Retomar(Estado foto) => new(foto);

    public Estado Fotografar() =>
        new(Id, Versao, Escopo.Servico, Escopo.Centavos, Aceita, Coberta);

    public ReparoLiberado? Aceitar(int versao)
    {
```

O construtor privado recompõe o escopo com as restrições de hoje. Se amanhã o limite de preço cair, pode haver fotografias antigas válidas que o novo construtor rejeite. Antes de mudar o limite, combine como ler contratos anteriores. Um teste com um arquivo antigo vale mais do que uma aposta sobre o que já existe.

`Retomar` pressupõe dados internos de origem confiável. O programa não verifica se uma autorização realmente foi assinada a partir de um booleano. Por isso jamais ofereceremos um endpoint para o cliente do sistema enviar uma fotografia completa.

## A mesma pergunta em quatro manhãs

**Arquivo `tests/Checks/RetomadaTests.cs`**

```csharp
using Aplicacao;
using Execucao;
using Orcamentos;
using Xunit;

public class RetomadaTests
{
    private readonly Guid id = Guid.NewGuid();

    [Theory]
    [InlineData(false, false)]
    [InlineData(false, true)]
    [InlineData(true, false)]
    [InlineData(true, true)]
    public void ReconstrucaoNaoRepeteLiberacao(bool aceita, bool coberta)
    {
        var estado = new Estado(id, 7, "Tensor", 18000, aceita, coberta);
        var caso = Atendimento.Retomar(estado);
        Assert.Equal(estado, caso.Fotografar());
        var primeiro = caso.Aceitar(7);
        Assert.Equal(estado with { Aceita = true }, caso.Fotografar());
        Assert.Equal(coberta, caso.Liberada);
        Assert.Equal(!aceita && coberta, primeiro is not null);

        // Bia fecha o programa antes de a garantia voltar a ligar.
        caso = Atendimento.Retomar(caso.Fotografar());
        var segundo = caso.Receber(new Parecer(id.ToString(), 7, "AUT"));
        Assert.True(caso.Liberada);
        Assert.Equal(!coberta, segundo is not null);
        var fatos = new[] { primeiro, segundo }.OfType<ReparoLiberado>().ToArray();
        if (aceita && coberta) Assert.Empty(fatos);
        else Assert.Equal(new ReparoLiberado(id, 7), Assert.Single(fatos));
    }

    [Fact]
    public void FotografiaNaoAcompanhaEdicoes()
    {
        var caso = new Atendimento(id, new Escopo("Correia", 18000));
        var foto = caso.Fotografar();
        caso.Revisar(1, new Escopo("Tensor", 18000));
        Assert.Equal("Correia", foto.Servico);
        Assert.Equal(1, foto.Versao);
        Assert.Equal(2, caso.Versao);
    }

    [Fact]
    public void RejeitaEdicaoCorrompida() =>
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            Atendimento.Retomar(new Estado(id, 0, "Tensor", 18000, false, false)));
}
```

```bash
# Máquina
./m only RetomadaTests
./m test
```

Espere seis casos novos e 40 no conjunto. O primeiro teste exige a igualdade da fotografia antes e depois da leitura. Em seguida envia as duas confirmações. Se já tínhamos as duas, esperamos zero liberações novas. Nos outros três cenários falta pelo menos uma, e o par de mensagens completa a ordem uma vez.

## Em qual ligação a campainha toca?

Cubra as duas últimas colunas. A primeira ligação de hoje vem do cliente. A segunda vem da garantia. Na pausa entre as duas, Bia fecha e abre o programa. Diga em voz alta se a equipe ouve a campainha em cada ligação.

| Marcas trazidas de ontem | Cliente aceita | Garantia confirma |
| --- | --- | --- |
| Nenhuma | Silêncio | Toca |
| Só cobertura | Toca | Silêncio |
| Só aceite | Silêncio | Toca |
| Aceite e cobertura | Silêncio | Silêncio |

Comece pela segunda linha. O “sim” do cliente completa o par. Quando a garantia repete a confirmação, a equipe já recebeu o aviso. Somar os avisos ao fim do dia esconderia uma troca de horário. Por isso o teste olha `primeiro` e `segundo` separadamente. A campainha representa a devolução de `ReparoLiberado` ao chamador. Ainda não enviamos aviso a ninguém.

Por que fotografar e retomar de novo? A proposta guarda o aceite e a ordem também precisa conhecê-lo. Se a proposta lembrar e a ordem esquecer, o papel impresso pode parecer correto. Quando a cobertura chegar, a ordem ficará esperando um aceite que já recebemos.

## Exercício · A assinatura esquecida

Na fábrica de `Proposta`, troque `Aceita = aceita` por `Aceita = false`. Qual verificação acusa o erro antes de o telefone tocar?

**Resposta comentada.** A igualdade das fotografias falha nas duas situações com aceite anterior. A ordem ainda pode guardar a marca enquanto a proposta a perdeu. O teste revela uma divergência entre os dois modelos antes de qualquer comando novo. Restaure a atribuição. O preço da edição 3 continua desconhecido. Esse requisito exigiria outro registro.

**A seguir** · [8. Duas escritas na mesma versão](08%20-%20Duas%20escritas%20na%20mesma%20vers%C3%A3o.md)
