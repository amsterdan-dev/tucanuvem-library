# 10. Um trabalho para depois do expediente

Às cinco, Lia pede que o recibo da Ipê seja separado para envio. Às cinco e dez, seu vínculo com a oficina termina. Às seis, o computador que faz os envios começa a trabalhar. Ele deve concluir o pedido?

Há duas políticas plausíveis. Uma nota já emitida pode precisar ser enviada pela própria empresa, independentemente de quem clicou. Um pedido pessoal de acesso a documentos pode perder a validade junto com a permissão. Na bancada, separar a ficha é uma ação em nome da pessoa. A resposta depende do vínculo no momento da execução.

## Faça o pedido sobreviver à tela

Uma fila separa o instante de pedir do instante de executar. Quando o trabalho chegar ao consumidor, a requisição web já pode ter terminado. Escreva um bilhete que tenha sentido sem a aba do navegador. A qual oficina pertence, quem pediu e qual ficha deve ser procurada?

Acrescente a geração do cadastro. Se a empresa sair e depois voltar com o mesmo nome, um bilhete antigo não deve autorizar ações na nova instalação. Aqui a geração começa em 1. Veremos a mudança no desligamento.

## Escolha a ordem dos acontecimentos

Em `aulas/10.cs` usamos um canal com duas vagas. As duas gerências deixam seus pedidos. O produtor termina e fecha a escrita. Só então removemos o vínculo e iniciamos o consumidor em outra tarefa. Essa ordem reproduz a janela que queremos estudar sem depender de uma espera de alguns milissegundos.

```csharp
using System.Threading.Channels;

static partial class Condominio
{
    record Ordem(string Empresa, string Pessoa, int Numero, int Geracao);
    static bool Vigente(Ordem o, IEnumerable<Vinculo> ativos, int geracao) =>
        o.Geracao == geracao && ativos.Any(v => v.Pessoa == o.Pessoa &&
                                               v.Empresa == o.Empresa && PodeEditar(v));

    public static async Task Aula10(bool erro, string[] args)
    {
        using var prazo = new CancellationTokenSource(TimeSpan.FromSeconds(5));
        var fila = Channel.CreateBounded<Ordem>(2);
        var equipe = Equipe.ToList();
        foreach (var v in equipe.Where(x => x.Gerente))
            await fila.Writer.WriteAsync(new(v.Empresa, v.Pessoa, 7, 1), prazo.Token);
        fila.Writer.Complete();
        equipe.RemoveAll(v => v.Empresa == "ipe");
        var saidas = new List<Ficha>();
        async Task Consumir()
        {
            await foreach (var o in fila.Reader.ReadAllAsync(prazo.Token))
            {
                if (!erro && !Vigente(o, equipe, 1)) continue;
                saidas.Add(Iniciais.Single(f => f.Empresa == o.Empresa && f.Numero == o.Numero));
            }
        }
        await Task.Run(Consumir, prazo.Token);
        Console.WriteLine("executadas=" + string.Join(",", saidas.Select(f => f.Empresa)));
        Exigir(saidas.SequenceEqual([Iniciais[1]]), "trabalho revogado");
    }
}
```

```bash
docker compose run --rm -T dev bash montar 10 aula
docker compose run --rm -T dev bash montar 10 erro

./m aula 10
./m erro 10
docker compose run --rm -T dev bash validar 10
```

`executadas=mare` confirma duas propriedades. O serviço recusou o pedido que perdeu validade e ainda conseguiu processar o seguinte. A versão defeituosa inclui também Ipê. Se a fila ficasse vazia desde o início, um teste que procura apenas a ausência de Ipê passaria sem mostrar que o serviço funciona.

Experimente reduzir a capacidade para uma vaga. A segunda escrita espera pela leitura. Mas a leitura só começa quando as duas escritas terminam. O prazo cancela a espera. Para manter uma vaga, inicie consumidor e produtor em paralelo e coloque uma barreira explícita no momento da verificação do vínculo. Assim você controla tanto a pressão na fila quanto a ordem da revogação.

## Até onde viaja a autoridade?

O canal deste processo perde o conteúdo se o processo parar. Os [padrões de mensageria para vários clientes](https://learn.microsoft.com/en-us/azure/architecture/guide/multitenant/approaches/messaging) discutem filas compartilhadas e separadas. Uma fila compartilhada precisa limitar a ocupação por empresa para que um lote grande não consuma o dia da vizinha. Um consumidor durável também precisa verificar a origem da mensagem, detectar reentregas e distinguir uma revogação definitiva de uma falha temporária na consulta de vínculos.

O teste expressa a decisão antes de separar uma ficha. Uma revogação pode ocorrer entre a verificação e um envio externo. Para um efeito sensível, grave a intenção e a autorização correspondente sob uma regra de concorrência explícita e defina até quando é possível cancelar.

Em uma agenda de lembretes, o recepcionista saiu de férias. Cancele todos os lembretes? Descubra em nome de quem foram agendados. Uma regra da clínica pode continuar valendo mesmo depois que a conta que configurou a rotina foi encerrada.

---

[Os dois anexos chamados recibo](09%20-%20Os%20dois%20anexos%20chamados%20recibo.md) · [Sumário](Sum%C3%A1rio.md) · [A última vaga do plano](11%20-%20A%20%C3%BAltima%20vaga%20do%20plano.md)
