# 9. O erro escondido dentro do lote

Dois envelopes ficam no balcão. A atendente assina o recebimento da caixa. Ao abrir o segundo envelope descobre que falta o nome da fotografia. O recibo que ela entregou prova que as duas fotos entraram no catálogo?

O Acervo acaba de ganhar uma rotina de importação. Mandar uma requisição por ficha é simples, porém repete o custo da conversa com o servidor milhares de vezes. A [API Bulk](https://docs.opensearch.org/latest/api-reference/document-apis/bulk/) agrupa ações. O preço é ter de interpretar uma resposta por ação dentro da resposta geral.

## Monte quatro linhas em aulas/09.cs

Escreva em papel primeiro. A linha 1 manda indexar F-01, a 2 contém a ficha. A 3 manda indexar F-02, a 4 contém os dados com uma letra faltando no nome do campo. Feche inclusive a última linha com uma quebra. Essa convenção de objetos JSON delimitados por linhas recebe o nome NDJSON. A forma de texto em `Enviar` já usa o tipo correto de conteúdo.

A grafia `titlo` é proposital. Em um índice que aceita campos imprevistos, esse erro poderia criar uma propriedade que nossa busca nunca consultaria. O mapeamento estrito torna a falha observável. Ele ainda não exige a presença de todos os campos. Valide valores obrigatórios antes do envio.

```csharp
static partial class Acervo
{
    public static async Task Aula09(bool erro, string[] args)
    {
        await Novo("lote", Modelo());
        string Linha(object obj) => JsonSerializer.Serialize(obj) + "\n";
        string Par(string id, object ficha) => Linha(new { index = new { _id = id } }) + Linha(ficha);
        var lote = Par("F-01", bairro[0]) + Par("F-02", new { titlo = "Mercado" });
        var r = await Enviar("POST", "lote/_bulk", lote);
        var acoes = r["items"]!.AsArray().Select(i => i!["index"]!).ToList();
        Console.WriteLine($"erros={r["errors"]} ações={string.Join(",", acoes.Select(a => a["status"]))}");
        Exigir((bool)r["errors"]! && acoes.Count == 2 &&
            (int)acoes[0]["status"]! == 201 && (string)acoes[0]["_id"]! == "F-01" &&
            (int)acoes[1]["status"]! == 400 && (string)acoes[1]["_id"]! == "F-02", "lote controle");
        Console.WriteLine(acoes[1]["error"]?.ToJsonString());
        if (!erro)
        {
            var volta = await Enviar("POST", "lote/_bulk", Par("F-02", bairro[1]));
            var recibo = volta["items"]!.AsArray().Single()!["index"]!;
            Exigir(!(bool)volta["errors"]! && (int)recibo["status"]! == 201 &&
                (string)recibo["_id"]! == "F-02", "reparo recusado");
        }
        await Enviar("POST", "lote/_refresh");
        var achados = await Buscar("lote", new { version = true });
        foreach (var h in achados)
            Console.WriteLine($"{Id(h)} versão={h!["_version"]}");
        if (erro && (achados.Count != 1 || Id(achados[0]) != "F-01" ||
            !MesmoConteudo(achados[0]!["_source"], bairro[0])))
            throw new Exception("controle do lote parcial");
        Exigir(achados.Count == 2 && bairro.Take(2).All(f => achados.Any(h =>
            Id(h) == f.codigo && (int)h!["_version"]! == 1 && MesmoConteudo(h["_source"], f))),
            "confirmar cada ação do lote");
    }
}
```

```bash
docker compose run --rm -T dev bash montar 09 aula
docker compose run --rm -T dev bash montar 09 erro

./m aula 09
./m erro 09
docker compose run --rm -T dev bash validar 09
```

## Reconstrua o recibo

A operação HTTP chega ao fim sem lançar exceção. A linha `erros=true ações=201,400` indica que a primeira ficha foi criada e a segunda recusada. Procure `titlo` na impressão de `acoes[1]["error"]`. Repare apenas a ficha afetada e confira as versões nas linhas seguintes. Na execução correta procure `F-01 versão=1` e `F-02 versão=1`, em qualquer ordem.

No modo com defeito, a consulta encontra apenas F-01. Primeiro confira a ficha inteira com `MesmoConteudo`. Se nem a primeira entrou corretamente, perdemos a evidência de sucesso parcial.

Por que conferir a versão? Se mandarmos as duas de novo com a ação `index`, o total pode continuar dois mesmo que a primeira tenha sido regravada. Para isolar esse efeito, acrescente `await Enviar("POST", "lote/_bulk", Par("F-01", bairro[0]));` logo antes de `var volta`. Mantenha a chamada que repara F-02 sozinha. Juntar as ações no mesmo pedido daria dois recibos e `Single()` interromperia a prova antes da leitura. Rode `./m aula 09`. A versão de F-01 passa a 2 e provoca `FALHA 09 confirmar cada ação do lote`. Retire a linha e confirme a recuperação.

Duas fichas em primeira versão ainda podem estar erradas. No reenvio, experimente manter o código F-02 e substituir `bairro[1]` por `bairro[0]`. O identificador recebido parecerá correto. Quem consultar o documento encontrará o retrato da praça onde deveria aparecer o mercado. A prova lê as duas fichas, compara o conteúdo inteiro de cada uma pelo código e exige a versão inicial. Desfaça a troca antes de avançar.

## Planeje a recuperação de uma caixa grande

Guarde a posição original, o código da ficha e a resposta por ação. Um dado inválido repetido sem correção tende a falhar de novo. Separe-o para revisão. Uma limitação momentânea pode merecer nova tentativa com espera crescente e limite. Se a conexão cair antes da resposta, o estado de cada ação é incerto. Consulte a versão ou use uma escrita protegida.

Num importador de matrículas, trate cada aluno como unidade de conferência. Duplicar a emissão de uma carteira só para corrigir o seguinte seria um custo oculto. Precisaremos lidar também com envelopes que chegam na ordem errada.

---

[A segunda página que repetiu o primeiro item](08%20-%20A%20segunda%20p%C3%A1gina%20que%20repetiu%20o%20primeiro%20item.md) · [Sumário](Sum%C3%A1rio.md) · [Uma correção que chegou fora de ordem](10%20-%20Uma%20corre%C3%A7%C3%A3o%20que%20chegou%20fora%20de%20ordem.md)
