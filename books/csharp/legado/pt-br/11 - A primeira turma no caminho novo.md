# 11. A primeira turma no caminho novo

Joana quer colocar algumas fichas no caminho novo. Também quer repetir uma consulta enquanto conversa com o cliente sem mudar de programa no meio da explicação. Jogar uma moeda a cada chamada atende à primeira condição. Que parte da segunda esse sorteio ameaça?

Use o número da ficha para manter a decisão estável. Os pares seguem para a implementação nova enquanto a chave estiver ligada. Os ímpares continuam no caminho anterior. Desligar a chave devolve todas as próximas consultas ao anterior.

## Trate a escolha como algo que se pode testar

No arquivo `aulas/11.cs` defina a leitura nova usando apenas `estado`. O banco já garante preenchimento em toda linha existente. Por isso podemos interpretar a ausência de valor como ficha ausente. Fazer isso no capítulo 6 teria transformado peças em lavagem em registros desaparecidos.

A função `Escolher` recebe a regra do grupo e a candidata. Registre o número na fila de visitas à candidata. A fila é segura para acesso concorrente. O teste envia consultas em sequência para conferir a ordem. Antes de executar, percorra a amostra à mão, consulte 42 mais duas vezes e desligue a chave entre as duas.

```csharp
static partial class Legado
{
    static async Task<Resposta> Nova(int id)
    {
        await using var db = await Abrir();
        var estado = await Estado(db,id);
        return estado is null ? Ausente : Decidir(estado);
    }

    static Consulta Escolher(Func<int,bool> ativada, Consulta candidata) =>
        id => ativada(id) ? candidata(id) : Anterior(id);

    public static async Task Aula11(bool erro, string[] args)
    {
        await using var db = await Abrir();
        await Migrar(db);
        int ativo = 1;
        var destinos = new System.Collections.Concurrent.ConcurrentQueue<int>();
        var rota = Escolher(id => Volatile.Read(ref ativo) == 1 && (erro || id % 2 == 0),
            id => { destinos.Enqueue(id); return Nova(id); });
        await using var app = Servidor();
        Balcao(app,rota);
        using var tela = await Cliente(app);
        int n = await Diferencas(tela,[Nao,Sim,Nao,Nao,Sim,Ausente]);
        var segunda = await Ler(tela,42);
        var antesDeDesligar = destinos.ToArray();
        Volatile.Write(ref ativo,0);
        var volta = await Ler(tela,42);
        if (!destinos.SequenceEqual(antesDeDesligar))
            throw new Exception("a candidata recebeu a leitura com a chave desligada");
        Console.WriteLine($"nova=[{string.Join(",",destinos)}] respostas diferentes={n}");
        if (erro && (n != 0 || !destinos.SequenceEqual([41,42,43,44,45,99,42]) || segunda != Sim || volta != Sim))
            throw new Exception("controle da coorte aberta");
        Exigir(n == 0 && destinos.SequenceEqual([42,44,42]) &&
            segunda == Sim && volta == Sim, "isolar o grupo de estreia");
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

A fila deve conter 42, 44 e 42. O último acesso à 42 passa pelo caminho antigo. Como saber qual das duas últimas consultas à 42 entrou na fila? Guarde uma cópia antes de desligar a chave. Depois da última resposta, a fila precisa continuar idêntica. A falha encaminha todas as fichas para o novo enquanto a chave está ligada. Mesmo assim, a contagem de respostas diferentes é zero. O teste de contrato sozinho deixaria o defeito escapar. O teste de roteamento mede a extensão da mudança que autorizamos.

## Quem entra na estreia

Uma [chave de funcionalidade](https://martinfowler.com/bliki/FeatureFlag.html) separa a entrega do código da ativação de uma decisão. A paridade torna o exercício reproduzível. Dois números pares em seis consultas não representam metade deste tráfego. Números sequenciais também podem esconder diferenças entre filiais ou horários.

Se várias telas trabalham no mesmo pedido, escolha uma chave estável de pedido. Se o risco é concentrado numa loja, escolha a loja. Em uma frota, registre a versão da configuração que cada instância recebeu. `Volatile` dá visibilidade ao valor compartilhado neste processo. Não coordena servidores nem muda o caminho das chamadas já iniciadas.

Escreva no caderno quem pode desligar a chave, o que observar depois e quando remover a condição. Na nossa loja, basta uma candidata liberar uma peça entregue para interromper o piloto. O próximo capítulo examina o que a troca de consulta, sozinha, nunca conseguirá impedir.

---

[Uma comparação que pode mentir](10%20-%20Uma%20compara%C3%A7%C3%A3o%20que%20pode%20mentir.md) · [Sumário](Sum%C3%A1rio.md) · [Dois atendentes e uma retirada](12%20-%20Dois%20atendentes%20e%20uma%20retirada.md)
