# 40. Três aparelhos na recepção

“Na vistoria foram oito aparelhos. Preciso de orçamento para limpar só os três da recepção.”

Desligue a tela por um instante. Sublinhe o serviço, o local e o conjunto que deve ser cobrado. A prestadora Brisa atende o Hotel Lago pelo contrato L1. Cada limpeza unitária custa R$ 90. Outra prestadora tem um contrato com o mesmo identificador, a outro preço. Você recebeu apenas a sessão da Brisa.

## Sua entrega antes de ler a resolução

Abra uma pasta irmã vazia, por exemplo `Oficina Resma`. Com o editor copie os fontes da solução que você mesmo construiu, testes, manifestos, locks, scripts e composições. Não copie `.nome`, `.perfil`, `.entrega`, saídas de compilação ou bancos. Rode `chmod +x m` e `./m preparar` na nova raiz. Pare a mesa anterior se for usar a mesma porta.

1. Projete uma proposta que possa representar quantidade ausente. Aponte a ocorrência da frase que serve de evidência. Escolha fazer leitura manual, por regra ou por modelo.
2. Escreva o menor serviço que verifica o contrato **na empresa autenticada**, exige revisão do local e calcula com inteiros. A proposta não pode informar o preço.
3. Prepare duas contraprovas independentes. Uma troca a quantidade da limpeza pela da vistoria. Outra troca o contrato sem mexer no número de aparelhos. Teste também recusa de um contrato ausente.
4. Registre o resultado antes de conferir a solução. Explique por que comparar só o valor total pode esconder a causa de uma reclamação.

Pare aqui até ter uma tentativa executável. Um primeiro teste útil usa a mesma frase sem o trecho final. Se o sistema responder “oito”, que parte do pedido ele inventou?

## Uma resolução comentada

Vamos escolher o caminho manual como controle. Uma sugestão futura pode preencher um candidato, mas o operador confirma a relação entre local e quantidade. A sessão fictícia aqui é criada no teste. Em uma API, derive a empresa como no capítulo 12. O exemplo fica dentro do projeto de testes da cópia. Assim podemos experimentar o domínio sem publicar uma rota de manutenção na distribuidora.

**Arquivo `tests/Resma.Tests/Manutencao.cs`**

```csharp
public record Visita(string Servico, string Local, int? Quantidade, string Trecho);
public record Ordem(string Local, int Quantidade, int Unitario, int Total);

public class Prestadora(string empresa)
{
    public Ordem? Conferir(string contrato, string texto, Visita v, bool confirmado)
    {
        int? preco = (empresa, contrato, v.Servico) switch {
            ("Brisa","L1","limpeza") => 9000,
            ("Serra","L1","limpeza") => 24000,
            _ => null
        };
        var apoio = Apoio.Localizar(1,"local e quantidade",texto,v.Trecho);
        if (!confirmado || apoio.Inicio == null || preco == null ||
            v.Local != "recepção" || !v.Trecho.Contains(v.Local, StringComparison.Ordinal) ||
            v.Quantidade is not (>= 1 and <= 999)) return null;
        var linha = new Linha(v.Quantidade.Value, 1, preco.Value);
        return new(v.Local, linha.Quantidade, linha.Centavos, linha.Total);
    }
}

public class Manutencao
{
    const string Texto = "Na vistoria foram oito aparelhos. Preciso de orçamento para limpar só os três da recepção.";
    readonly Visita atual = new("limpeza","recepção",3,"três da recepção");

    [Fact]
    public void CobraOServicoAtual()
    {
        var empresa = new Prestadora("Brisa");
        var ordem = empresa.Conferir("L1",Texto,atual,true)!;
        Assert.Equal(3, ordem.Quantidade);
        Assert.Equal(9000, ordem.Unitario);
        Assert.Equal(27000, ordem.Total);
        Assert.Null(empresa.Conferir("L2",Texto,atual,true));
        Assert.Null(empresa.Conferir("L1",Texto,atual,false));
        Assert.Null(empresa.Conferir("L1","Na vistoria foram oito aparelhos.",atual,true));
        Assert.Null(empresa.Conferir("L1",Texto,atual with { Quantidade = null },true));
    }

    [Fact]
    public void MesmoTotalDuasCausas()
    {
        var erroHumano = new Prestadora("Brisa").Conferir("L1", Texto,
            atual with { Quantidade = 8 }, true)!;
        var outroContrato = new Prestadora("Serra").Conferir("L1", Texto, atual, true)!;
        Assert.Equal(72000, erroHumano.Total);
        Assert.Equal(erroHumano.Total, outroContrato.Total);
        Assert.NotEqual(erroHumano.Quantidade, outroContrato.Quantidade);
        Assert.NotEqual(erroHumano.Unitario, outroContrato.Unitario);
    }
}
```

Execute `./m testar` e `./m integrar`. Agora troque **só na primeira prova** a quantidade por oito. Espere falha no campo quantidade. Restaure e troque a prestadora para Serra. A quantidade passa e a primeira diferença aparece no preço unitário. Restaure Brisa. Confira a tabela que explica a reclamação.

| Situação | Quantidade | Unitário | Total |
| --- | ---: | ---: | ---: |
| Pedido confirmado | 3 | R$ 90 | R$ 270 |
| Leitura da vistoria | 8 | R$ 90 | R$ 720 |
| Outra tabela | 3 | R$ 240 | R$ 720 |

O segundo teste chama dois serviços independentes no laboratório. Uma resposta da Brisa nunca precisa trazer a tabela da Serra. O erro humano foi deliberadamente aceito para revelar um limite. Presença do trecho e caixa de confirmação não provam que 8 corresponde a “três”. Antes de automatizar, acrescente uma comparação independente ou peça nova revisão ao detectar divergência. Não aprenda a regra “escolha sempre o último número”. A escola já mostrou o contraexemplo.

## Volte à escola e depois escolha sua aplicação

Na pasta original, use `./m integrar` e `./m navegador`. Demonstre a revisão vencida, a compra corrigida e a recuperação de um único recibo. Se quiser comparar com a edição, o [projeto de referência](https://github.com/amsterdan-dev/tucanuvem-library/tree/main/books/csharp/resma/project) guarda a resolução de manutenção entre os testes, sem alterar o servidor. O material do livro basta para construir o projeto.

Escolha um caso de e-commerce, site institucional ou ERP. Escreva duas mensagens quase iguais que exigem decisões diferentes. Por exemplo, “trocar duas das cinco peças” e “trocar cinco peças em duas remessas”. Faça a conta antes de programar. Separe o que veio da pessoa, o que a aplicação verificou e o que alguém precisou decidir.

Você está pronto para levar a ideia adiante quando conseguir explicar e mostrar, com uma falha recuperável, estas quatro coisas.

- O que continua funcionando quando o modelo desaparece.
- Qual sugestão parece boa, mas produziria um resultado caro.
- Qual dado autorizado impede a empresa errada de determinar o preço.
- Qual observação faria você retirar a assistência amanhã.

A melhor demonstração de Clara começa com a mensagem da escola e termina com um recibo que ela consegue defender linha por linha. Agora você tem como construir a mesma prova para o seu usuário.

[Sumário](Sum%C3%A1rio.md)
