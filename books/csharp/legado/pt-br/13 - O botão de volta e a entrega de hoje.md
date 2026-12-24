# 13. O botão de volta e a entrega de hoje

Na abertura da loja, a ficha 42 estava pronta. Depois do almoço o casaco foi entregue. A primeira consulta do programa novo continua autorizando a saída. Joana pede para voltar.

Alguém oferece a cópia do banco das oito. Antes de aceitá-la, liste os fatos que ocorreram entre aquela cópia e agora. A peça já saiu. Repor a fotografia da manhã transforma uma entrega concluída em trabalho pendente e permite que alguém prometa o mesmo casaco a outro cliente.

## Separe o caminho do fato

Use `aulas/13.cs` para criar um painel com duas posições. Conserve a resposta da manhã em memória para demonstrar o erro de raciocínio. Vamos reproduzir o efeito dessa informação velha sem restaurar nenhuma base. Conecte deliberadamente a decisão com defeito do capítulo 10 às fichas pares. Só o ensaio usa essa candidata.

Qual resposta o atendimento deve receber depois que o painel for desligado? Escolha também uma operação que denuncie uma baixa duplicada.

```csharp
static partial class Legado
{
    sealed class Painel
    {
        int ligada;
        public void Ligar(bool valor) => Volatile.Write(ref ligada,valor ? 1 : 0);
        public bool Ativa(int id) => Volatile.Read(ref ligada) == 1 && id % 2 == 0;
    }

    public static async Task Aula13(bool erro, string[] args)
    {
        await using var db = await Abrir();
        await Migrar(db);
        var manha = await Anterior(42);
        var painel = new Painel();
        painel.Ligar(true);
        await using var app = Servidor();
        Balcao(app,Escolher(painel.Ativa,async id => (await Par(id,true)).Sombra));
        app.MapPost("/retiradas/{id:int}", async (int id) => Results.StatusCode(await Retirar(id)));
        using var tela = await Cliente(app);
        int entrega = await Pedir(tela,42);
        var defeito = await Ler(tela,42);
        painel.Ligar(false);
        var volta = erro ? manha : await Ler(tela,42);
        Console.WriteLine($"baixa={entrega} candidata={defeito.Corpo} volta={volta.Corpo}");
        if (manha != Sim || entrega != 204 || defeito != Sim || (erro && volta != manha) ||
            await Pedir(tela,42) != 409 || await Estado(db,42) != "entregue")
            throw new Exception("controle da baixa antes do recuo");
        Exigir(volta == Nao, "voltar sem ressuscitar uma retirada");
    }
}
```

```bash
docker compose run --rm -T dev bash montar 13 aula
docker compose run --rm -T dev bash montar 13 erro

./m aula 13
./m erro 13
docker compose run --rm -T dev bash validar 13
```

Leia `baixa=204 candidata=SIM volta=NAO`. O SIM intermediário é a falha intencional que justifica o recuo. O NAO final vem de reler o selo atual pelo caminho antigo. A tentativa seguinte de retirar recebe 409. Consulte o registro por outra ferramenta.

```bash
./m sql -c "select selo, estado from ficha where id=42"
```

Espere E e `entregue`. No caminho de erro o painel até é desligado, mas o teste usa a resposta das oito. O atendente continua recebendo informação antiga. Uma resposta armazenada no navegador também mereceria investigação.

![Enquanto a representação anterior acompanha as gravações, há caminho de volta para a consulta. Após retirar a coluna, a exigência muda.](imagens/volta.png)

## Escreva a ordem de recuo

1. Congele o avanço do grupo e registre o fato que disparou o alarme.
2. Desative o caminho novo. Confira qual configuração está operando de fato e aguarde as consultas em curso.
3. Consulte uma peça que saiu depois da mudança. Compare o registro, a resposta e uma segunda baixa recusada.
4. Mantenha a conversão funcionando enquanto corrige a candidata. Repita a comparação antes da nova tentativa.

Recuar na leitura não conserta informação já corrompida. Numa farmácia com uma saída indevida, separe a investigação de estoque da reversão do programa. Reconcilie as movimentações e determine a correção autorizada. Nosso botão funciona porque a escrita confirmada continua representada nas duas colunas.

---

[Dois atendentes e uma retirada](12%20-%20Dois%20atendentes%20e%20uma%20retirada.md) · [Sumário](Sum%C3%A1rio.md) · [Uma candidata que dispensa o texto](14%20-%20Uma%20candidata%20que%20dispensa%20o%20texto.md)
