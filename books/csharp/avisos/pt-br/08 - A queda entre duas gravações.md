# 8. A queda entre duas gravações

O pedido terminado em 1 ainda está na saída. O próximo passo parece pequeno. Publicar o corpo no RabbitMQ e marcar a linha no SQLite. Em qual ordem?

Se marcarmos primeiro, uma queda antes de publicar esconderá um aviso devido. Vamos publicar primeiro e aceitar o custo de poder publicar de novo. Anote quantas cópias espera em cada ponto de interrupção.

```text
SQLite            Publicador                 RabbitMQ
pendente  ──────> antes
                  publicar ────────────────> guardar
                  depois   <──────────────── confirmar
marcado   <────── marcar
```

O marco `antes` ocorre com a linha já lida. O marco `depois` ocorre após a confirmação do broker e antes da escrita final no banco. O provedor HTTP ainda não participou.

## Avance um item por vez

`Passo` devolve `false` quando não encontrou trabalho. O parâmetro opcional `marco` é um ponto de observação. Nos testes, ele lança uma exceção. Na central, pode encerrar o processo com código 92. Em operação normal, ninguém solicita o corte.

**Arquivo `src/Fluxo/Publicador.cs`**

```csharp
namespace Fluxo;

public sealed class Publicador(Banco banco, Fila fila)
{
    public async Task<bool> Passo(CancellationToken ct, Action<string>? marco = null)
    {
        var proximo = banco.Proximo();
        if (proximo is null) return false;
        marco?.Invoke("antes");
        await fila.Publicar(fila.Nome, proximo.Corpo, ct);
        marco?.Invoke("depois");
        banco.Marcar(proximo.Id);
        return true;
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
        void Cortar(string ponto)
        {
            if (args.Length == 2 && args[1] == ponto) Environment.Exit(92);
        }
        if (args is ["publicar"] or ["publicar", "antes" or "depois"])
        {
            await using var fila = await Fila.Conectar("avisos", ct);
            var fez = await new Publicador(banco, fila).Passo(ct, Cortar);
            Console.WriteLine(fez ? "publicado" : "vazio");
            return 0;
        }
        return 2;
    }
```

A transação do capítulo 6 protege o registro da intenção. A confirmação de publicação protege outra fronteira. Não existe uma transação comum aqui. Acompanhe como o teste reabre o canal e cria outro acesso ao banco, retoma a publicação e compara o corpo de **cada** cópia.

**Arquivo `tests/Checks/PublicadorTests.cs`**

```csharp
using Fluxo;
using Xunit;

public class PublicadorTests
{
    [Theory]
    [InlineData("antes", 1)]
    [InlineData("depois", 2)]
    public async Task RetomaNaJanelaCerta(string ponto, int copias)
    {
        var ct = TestContext.Current.CancellationToken;
        using var lab = new Laboratorio();
        await using var mq = await Corretor.Criar(ct);
        lab.Banco.Registrar(lab.Novo());
        var pendente = lab.Banco.Proximo()!;
        var envio = new Publicador(lab.Banco, mq.Fila);
        await Assert.ThrowsAsync<Interrupcao>(() => envio.Passo(ct, marco =>
        {
            if (marco == ponto) throw new Interrupcao();
        }));
        Assert.Equal(pendente, lab.Banco.Proximo());

        await mq.Reabrir(ct);
        var volta = new Publicador(new Banco(lab.Caminho), mq.Fila);
        Assert.True(await volta.Passo(ct));
        Assert.False(await volta.Passo(ct));
        for (int i = 0; i < copias; i++)
        {
            var item = await mq.Esperar(ct);
            Assert.Equal(pendente.Corpo, item.Corpo);
            Assert.False(item.Reentregue);
            await mq.Fila.Confirmar(item, ct);
        }
        Assert.Null(await mq.Fila.Obter(mq.Fila.Nome, ct));
    }

    [Fact]
    public async Task VazioNaoPublica()
    {
        var ct = TestContext.Current.CancellationToken;
        using var lab = new Laboratorio();
        await using var mq = await Corretor.Criar(ct);
        var envio = new Publicador(lab.Banco, mq.Fila);
        Assert.False(await envio.Passo(ct));
    }
}

public sealed class Interrupcao : Exception;
```

## Deixe duas cópias para o próximo turno

Use a bancada do capítulo 6 sem consumidor ativo. Se começou com uma etapa extraída e volumes novos, execute uma vez `./m central novo 10000000-0000-0000-0000-000000000001 com "Consulta às nove"`. Confira a pendência antes de avançar.

```bash
# Máquina
./m only PublicadorTests
./m test
./m central pendente
./m central publicar antes || echo "$?"
./m central pendente
./m central publicar depois || echo "$?"
./m central pendente
./m central publicar
./m central pendente
```

Espere 31 testes. O ID deve aparecer três vezes, uma antes das quedas e uma depois de cada código 92. A publicação final retorna `publicado` e a saída fica `vazio`. No primeiro corte nenhuma cópia saiu. O segundo deixou uma. A publicação final deixou outra. Guarde ambas na fila.

Se um corte retorna `vazio`, o publicador não encontrou o que interromper. Confira o ID e a bancada. Para refazer a demonstração, prefira um nome novo de Compose e cadastre o pedido uma vez. Repetir `novo` no arquivo original preserva a marca que já existe.

## Duas estreias para o mesmo pedido

Volte ao teste `RetomaNaJanelaCerta`. Na linha `depois`, a central parou quando a primeira cópia já estava na fila. Ninguém tinha retirado essa cópia. O programa voltou, leu a pendência e publicou a segunda. Por isso o teste encontra dois corpos iguais e lê `false` nas duas entregas.

Compare com o capítulo 7. Lá retiramos **uma** mensagem, fechamos a conexão sem confirmar e voltamos para buscar a **mesma** mensagem. Agora são **duas** publicações. A clínica continua querendo um único envio. Qual dos dados que você acaba de comparar atravessa os dois caminhos?

**Desafio.** Faça `Passo` devolver `true` quando não encontra trabalho. Execute a classe e restaure. Que dano existe se a fila não recebeu nenhum corpo adicional?

**Resposta comentada.** Um laço que usa a resposta para decidir quando descansar passaria a girar sem trabalho. `VazioNaoPublica` detecta a informação incorreta. Em outro extremo, rodar dois publicadores pode produzir cópias adicionais porque a leitura não reserva a linha. Manteremos um publicador por bancada e trataremos duplicatas mesmo assim.

**A seguir** · [9. Duas cópias chegam à recepção](09%20-%20Duas%20c%C3%B3pias%20chegam%20%C3%A0%20recep%C3%A7%C3%A3o.md)
