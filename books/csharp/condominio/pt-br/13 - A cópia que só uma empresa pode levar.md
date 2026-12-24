# 13. A cópia que só uma empresa pode levar

Às oito da manhã, a dona da Ipê pede uma cópia das fichas com seus recibos. Às oito e um, alguém corrige um serviço. O arquivo entregue às oito e dois contém a descrição velha e o recibo corrigido. Os dois documentos são verdadeiros. Em qual instante estiveram juntos daquela maneira?

Uma boa cópia precisa responder a três perguntas. De quem são os dados? Qual instante representam? Conseguiremos ler a cópia de volta e reconhecer os mesmos documentos?

## Defina o que viaja

O pacote deste exercício leva todas as fichas visíveis da oficina e os bytes de seus recibos. As credenciais, os vínculos de equipe, a assinatura e o estado da cobrança permanecem sob responsabilidade da operação. Se restaurar dados da manhã também restaurasse as permissões antigas, um desligamento feito à tarde poderia perder o efeito.

Para os recibos pequenos, `Bancada` importa o arquivo do capítulo 9 para uma coluna `bytea`. A partir daqui a versão oficial do recibo fica junto com a ficha. O arquivo inicial é só uma entrada de preparação. Ao confirmar serviço e recibo juntos, o banco passa a oferecer uma unidade de leitura coerente. Pagar o custo de transportar esses bytes em cada cópia é aceitável neste exemplo.

## Construa o pacote de dentro para fora

Em `aulas/13.cs` cada item carrega sua ficha, os bytes e uma impressão dos bytes. O invólucro inclui o identificador da oficina e a versão do formato, independente da versão do cadastro da Sol. Antes de gravar confira todas as linhas, inclusive a última. Depois abra o JSON salvo e compare com a origem.

```csharp
static partial class Condominio
{
    record Item(Ficha Ficha, byte[] Recibo, string Marca);
    record Copia(string Empresa, int Modelo, long Quantidade, Item[] Itens);

    static async Task Bancada()
    {
        await Preparar();
        await using var db = await Abrir("postgres");
        await Alterar(db, "ALTER TABLE fichas ADD COLUMN IF NOT EXISTS anexo bytea");
        foreach (var f in Iniciais)
        {
            string caminho = await Guardar(f);
            await Alterar(db, "UPDATE fichas SET anexo=$1 WHERE empresa=$2 AND numero=$3",
                          await File.ReadAllBytesAsync(caminho), f.Empresa, f.Numero);
        }
    }

    static readonly Ficha Oitava = new("ipe", 8, "Polimento");

    static async Task IncluirOitava()
    {
        await using var db = await Abrir();
        await using var tx = await db.BeginTransactionAsync();
        await Definir(db, Oitava.Empresa);
        await Alterar(db, "INSERT INTO fichas(empresa,numero,servico,anexo) VALUES ($1,$2,$3,$4)",
                      Oitava.Empresa, Oitava.Numero, Oitava.Servico, Recibo(Oitava));
        await tx.CommitAsync();
    }

    static bool Confere(Copia? c, string destino) =>
        c is { Modelo: 2, Itens.Length: > 0 } && c.Empresa == destino && c.Quantidade == c.Itens.Length &&
        c.Itens.All(i => i is { Ficha.Servico: not null, Recibo: not null } &&
                           i.Ficha.Empresa == destino && i.Recibo.SequenceEqual(Recibo(i.Ficha)) &&
                           Impressao(i.Recibo) == i.Marca) &&
        c.Itens.Select(i => i.Ficha.Numero).Distinct().Count() == c.Itens.Length;

    static async Task<Copia> Coletar(string empresa, bool erro = false, Func<Task>? entreLeituras = null)
    {
        await using var db = await Abrir(erro ? "postgres" : "atendente");
        await using var tx = await db.BeginTransactionAsync(System.Data.IsolationLevel.RepeatableRead);
        await Definir(db, empresa);
        long quantidade = await Contar(db);
        if (entreLeituras is not null) await entreLeituras();
        var itens = new List<Item>();
        await using var cmd = Comando(db, "SELECT empresa,numero,servico,anexo FROM fichas ORDER BY numero");
        await using (var r = await cmd.ExecuteReaderAsync())
            while (await r.ReadAsync())
            {
                var f = new Ficha(r.GetString(0), r.GetInt32(1), r.GetString(2));
                var bytes = r.GetFieldValue<byte[]>(3);
                itens.Add(new(f, bytes, Impressao(bytes)));
            }
        await tx.CommitAsync();
        var copia = new Copia(empresa, 2, quantidade, itens.ToArray());
        Console.WriteLine($"selecionadas={itens.Count} destino={empresa}");
        if (erro && (quantidade != 3 || itens.Count != 3 ||
                     !itens.Select(i => i.Ficha).OrderBy(f => f.Empresa).ThenBy(f => f.Numero)
                           .SequenceEqual([Iniciais[0], Oitava, Iniciais[1]])))
            throw new Exception("controle da cópia misturada");
        Exigir(Confere(copia, empresa), "cópia misturada");
        return copia;
    }

    static async Task<Copia> Exportar(string empresa, bool erro = false, Func<Task>? entreLeituras = null)
    {
        var copia = await Coletar(empresa, erro, entreLeituras);
        var arquivo = Path.Combine(Pasta(empresa), "copia.json");
        await File.WriteAllBytesAsync(arquivo, JsonSerializer.SerializeToUtf8Bytes(copia));
        return JsonSerializer.Deserialize<Copia>(await File.ReadAllBytesAsync(arquivo))!;
    }

    public static async Task Aula13(bool erro, string[] args)
    {
        await Bancada();
        await IncluirOitava();
        async Task AlterarSetima()
        {
            await using var outra = await Abrir();
            await using var tx = await outra.BeginTransactionAsync();
            await Definir(outra, "ipe");
            var nova = new Ficha("ipe", 7, "Outro");
            if (await Alterar(outra, "UPDATE fichas SET servico=$1,anexo=$2 WHERE numero=7",
                              nova.Servico, Recibo(nova)) != 1)
                throw new Exception("escrita ausente");
            await tx.CommitAsync();
        }
        var c = await Exportar("ipe", erro, AlterarSetima);
        var item = c.Itens[0];
        Console.WriteLine($"serviço exportado={item.Ficha.Servico}");
        if (item.Ficha != Iniciais[0]) throw new Exception("instante da cópia");
        if (c.Quantidade != 2 || c.Itens[1].Ficha != Oitava ||
            Confere(c with { Itens = [item] }, "ipe")) throw new Exception("pacote parcial");
        if (Confere(c with { Modelo = 1 }, "ipe") || Confere(c with { Itens = [item, item] }, "ipe"))
            throw new Exception("modelo antigo ou ficha repetida");
        if (Confere(c with { Empresa = "mare" }, "ipe"))
            throw new Exception("cabeçalho de outra oficina");
        var reciboMare = Recibo(Iniciais[1]);
        var vizinha = new Item(Iniciais[1], reciboMare, Impressao(reciboMare));
        if (Confere(c with { Itens = [vizinha, c.Itens[1]] }, "ipe"))
            throw new Exception("ficha de outra oficina em pacote da Ipê");
        Console.WriteLine("vizinha recusada sem repetir número");
        var trocado = item with { Ficha = item.Ficha with { Servico = "Funilaria" } };
        if (Confere(c with { Itens = [trocado, c.Itens[1]] }, "ipe"))
            throw new Exception("recibo de outro serviço");
        if (Confere(c with { Itens = [item with { Marca = "outra" }, c.Itens[1]] }, "ipe"))
            throw new Exception("marca diferente");
        Exigir(Confere(c, "ipe") && !Confere(c, "mare") && item.Ficha == Iniciais[0] &&
               item.Recibo.SequenceEqual(Recibo(Iniciais[0])), "cópia misturada");
        item.Recibo[0] ^= 1;
        Exigir(!Confere(c, "ipe"), "cópia misturada");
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

`Coletar` devolve a fotografia dos dados em memória. `Exportar` chama essa rotina, grava `copia.json` e lê o que gravou. Se o objetivo for apenas conferir o estado atual, qual delas deixa a cópia anterior intacta?

Em modo normal, `selecionadas=2 destino=ipe`. A ficha 7 é da pintura e a 8 do polimento. Na contraprova voltamos à conta de manutenção. Três linhas chegam ao empacotador. A conferência interrompe a operação antes de gravar uma cópia misturada. O teste normal verifica também que uma alteração de um único byte depois da leitura invalida o pacote.

## Uma etiqueta não confere a caixa

Acompanhe as alterações que `Aula13` já faz em memória nas cópias de teste. Deixe `copia.json` intacto. A próxima execução de `Exportar` o substituiria antes da leitura.

Primeiro, tire o polimento da cópia. O recibo da pintura continua certo. Se a restauração apagar todas as fichas antes de inserir as recebidas, o polimento sumirá. O modelo 2 registra quantas fichas o banco viu antes da montagem. Conte no banco, pois contar os itens depois que um deles já se perdeu daria o mesmo total errado nos dois lados. Gere uma nova cópia se estiver com um pacote antigo.

Em seguida, troque apenas a palavra “Pintura” por “Funilaria” na ficha 7. Os bytes do recibo continuam iguais, inclusive sua impressão. A comparação que denuncia a troca é outra. Aqui conseguimos montar novamente o recibo a partir da ficha e confrontar os bytes. Para um documento que não se pode reproduzir assim, a relação com a ficha precisaria de um registro próprio. A contagem detecta a perda de uma linha, mas não a substituição de uma coleção inteira por outra de mesmo tamanho.

Há um detalhe na falha que trouxe três linhas. Tanto a Ipê quanto a Maré têm uma ficha 7. Poderíamos rejeitar o pacote apenas pelo número repetido e esquecer de olhar a oficina de cada item. Na execução normal, mantenha o cabeçalho da Ipê e a ficha 8. Ponha no lugar da 7 a ficha da Maré com recibo e marca válidos. Só a oficina da ficha contradiz o pacote. Procure `vizinha recusada sem repetir número`. Faça também a prova inversa. Mantenha intactas as fichas da Ipê e mude apenas a empresa do cabeçalho para `mare`. É o teste `c with { Empresa = "mare" }`. O destino continua sendo a Ipê. Qual comparação recusa esse pacote?

Imagine duas etiquetas com o mesmo número 7 em uma caixa para duas fichas. A contagem bate, mas falta a 8. Experimente também um pacote completo de modelo antigo. Em seguida observe o que ocorre quando a quantidade e os números estão certos e o serviço muda. Uma segunda conexão troca Pintura por Outro depois da contagem e confirma antes da leitura. A cópia ainda precisa mostrar Pintura. Troque temporariamente `RepeatableRead` por `ReadCommitted` e rode `./m aula 13`. Procure `serviço exportado=Outro` e a exceção “instante da cópia”. A quantidade ainda é dois, mas o serviço mudou entre as consultas. Restaure `RepeatableRead` e confirme `serviço exportado=Pintura` com o mesmo comando.

## Que instante a cópia representa?

Uma única consulta do PostgreSQL já observa um recorte consistente no nível padrão. A escolha de [Repeatable Read](https://www.postgresql.org/docs/18/transaction-iso.html) mantém a contagem e a leitura das fichas no mesmo recorte. O recorte fica estabelecido pela primeira instrução relevante da transação. Prepare os dados, termine a leitura e libere a transação antes de aguardar uma transferência lenta.

Escreva duas observações no seu caderno. A primeira é que a comparação de impressões verifica conteúdo contra uma marca conhecida. Um arquivo externo capaz de substituir também as marcas precisaria de origem autenticada e armazenamento protegido. A segunda é que um arquivo internamente coerente pode estar incompleto. Aqui conhecemos as fichas 7 e 8 da Ipê e comparamos o conjunto exato. Para milhares, reconcilie chaves e totais no mesmo recorte, faça a leitura em partes e publique apenas após completar e verificar o arquivo.

A bancada sobrescreve uma cópia local e recusa pacotes vazios para evitar uma restauração destrutiva acidental. Um serviço de portabilidade pode precisar entregar um cadastro vazio válido. Separe essa operação da autorização para restaurar. Se o pedido for baixar os dados de uma fotografia antiga, comprove também quem pode recebê-los hoje.

---

[Uma nova empresa e duas versões do banco](12%20-%20Uma%20nova%20empresa%20e%20duas%20vers%C3%B5es%20do%20banco.md) · [Sumário](Sum%C3%A1rio.md) · [Devolver os dados à loja certa](14%20-%20Devolver%20os%20dados%20%C3%A0%20loja%20certa.md)
