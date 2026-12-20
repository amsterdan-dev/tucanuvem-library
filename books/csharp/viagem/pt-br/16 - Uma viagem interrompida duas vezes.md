# 16. Uma viagem interrompida duas vezes

Nina continua com a mala na porta. O hotel guardou o quarto. A agência registrou o pagamento. Agora vamos desligar de verdade o servidor da viação. Quando voltar, ele informará que não há lugar. No meio da devolução, o processo que cuida do caso também vai terminar.

Antes do teste, escreva três mensagens que a agência poderia dar a Nina. Uma para a falta de resposta. Outra para a recusa já conhecida. A última para o fim das obrigações. Se as três forem iguais, procure qual compromisso você está escondendo.

## Decida quais provas aceitar

Sempre consulte na ordem hotel, viação, caixa e agência. Em operação, cada equipe pode expor uma leitura autorizada dos seus próprios registros. Na bancada um observador de teste usa o papel de cada participante para conferir as quatro visões.

| Ponto | Quarto | Poltrona | Caixa | Próxima ação ou fim |
| --- | --- | --- | --- | --- |
| Serviço interrompido | reservado | ausente | pago | embarcar |
| Processo interrompido | reservado | recusada | pago | estornar |
| Recuperação | livre | recusada | estornado | cancelada |

Em `aulas/16.cs`, `StopAsync` encerra o servidor gRPC depois da confirmação parcial. A chamada ao endereço antigo não fornece uma decisão sobre a passagem. Depois iniciamos outra instância que recusará a solicitação. Um filho reabre a viagem no banco, descobre a recusa, enfrenta a indisponibilidade simulada do caixa e termina com código 27. Outro filho tenta concluir a operação.

```csharp
static partial class Viagem
{
    static async Task<string> Quadro()
    {
        var partes = new List<string>();
        foreach (string nome in Donos) partes.Add(await Estado(nome, "V7"));
        string quadro = string.Join("/", partes);
        Console.WriteLine(quadro);
        return quadro;
    }

    public static async Task Aula16(bool erro, string[] args)
    {
        if (args.Length == 3)
        {
            using var parceiro = new HttpClient { BaseAddress = new Uri(args[1]) };
            if (args[0] == "retomar")
            {
                if (await Avancar(parceiro, args[2], "V7") != "estornar") throw new Exception("recusa");
                bool indisponivel = false;
                if (await Compensar(parceiro, "V7", true, semCaixa: () => indisponivel = true) != "estornar"
                    || !indisponivel) throw new Exception("estorno não tentou o caixa");
                Environment.Exit(27);
            }
            for (int i = 0; i < 3; i++)
                await Compensar(parceiro, "V7", args[0] == "pular", args[0] == "pular");
            return;
        }
        await Preparar();
        await using var h = Hotel();
        using var hotel = await Cliente(h);
        await using var linha = await Terminal();
        string primeira = linha.Urls.Single();
        await using (var corte = await Terminal(interromper: true))
        {
            for (int i = 0; i < 3; i++) await Avancar(hotel, corte.Urls.Single(), "V8");
            if (await Estado("central", "V8") != "embarcar" ||
                await Estado("onibus", "V8") != "emitida") throw new Exception("emissão incerta");
        }
        await Avancar(hotel, primeira, "V7");
        await Avancar(hotel, primeira, "V7");
        await linha.StopAsync();
        Grpc.Core.StatusCode? motivo = null;
        var pendente = await Avancar(hotel, primeira, "V7", semResposta: codigo => motivo = codigo);
        if (motivo is not (Grpc.Core.StatusCode.Unavailable or Grpc.Core.StatusCode.DeadlineExceeded))
            throw new Exception("sem prova da interrupção");
        Console.WriteLine($"chamada sem resposta={motivo}");
        string a = await Quadro();
        await using var nova = await Terminal(true);
        string destino = nova.Urls.Single();
        if (await Avancar(hotel, destino, "V8") != "confirmada" ||
            await Estado("central", "V8") != "confirmada" ||
            await Estado("hotel", "V8") != "reservado" || await Estado("onibus", "V8") != "emitida" ||
            await Estado("caixa", "V8") != "pago") throw new Exception("perdeu a emissão");
        Console.WriteLine("V8 confirmada pelo recibo anterior");
        string endereco = hotel.BaseAddress!.AbsoluteUri;
        int falha = await Processo("retomar", endereco, destino);
        string b = await Quadro();
        int retorno = await Processo(erro ? "pular" : "terminar", endereco, destino);
        string c = await Quadro();
        Exigir(pendente == "embarcar" && falha == 27 && retorno == 0 &&
               a == "reservado/ausente/pago/embarcar" &&
               b == "reservado/recusada/pago/estornar" &&
               c == "livre/recusada/estornado/cancelada", "cancelamento falso");
    }
}
```

```bash
docker compose run --rm -T dev bash montar 16 aula
docker compose run --rm -T dev bash montar 16 erro

./m aula 16
./m erro 16
docker compose run --rm -T dev bash validar 16
```

Observe `reservado/ausente/pago/embarcar`. A ausência da poltrona é uma informação privilegiada do observador do teste. A central que acabou de perder o contato só sabe que a emissão permanece incerta. O segundo quadro confirma a recusa e conserva a dívida. Na variante defeituosa o último quadro traz `livre/recusada/pago/cancelada`. A palavra final parece tranquilizadora. A coluna anterior denuncia o prejuízo.

## Mesma dúvida, dois desfechos

V7 chegou com o terminal desligado. V8 chegou a tempo e a viação emitiu a passagem. Simulamos a perda da resposta de negócio de V8 devolvendo `Unavailable` logo após a gravação. A central conserva `embarcar` nas duas situações. Até aqui, ela não dispõe da informação que distingue as duas viagens.

O servidor de substituição está recusando novos pedidos. V7 recebe uma recusa gravada e entra no caminho do estorno. E V8? A viação encontra a emissão anterior pelo identificador da viagem. O quarto continua reservado, o caixa continua pago e a central confirma o embarque. Procure `V8 confirmada pelo recibo anterior` no terminal. Se a viação respondesse só com a disponibilidade do turno atual, Nina poderia receber o dinheiro de volta e ainda ter uma passagem válida.

O quadro e as consultas de conferência abaixo acompanham V7. O teste de V8 usa outra chave e confere os quatro registros separadamente.

Na aula 11 deixamos uma forma de observar o erro gRPC. Agora usamos essa função para distinguir a tentativa sem resposta de uma consulta que só leu a etapa anterior. Na aula 12 abrimos outro ponto de observação para o caixa. Ele indica que a simulação passou pelo ramo de indisponibilidade. O caixa continua sendo uma simulação local e a chamada gRPC atravessa a rede do laboratório.

## Confira o encerramento por outro caminho

```bash
docker compose exec -T db psql -U postgres -d viagens -v ON_ERROR_STOP=1 -c "SELECT h.estado, o.estado, c.estado, a.estado FROM hotel.mov h JOIN onibus.mov o USING(id) JOIN caixa.mov c USING(id) JOIN central.mov a USING(id) WHERE h.id='V7'"
./m sql -c "SELECT h.estado, o.estado, c.estado, a.estado FROM hotel.mov h JOIN onibus.mov o USING(id) JOIN caixa.mov c USING(id) JOIN central.mov a USING(id) WHERE h.id='V7'"
```

A consulta administrativa serve à inspeção final. Se faltar uma linha, a junção não devolverá o pacote inteiro. Compare com `Quadro`, que preserva as ausências. Na recuperação procure a combinação de quarto livre, lugar recusado, estorno e cancelamento. Para repetir toda a construção em sequência e encerrar a bancada, use os comandos abaixo.

```bash
docker compose run --rm -T dev bash validar
docker compose -f compose.yaml -f painel.yaml down
```

## Entregue o plantão

As três mensagens poderiam ser “estamos conferindo a passagem”, “a viação recusou o lugar e a devolução está pendente” e “a devolução foi registrada e o quarto foi liberado”. Cada frase fica mais precisa porque existe uma observação que pode desmenti-la.

O desfecho usa a alternativa orquestrada. A coreografia com RabbitMQ e o rastreamento no Aspire têm ensaios separados. Um único servidor de banco hospeda os esquemas. Os servidores de HTTP e gRPC pertencem à bancada local. A viação foi parada e reiniciada, o processo de recuperação terminou de fato e a falha do estorno foi injetada antes da mudança de estado. O ensaio não cobre a perda do PostgreSQL nem prova disponibilidade entre regiões.

Para uma viagem com dois ônibus, a primeira empresa já emitiu e a segunda recusou. Quais provas faltam? Guarde a decisão de cada trecho, descubra se o primeiro bilhete aceita cancelamento e acrescente o resultado dessa compensação às condições de encerramento. O desenho do sistema termina onde termina a promessa feita ao passageiro.

---

[O que o plantão precisa distinguir](15%20-%20O%20que%20o%20plant%C3%A3o%20precisa%20distinguir.md) · [Sumário](Sum%C3%A1rio.md)
