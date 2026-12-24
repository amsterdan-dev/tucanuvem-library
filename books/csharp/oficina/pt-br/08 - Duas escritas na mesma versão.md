# 8. Duas escritas na mesma versão

Rui grava o aceite às dez. Bia grava a cobertura às dez e um. Cada um tem certeza de que trabalhou na primeira versão. O computador conta duas alterações. Quem se enganou?

## Separe os dois contadores

Trace a mesma linha do tempo com uma coluna para o número impresso na proposta e outra para a ficha guardada pelo sistema.

| Operação | Versão do orçamento | Controle de gravação |
| --- | ---: | ---: |
| Abrir | 1 | 0 |
| Receber PEN | 1 | 0 |
| Aceitar | 1 | 1 |
| Receber AUT | 1 | 2 |
| Repetir AUT | 1 | 2 |

A versão permite dizer ao cliente qual oferta ele aceitou. O controle permite descobrir se outra pessoa escreveu depois da leitura que serviu de base ao meu trabalho. Usar a versão como controle deixaria passar duas alterações concorrentes da mesma edição. Usar o controle no PDF tornaria o PDF obsoleto ao receber uma cobertura.

## Um serviço de aplicação por fora dos modelos

**Arquivo `src/Aplicacao/Recepcao.cs`**

```csharp
using Execucao;
using Orcamentos;

namespace Aplicacao;

public sealed record Leitura(Estado Foto, long Controle)
{
    public static void ConferirAbertura(Estado inicial)
    {
        var escopo = new Escopo(inicial.Servico, inicial.Centavos);
        if (new Atendimento(inicial.Id, escopo).Fotografar() != inicial)
            throw new ArgumentException("A ficha deve começar sem decisões.", nameof(inicial));
    }

    public void ConferirMudanca(Estado atual, ReparoLiberado? fato)
    {
        if (Foto.Liberada || Foto.Id != atual.Id)
            throw new ArgumentException("Ficha encerrada ou de outro atendimento.", nameof(atual));

        var revisao = Foto.Servico != atual.Servico || Foto.Centavos != atual.Centavos;
        if (revisao)
        {
            var caso = Atendimento.Retomar(Foto);
            caso.Revisar(Foto.Versao, new Escopo(atual.Servico, atual.Centavos));
            if (atual != caso.Fotografar()) throw new ArgumentException(nameof(atual));
        }
        else
        {
            var novoAceite = !Foto.Aceita && atual == (Foto with { Aceita = true });
            var novaCobertura = !Foto.Coberta && atual == (Foto with { Coberta = true });
            if (!novoAceite && !novaCobertura)
                throw new ArgumentException("Esperava uma confirmação da versão lida.", nameof(atual));
        }

        // No capítulo 10 vamos conferir o recibo.
    }
}
public sealed class ConflitoDeGravacao : InvalidOperationException;

public interface IAtendimentos
{
    void Incluir(Estado inicial);
    Leitura Obter(Guid id);
    void Salvar(Leitura anterior, Estado atual, ReparoLiberado? fato);
}

public sealed class Recepcao(IAtendimentos casos)
{
    public Estado Abrir(Escopo escopo)
    {
        var foto = new Atendimento(Guid.NewGuid(), escopo).Fotografar();
        casos.Incluir(foto);
        return foto;
    }

    public Estado Consultar(Guid id) => casos.Obter(id).Foto;

    public Estado Aceitar(Guid id, int versao) =>
        Alterar(id, caso => caso.Aceitar(versao));

    public Estado Receber(Guid id, Parecer parecer) =>
        Alterar(id, caso => caso.Receber(parecer));

    public Estado Revisar(Guid id, int versao, Escopo novo) =>
        Alterar(id, caso => { caso.Revisar(versao, novo); return null; });

    private Estado Alterar(Guid id, Func<Atendimento, ReparoLiberado?> decidir)
    {
        var leitura = casos.Obter(id);
        var caso = Atendimento.Retomar(leitura.Foto);
        var fato = decidir(caso);
        var atual = caso.Fotografar();
        if (atual != leitura.Foto) casos.Salvar(leitura, atual, fato);
        return atual;
    }
}
```

Siga `Receber` até `Alterar`. A recepção pede a leitura, reconstitui um atendimento, entrega a decisão a ele e compara as fotografias. Se mudou, pede ao repositório que salve o estado e a eventual liberação numa operação indivisível. Se o comando falhar, descartamos o atendimento daquela tentativa. Nenhum desses passos precisa interpretar AUT outra vez.

Imagine que alguém chame o repositório diretamente com uma ficha já liberada. Onde ficaria o recibo? Em `ConferirAbertura`, comparamos a foto com a de um atendimento novo. As duas decisões começam pendentes na versão 1.

Para salvar, `ConferirMudanca` distingue uma revisão de uma nova confirmação. A revisão passa pela própria regra do atendimento. Para uma confirmação, `with` deixa todos os outros campos intactos. Isso impede retirar uma decisão, misturar versões ou reabrir uma ordem liberada por uma troca de fotografia. A conferência entre essa mudança e o recibo virá depois da primeira gravação em banco.

`IAtendimentos` define o acesso que os casos de uso precisam. É um repositório orientado a este fluxo. Optamos por carregar o par de raízes numa fotografia e exigir um único controle. Isso acopla sua persistência. Uma alternativa seria ter um único agregado se a equipe descobrisse que ambos sempre mudam juntos e usam a mesma linguagem.

[Vaughn Vernon discute limites e consistência de agregados](https://www.dddcommunity.org/library/vernon_2011/). Trate o custo de coordenar mais de uma raiz como pista para revisar o modelo. Aqui, exigir liberação imediata, compartilhar o processo e manter as duas linguagens tornou aceitável a transação local. Dar autonomia de implantação às equipes mudaria essa conta.

## Compare as fronteiras

```text
Recepção ── lê e tenta salvar ── IAtendimentos
    │                                  │
    └─ Atendimento                     └─ uma transação local
        ├─ Proposta + Escopo               ├─ ficha das duas raízes
        └─ Ordem                           └─ recibo, se houve liberação
```

Circule `Proposta` e `Escopo` juntos. Eles precisam proteger a assinatura de uma troca de preço. Circule `Ordem` em separado. Ela precisa reconhecer as duas origens mesmo quando muda a ordem das ligações. Agora circule a escrita inteira à direita. O último círculo é maior porque o piloto não tolera que a ficha avance uma versão enquanto a ordem continua apta a receber confirmações da anterior.

Se outra equipe assumisse Execução em um banco separado, uma opção seria introduzir uma fase de revisão pendente. A aplicação só confirmaria a mudança ao balcão depois que Execução bloqueasse a edição antiga. Seria preciso definir o que fazer se uma mensagem se perdesse ou uma liberação ganhasse a corrida. Apenas trocar a chamada local por uma publicação em fila deixaria a janela aberta.

## Experimente o contrato em memória

**Arquivo `tests/Checks/Memoria.cs`**

```csharp
using Aplicacao;
using Execucao;

public sealed class Memoria : IAtendimentos
{
    private readonly Dictionary<Guid, Leitura> dados = [];
    public List<ReparoLiberado> Fatos { get; } = [];

    public void Incluir(Estado inicial)
    {
        Leitura.ConferirAbertura(inicial);
        dados.Add(inicial.Id, new Leitura(inicial, 0));
    }
    public Leitura Obter(Guid id) => dados[id];

    public void Salvar(Leitura anterior, Estado atual, ReparoLiberado? fato)
    {
        anterior.ConferirMudanca(atual, fato);
        if (Obter(atual.Id) != anterior) throw new ConflitoDeGravacao();
        dados[atual.Id] = new Leitura(atual, anterior.Controle + 1);
        if (fato is not null) Fatos.Add(fato);
    }
}
```

A implementação de teste compara a leitura anterior inteira e coleciona fatos para inspeção. O dicionário atende aos exemplos sequenciais. Dois acessos simultâneos poderiam passar pela comparação antes da atribuição. Vamos exigir a comparação dentro da escrita no próximo capítulo.

**Arquivo `tests/Checks/RecepcaoTests.cs`**

```csharp
using Aplicacao;
using Execucao;
using Orcamentos;
using Xunit;

public class RecepcaoTests
{
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void UmaVersaoDuasEscritasUmaLiberacao(bool aceitePrimeiro)
    {
        var dados = new Memoria();
        var balcao = new Recepcao(dados);
        var id = balcao.Abrir(new Escopo("Correia", 18000)).Id;
        var mensagem = new Parecer(id.ToString(), 1, "AUT");
        if (aceitePrimeiro) balcao.Aceitar(id, 1);
        balcao.Receber(id, mensagem);
        balcao.Aceitar(id, 1);
        balcao.Receber(id, mensagem);

        var leitura = dados.Obter(id);
        Assert.Equal(1, leitura.Foto.Versao);
        Assert.Equal(2L, leitura.Controle);
        Assert.True(leitura.Foto.Liberada);
        Assert.Equal(new ReparoLiberado(id, 1), Assert.Single(dados.Fatos));
    }

    [Fact]
    public void PendenciaNaoConsomeGravacao()
    {
        var dados = new Memoria();
        var balcao = new Recepcao(dados);
        var id = balcao.Abrir(new Escopo("Correia", 18000)).Id;
        balcao.Receber(id, new Parecer(id.ToString(), 1, "PEN"));
        Assert.Equal(0L, dados.Obter(id).Controle);
        Assert.Empty(dados.Fatos);
    }

    [Fact]
    public void LeituraAntigaNaoApagaAceite()
    {
        var dados = new Memoria();
        var balcao = new Recepcao(dados);
        var id = balcao.Abrir(new Escopo("Correia", 18000)).Id;
        var antiga = dados.Obter(id);
        balcao.Aceitar(id, 1);
        Assert.Throws<ConflitoDeGravacao>(() =>
            dados.Salvar(antiga, antiga.Foto with { Coberta = true }, null));
        Assert.True(balcao.Consultar(id).Aceita);
    }
}
```

```bash
# Máquina
./m only RecepcaoTests
./m test
```

São quatro casos novos e 44 ao todo. Observe o uso de `with`. Ele cria uma cópia da fotografia, o que nos permite simular uma tentativa de gravação velha sem abrir um atalho para editar a entidade.

## Exercício · O custo de salvar sempre

Retire apenas `if (atual != leitura.Foto)`, mantendo a chamada a `Salvar`. Rode os testes do balcão.

**Resposta comentada.** Três dos quatro casos falham. Em `PendenciaNaoConsomeGravacao`, o balcão tenta salvar a pendência PEN sem mudança e `ConferirMudanca` recusa a escrita antes da contagem. Nas duas linhas de `UmaVersaoDuasEscritasUmaLiberacao`, o primeiro pedido repetido depois da liberação tenta gravar uma ficha encerrada. Conforme a ordem de chegada, esse pedido é o aceite ou a cobertura. O teste da leitura antiga continua passando.

Restaure a condição e confira os quatro casos. Uma pendência ou uma confirmação repetida deve voltar ao cliente sem exceção nem escrita. A abertura é diferente. Cada chamada a `Abrir` cria uma identidade nova. Repetir uma abertura após perder a resposta ainda pode criar dois casos.

## Uma pergunta para o turno seguinte

Bia abre uma ficha. Rui registra o aceite do cliente para a versão 1. Bia muda o preço e registra apenas a cobertura da garantia para a versão 2. Uma nova mudança de preço leva à versão 3. Bia e Rui consultam a ficha. Qual é o controle de gravação? O que muda se o cliente aceitar a versão 3 e Rui registrar essa decisão?

**Resposta comentada.** A ficha nasce com controle 0. O primeiro aceite leva a 1, a primeira revisão a 2, a cobertura a 3 e a segunda revisão a 4. As duas consultas deixam a versão em 3 e o controle em 4. O novo aceite leva o controle a 5. A oferta continua na versão 3 e ainda falta a cobertura dessa edição. Comparar apenas a versão deixaria passar uma escrita baseada no controle 4.

**A seguir** · [9. A ficha e o recibo](09%20-%20A%20ficha%20e%20o%20recibo.md)
