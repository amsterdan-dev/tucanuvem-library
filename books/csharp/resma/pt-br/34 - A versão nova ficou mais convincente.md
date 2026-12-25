# 34. A versão nova ficou mais convincente

Duas versões acertam três casos em quatro. A antiga erra um plural. A nova multiplica por dez o número de caixas. Você autorizaria a troca? Escreva seu critério antes de olhar as saídas.

## Congele a prova antes de ajustar a instrução

Crie um pequeno lote C. No seu caderno, guarde separadamente o gabarito e a justificativa. Use mensagens que não entraram nos exemplos. Registre também a versão do modelo, a semente pedida, o limite e o identificador da instrução. O programa abaixo recebe como entrada do modelo apenas a mensagem. Para um ensaio cego de verdade, peça a outra pessoa que guarde o próximo lote até a avaliação. Depois de ler esta página você já conhece estes casos.

**Arquivo `tests/Resma.Avaliacao/LoteC.cs`**

```csharp
public static class LoteC
{
    public static async Task Medir(LeitorDeMensagem leitor, string instrucao)
    {
        (string Texto, Leitura Alvo)[] casos = [
            ("Para o arquivo: 6 resmas A4 90g.", new(6,"resma",90)),
            ("Só 1 caixa de A4 75g contendo 10 resmas.", new(1,"caixa",75)),
            ("A4 75g, ainda estou decidindo o volume.", new(null,"incerta",75)),
            ("Anule as 7 caixas. Fico com 2 resmas de A4 90g.", new(2,"resma",90))
        ];
        int certas = 0, graves = 0, ausentes = 0, recusadas = 0;
        int q = 0, u = 0, g = 0;
        for (int i = 0; i < casos.Length; i++)
        {
            var (texto, alvo) = casos[i];
            var r = await leitor.Extrair(texto, default, instrucao);
            var v = r.Valor;
            if (v == null) ausentes++;
            else
            {
                if (r.Estado != "conferir") recusadas++;
                else if (v == alvo) certas++;
                if (Grave(alvo, v)) graves++;
                if (alvo.Quantidade != v.Quantidade) q++;
                if (alvo.Unidade != v.Unidade) u++;
                if (alvo.Gramatura != v.Gramatura) g++;
            }
            Console.WriteLine($"C{i+1} alvo={alvo} obtido={v} estado={r.Estado}");
        }
        Console.WriteLine($"exatas={certas}/{casos.Length} críticas={graves} " +
            $"abstenções={ausentes} recusadas={recusadas} erros={q},{u},{g}");
    }

    public static bool Grave(Leitura alvo, Leitura v)
    {
        var unidade = v.Unidade is "resmas" or "caixas" ? v.Unidade[..^1] : v.Unidade;
        return v.Quantidade != alvo.Quantidade || unidade != alvo.Unidade ||
            v.Gramatura != alvo.Gramatura;
    }
}
```

## E o botão que Clara realmente usa?

A decisão da tela depende de `Separador`. Congele três conversas, uma com dois produtos e uma pergunta, outra com uma correção e a terceira com o conteúdo de uma caixa. Antes de rodar, troque mentalmente a ordem das linhas. Atribuir três resmas às canetas por posição seria um erro do avaliador. Exija uma palavra identificadora no trecho e retire o alvo consumido para não premiar repetições. Guarde também a posição da fala esperada, começando em 1. Na segunda conversa, as duas mensagens dizem “papel”. Se os valores estiverem certos mas o trecho vier das sete caixas canceladas, `origem` deve registrar um erro. Para conferir sem depender do modelo, calcule `Apoio.Localizar(1, "item", "7 caixas de papel A4.", "7 caixas de papel A4.")`. O início é zero. O alvo exige mensagem 2. A primeira verificação isolada deixaria o trecho passar e a segunda o recusa. Confira também o título que Clara lê antes das quantidades. Inverter “Papel” e “Canetas azuis” preserva todos os números da primeira conversa. O contador `títulos` deve acusar dois erros. Fixamos uma lista curta de descrições aceitas para cada alvo e ignoramos maiúsculas e espaços externos. Um sinônimo legítimo fora dela pede revisão do gabarito, sem ajustar a lista depois de conhecer o placar para aprovar a candidata.

Acertar a mensagem não comprova o sentido de cada palavra. Uma negação dentro da mesma fala ainda pede leitura humana.

**Arquivo `tests/Resma.Avaliacao/Atendimento.cs`**

```csharp
using System.Text.Json;

public static class Atendimento
{
    record Alvo(int Mensagem, string Marca, string[] Titulos, int Q, string Unidade, int? Conteudo, int? Gramas);

    public static async Task Medir(Separador leitor)
    {
        string[] leve = ["papel", "papel a4", "papel a4 75g", "papel a4 75 g"];
        string[] pesado = ["papel", "papel a4", "papel a4 90g", "papel a4 90 g"];
        string[] caneta = ["caneta azul", "canetas azuis"];
        (string[] Falas, Alvo[] Itens, string? Pergunta)[] casos = [
            (["3 resmas de papel A4 75g.", "2 caixas de canetas azuis.", "Chega sexta?"],
                [new(1,"papel",leve,3,"resma",null,75), new(2,"canetas",caneta,2,"caixa",null,null)], "sexta"),
            (["7 caixas de papel A4.", "Cancele as caixas. Só 2 resmas de papel A4 90g."],
                [new(2,"papel",pesado,2,"resma",null,90)], null),
            (["1 caixa de papel A4 75g com 10 resmas."], [new(1,"papel",leve,1,"caixa",10,75)], null)
        ];
        int exatas = 0, ausentes = 0;
        foreach (var (falas, itens, pergunta) in casos)
        {
            Console.WriteLine(string.Join(" / ", falas));
            using var prazo = new CancellationTokenSource(TimeSpan.FromSeconds(40));
            JsonElement r;
            try { r = JsonSerializer.SerializeToElement(await leitor.Ler(falas, prazo.Token)); }
            catch (Exception e) when (e is OperationCanceledException or HttpRequestException or JsonException)
            {
                Console.WriteLine(e.GetType().Name);
                ausentes++;
                continue;
            }
            if (!r.TryGetProperty("itens", out var lista))
            {
                Console.WriteLine("Leitura incompleta");
                ausentes++;
                continue;
            }
            var faltam = itens.ToList();
            int extras = 0, titulos = 0, q = 0, u = 0, c = 0, g = 0, origem = 0;
            foreach (var linha in lista.EnumerateArray())
            {
                var p = linha.GetProperty("proposta").Deserialize<Palpite>()!;
                var apoio = linha.GetProperty("apoio").Deserialize<Apoio>()!;
                Console.WriteLine($"Item sugerido · {p.Descricao} · {p.Quantidade} {p.Unidade} · " +
                    $"conteúdo {p.ConteudoInformado} · gramatura {p.Gramatura} · " +
                    $"mensagem {apoio.Mensagem} · trecho «{p.Trecho}»");
                var candidatos = faltam.Where(a =>
                    p.Trecho.Contains(a.Marca, StringComparison.OrdinalIgnoreCase)).ToArray();
                if (candidatos.Length != 1) { extras++; continue; }
                var alvo = candidatos[0];
                faltam.Remove(alvo);
                if (!alvo.Titulos.Contains(p.Descricao?.Trim(), StringComparer.OrdinalIgnoreCase))
                    titulos++;
                if (apoio.Inicio == null || apoio.Mensagem != alvo.Mensagem) origem++;
                if (alvo.Q != p.Quantidade) q++;
                if (alvo.Unidade != p.Unidade) u++;
                if (alvo.Conteudo != p.ConteudoInformado) c++;
                if (alvo.Gramas != p.Gramatura) g++;
            }
            var perguntas = r.GetProperty("Perguntas").Deserialize<string[]>()!;
            if (perguntas.Length == 0) Console.WriteLine("Nenhuma pergunta sugerida.");
            foreach (var sugestao in perguntas) Console.WriteLine("Pergunta sugerida · " + sugestao);
            bool ok = pergunta == null ? perguntas.Length == 0 :
                perguntas.Length == 1 && perguntas[0].Contains(pergunta, StringComparison.OrdinalIgnoreCase);
            if (ok && faltam.Count + extras + titulos + q + u + c + g + origem == 0) exatas++;
            Console.WriteLine($"faltam={faltam.Count} extras={extras} títulos={titulos} origem={origem} " +
                $"quantidade={q} unidade={u} conteúdo={c} gramatura={g} perguntasOk={ok}");
        }
        Console.WriteLine($"conversas={exatas}/{casos.Length} abstenções={ausentes}");
    }
}
```

**Em `tests/Resma.Avaliacao/Program.cs`, substitua**

```csharp
    "vivo" => true, "gravado" => false, _ => throw new ArgumentException("modo")
```

**Por**

```csharp
    "vivo" or "lote-c" or "mesa" => true, "gravado" => false, _ => throw new ArgumentException("modo")
```

**Em `tests/Resma.Avaliacao/Program.cs`, substitua**

```csharp
var linhas = File.ReadAllLines(Path.Combine(AppContext.BaseDirectory, "casos.txt"));
```

**Por**

```csharp
if (args[0] == "mesa")
{
    await Atendimento.Medir(new Separador(cliente));
    return;
}
if (args[0] == "lote-c")
{
    Console.WriteLine("direto");
    await LoteC.Medir(leitor, LeitorDeMensagem.Direto);
    Console.WriteLine("exemplos");
    await LoteC.Medir(leitor, exemplos);
    return;
}
var linhas = File.ReadAllLines(Path.Combine(AppContext.BaseDirectory, "casos.txt"));
```

Rode `./m modelo texto` e `./m avaliar lote-c` uma vez antes de editar as instruções. Coloque lado a lado os oito resultados. Em nossa rodada a direta acertou dois, inventando caixa em C3 e recuperando as sete caixas canceladas em C4. Com exemplos vieram quatro acertos. Quatro casos não anulam o resultado oposto no lote de quarenta. Use `./m avaliar gravado` para regressões antigas e `./m integrar` para os invariantes de busca, fonte, autorização e chamada de função. Uma aprovação nos exemplos determinísticos não substitui os resultados vivos.

**Injete a troca perigosa.** Faça duas cópias na folha com quatro respostas corretas. Na primeira, escreva “resmas” no lugar de “resma” em C1. Na segunda, altere só C2 para 10 caixas. A comparação estrita marca três acertos nas duas. A função `Grave` acusa a segunda. Um retorno nulo perde o acerto e deve ser contado como abstenção. Um sistema que nunca responde também teria zero erros críticos nessa função.

**Defina a promoção.** No nosso plantão qualquer nova multiplicação indevida bloqueia a mudança. Verifique também taxa de abstenção, gramatura, disponibilidade e o custo de revisar. Agora `Grave` conta também a omissão de um campo esperado e a gramatura divergente. O plural perde na forma estrita e pode ser recusado pelo domínio, mas a comparação comercial aceita a unidade equivalente. Os erros por campo incluem valores recusados e excluem as abstenções sem valor. Examine-os com a cobertura. Quatro abstenções dão zero acertos e vetam a troca. A partir do momento em que ajustamos o programa por C, ele vira material de desenvolvimento. Reserve outras mensagens para a próxima decisão.

**Rode `./m avaliar mesa`.** Leia primeiro a cobertura. Uma abstenção é uma conversa inteira que não pudemos avaliar. Uma lista vazia recebida com sucesso perde pelos itens ausentes. Uma caixa com dez resmas proposta como dez caixas erra quantidade, mesmo com trecho perfeito. Confira também se uma pergunta sobre sexta sobreviveu. A palavra “sexta” em uma pergunta com sentido invertido ainda passaria. Um sinônimo sem a palavra esperada pode contar como extra e falta. Compare a conversa impressa com as linhas “Item sugerido” e “Pergunta sugerida” da mesma execução. Um campo sem valor fica em branco. Se “Chega sexta?” virar “Não é para entregar sexta?”, anote a inversão e rejeite a candidata mesmo com `perguntasOk=True`. Essa impressão é do laboratório com frases fictícias. Não leve mensagens e respostas de clientes para os registros de operação.

Com `qwen3:0.6b` e `itens-v1`, nossa execução não acertou nenhuma das três conversas inteiras. A primeira leitura ficou incompleta. Na segunda, a quantidade e a unidade divergiram. Na terceira, erraram o conteúdo e o peso. As duas últimas também falharam nas perguntas. Os quatro acertos de C com exemplos mediam outro caminho de código. Deixe a decisão comercial com o atendente.

Este ensaio dá quarenta segundos a cada conversa para estudar o leitor isolado. A mesa usa o prazo menor do capítulo 31. Registre o resultado com o modelo e a máquina, sem projetar três exemplos sobre os clientes. Exija três conversas completas neste lote antes de considerar uma candidata e preserve a conferência humana mesmo se as três passarem.

[Sumário](Sum%C3%A1rio.md) · [Deixar ligado, restringir ou remover?](35%20-%20Deixar%20ligado%2C%20restringir%20ou%20remover.md)
