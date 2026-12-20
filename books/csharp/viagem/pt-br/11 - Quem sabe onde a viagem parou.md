# 11. Quem sabe onde a viagem parou

A atendente que iniciou o pacote foi embora. A pessoa do próximo turno encontra “quarto reservado” e “pagamento realizado”. O que fazer agora? A resposta exige procurar uma passagem já emitida, tentar a emissão ou aguardar uma resposta?

A agência pode guardar a próxima responsabilidade numa ficha de andamento. Essa ficha descreve o que ainda falta à agência. O registro do hotel continua sendo a autoridade sobre a reserva. A viação continua dizendo se há passagem.

## Leia os verbos como tarefas em aberto

Na [orquestração de uma saga](https://learn.microsoft.com/en-us/azure/architecture/patterns/saga), um coordenador conhece a sequência e indica o trabalho seguinte. O quadro desta agência usa verbos para as etapas a executar e resultados para as etapas encerradas. Quando aparece `cobrar`, o quarto já foi reservado. Quando aparece `embarcar`, o pagamento já aconteceu e o que falta é obter a passagem.

![O fluxo parte da hospedagem, cobra e tenta emitir a passagem. A aceitação confirma a viagem. A recusa leva ao estorno e à liberação do quarto. Uma falha transitória mantém a etapa pendente.](imagens/estados.png)

O desenho cobre o caminho que começa com um quarto disponível. Se a pousada recusar já no primeiro passo, o contrato desta bancada permite encerrar sem cobrar. Percorra os dois caminhos com o dedo antes de procurar os retornos no código.

## Avance um passo por vez

Em `aulas/11.cs`, cada invocação lê a ficha do coordenador. `Iniciar` só cria a primeira linha caso ela esteja ausente. O hotel recebe HTTP, o caixa é um módulo local com armazenamento próprio e a viação atende por gRPC. A agência grava o próximo passo depois de reconhecer a resposta.

```csharp
using Grpc.Core;

static partial class Viagem
{
    static async Task<string> Avancar(HttpClient hotel, string terminal, string id, bool erro = false,
                                      Action<StatusCode>? semResposta = null)
    {
        await Iniciar("central", id, "hospedar");
        string de = await Estado("central", id);
        string para;
        switch (de)
        {
            case "hospedar":
                using (var r = await hotel.PutAsync("/quartos/" + id, null))
                {
                    if ((int)r.StatusCode == 409) para = "recusada";
                    else { r.EnsureSuccessStatusCode(); para = "cobrar"; }
                }
                break;
            case "cobrar":
                await Iniciar("caixa", id, "pago");
                if (await Estado("caixa", id) != "pago") return de;
                para = erro ? "confirmada" : "embarcar";
                break;
            case "embarcar":
                try
                {
                    var resposta = await Pedir(terminal, id);
                    para = resposta.Aceita ? "confirmada" : "estornar";
                }
                catch (RpcException ex) when (ex.StatusCode is StatusCode.Unavailable
                                                   or StatusCode.DeadlineExceeded)
                {
                    semResposta?.Invoke(ex.StatusCode);
                    return de;
                }
                break;
            default: return de;
        }
        await Mudar("central", id, de, para);
        return await Estado("central", id);
    }

    public static async Task Aula11(bool erro, string[] args)
    {
        await Preparar();
        await using var h = Hotel();
        using var hotel = await Cliente(h);
        await using var linha = await Terminal();
        List<string> passos = [];
        for (int i = 0; i < 4; i++)
        {
            passos.Add(await Avancar(hotel, linha.Urls.Single(), "V7", erro));
            if (await Estado("central", "V7") != passos[^1])
                throw new Exception("etapa só na resposta");
        }
        foreach (var (id, registro, proximo) in new[] {
            ("V8", "pago", "embarcar"), ("V9", "estornado", "cobrar") })
        {
            await Avancar(hotel, linha.Urls.Single(), id);
            await Iniciar("caixa", id, registro);
            if (await Avancar(hotel, linha.Urls.Single(), id) != proximo ||
                await Estado("caixa", id) != registro || await Estado("onibus", id) != "ausente")
                throw new Exception("pagamento não conferido");
        }
        Console.WriteLine(string.Join(" → ", passos));
        Exigir(passos.SequenceEqual(["cobrar", "embarcar", "confirmada", "confirmada"]) &&
            await Estado("onibus", "V7") == "emitida", "etapa esquecida");
    }
}
```

```bash
docker compose run --rm -T dev bash montar 11 aula
docker compose run --rm -T dev bash montar 11 erro

./m aula 11
./m erro 11
docker compose run --rm -T dev bash validar 11
```

A sequência correta termina com duas leituras de `confirmada`. A quarta chamada exercita um estado terminal. Ela não deve comprar uma nova passagem. Na versão de erro, o passo de cobrar pula diretamente para a confirmação. Se conferíssemos somente o último estado da agência, o teste aprovaria uma viagem sem lugar. Por isso a prova consulta também a emissão de quem opera o ônibus.

## Duas cobranças que não criam uma linha

A central voltou ao passo `cobrar`. No caixa, V8 está paga e V9 já teve o estorno. As duas chamadas a `Iniciar` devolvem `false` porque já encontraram um registro. Esse retorno só responde se uma linha nova entrou. Qual passageiro pode avançar?

Consulte o estado antes de autorizar a emissão. Em V8, o pagamento anterior permite seguir sem cobrar de novo. Em V9, preservamos a pendência e não alteramos o caixa. Deixar `cobrar` à vista é uma barreira para investigação. Um serviço real precisaria avisar quem trata o impasse e limitar as tentativas. A consulta é suficiente para este ensaio sequencial. Ela não reserva o pagamento contra um estorno concorrente.

## Quando ficar parado é a decisão certa

Se o pedido gRPC exceder o prazo, a viação pode já ter registrado a emissão. Repetimos depois com a mesma identidade. Uma recusa explícita segue para `estornar`. Uma política operacional precisa fixar até quando tentar, quando consultar o fornecedor e quando envolver o plantão. O exemplo escolhe manter a pendência observável.

A atualização condicionada pelo estado anterior impede que uma resposta atrasada sobrescreva um avanço diferente. Sozinha ela não impede duas instâncias de chamar o fornecedor ao mesmo tempo. Os parceiros precisam reconhecer a repetição. Uma equipe pode ainda reservar temporariamente o trabalho para um agente por vez.

O que mudaria se a agência pudesse segurar a passagem antes da cobrança? Poderíamos reduzir o número de estornos e passar a lidar com o vencimento da poltrona bloqueada. Alterar a ordem das etapas também altera as situações que exigem reparo.

---

[Quando todos reagem a um fato](10%20-%20Quando%20todos%20reagem%20a%20um%20fato.md) · [Sumário](Sum%C3%A1rio.md) · [Cancelar também é uma operação](12%20-%20Cancelar%20tamb%C3%A9m%20%C3%A9%20uma%20opera%C3%A7%C3%A3o.md)
