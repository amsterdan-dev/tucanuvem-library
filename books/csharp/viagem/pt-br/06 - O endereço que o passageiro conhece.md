# 6. O endereço que o passageiro conhece

Nina tem um código de viagem. Para descobrir se a pousada guardou o quarto, ela deveria conhecer também o computador que está atendendo as reservas naquele momento?

Trocar o computador da pousada é uma decisão interna. O código V7 continua sendo a forma de Nina identificar o pedido. Vamos dar à agência um endereço estável de consulta e permitir que ela encontre o fornecedor a cada momento.

## Separe duas listas

Uma lista responde quais operações o passageiro pode solicitar. A outra relaciona os nomes dos serviços aos endereços atuais. O componente que recebe a chamada do cliente e a encaminha é um [gateway de API](https://learn.microsoft.com/en-us/azure/architecture/microservices/design/gateway). Localizar um destino a partir do nome é descoberta de serviços. O primeiro pode usar a segunda sem que o passageiro conheça a organização interna.

No capítulo anterior a viação escolheu uma porta livre. Agora o hotel faz o mesmo. Em `aulas/06.cs` registre a porta efetivamente escolhida com o nome `hospedagem`. O dicionário é o menor catálogo útil para esse teste. Ele só muda entre chamadas. Um catálogo atualizado concorrentemente exigiria sincronização ou versões imutáveis.

```csharp
static partial class Viagem
{
    public static async Task Aula06(bool erro, string[] args)
    {
        await Preparar();
        await using var hotel = Hotel();
        using var fornecedor = await Cliente(hotel);
        using var reserva = await fornecedor.PutAsync("/quartos/V7", null);
        var destinos = new Dictionary<string, Uri> { ["hospedagem"] = fornecedor.BaseAddress! };
        await using var entrada = Servidor();
        entrada.MapGet("/viagens/{id}", async (string id) =>
        {
            if (!destinos.TryGetValue("hospedagem", out var uri))
                return erro ? Results.Text("reservado") : Results.StatusCode(503);
            string estado = await fornecedor.GetStringAsync(new Uri(uri, "/quartos/" + Uri.EscapeDataString(id)));
            return Results.Text("quarto=" + estado);
        });
        using var agencia = await Cliente(entrada);
        string antes = await agencia.GetStringAsync("/viagens/V7");
        destinos.Remove("hospedagem");
        using var depois = await agencia.GetAsync("/viagens/V7");
        bool nome = (await Dns.GetHostAddressesAsync("db")).Length > 0;
        Console.WriteLine($"{antes} sem destino={(int)depois.StatusCode} DNS={nome}");
        if (erro && (antes != "quarto=reservado" || !nome || (int)depois.StatusCode != 200 ||
                     await depois.Content.ReadAsStringAsync() != "reservado"))
            throw new Exception("controle do destino");
        Exigir(antes == "quarto=reservado" && (int)depois.StatusCode == 503 && nome,
               "destino adivinhado");
    }
}
```

```bash
docker compose run --rm -T dev bash montar 06 aula
docker compose run --rm -T dev bash montar 06 erro

./m aula 06
./m erro 06
docker compose run --rm -T dev bash validar 06
```

A primeira chamada de fora entra em `/viagens/V7` e chega ao hotel por `/quartos/V7`. O prefixo na resposta é importante. O gateway conhece o estado do quarto. Ainda não verificou pagamento nem passagem. Depois que retiramos o único destino, espere 503. A versão defeituosa inventa uma reserva para disfarçar a falta de endereço.

## Onde o nome encontra a máquina?

A última consulta pede ao resolvedor o endereço de `db`. Esse nome veio da [rede do Compose](https://docs.docker.com/compose/how-tos/networking/). Ao recriar o serviço, um endereço numérico pode mudar. Os clientes devem conseguir descobrir o novo endereço e renovar as conexões. O teste confirma a resolução de um nome real no Docker e simula a retirada da pousada no catálogo da agência. Cada parte tem um propósito diferente.

Em uma aplicação com AppHost, a [descoberta de serviços do Aspire](https://aspire.dev/fundamentals/service-discovery/) oferece referências entre recursos e configuração para os clientes resolverem nomes. No nosso roteiro o Compose inicia os serviços de apoio. Usaremos o painel do Aspire de forma independente para observar a comunicação.

## O custo de reunir respostas

Imagine três fornecedores com tempos de 100, 150 e 600 milissegundos. Consultá-los um depois do outro exige aproximadamente 850 milissegundos, ignorando transporte adicional. Em paralelo, o mais lento ainda exige 600. Se o passageiro aceita uma consulta parcial, mostre os dados confirmados e marque os ausentes como indisponíveis. Se a pergunta for “posso embarcar?”, uma confirmação parcial pode causar prejuízo.

Um gateway também concentra tráfego e pode se tornar um ponto único de falha. Mantenha curtas suas regras de encaminhamento. Deixe a decisão de concluir a viagem com a agência, onde será possível guardar o andamento mesmo quando uma chamada terminar.

---

[Uma poltrona por contrato](05%20-%20Uma%20poltrona%20por%20contrato.md) · [Sumário](Sum%C3%A1rio.md) · [Quanto tempo ainda temos](07%20-%20Quanto%20tempo%20ainda%20temos.md)
