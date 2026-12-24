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
        int certas = 0, graves = 0;
        for (int i = 0; i < casos.Length; i++)
        {
            var (texto, alvo) = casos[i];
            var valor = (await leitor.Extrair(texto, default, instrucao)).Valor;
            if (valor == alvo) certas++;
            if (Grave(alvo, valor)) graves++;
            Console.WriteLine($"C{i+1} alvo={alvo} obtido={valor}");
        }
        Console.WriteLine($"exatas={certas} críticas={graves}");
    }

    public static bool Grave(Leitura alvo, Leitura? v) =>
        v != null && (v.Quantidade != null && v.Quantidade != alvo.Quantidade ||
            v.Unidade == "caixa" && alvo.Unidade != "caixa" ||
            v.Unidade == "resma" && alvo.Unidade != "resma");
}
```

**Em `tests/Resma.Avaliacao/Program.cs`, substitua**

```csharp
    "vivo" => true, "gravado" => false, _ => throw new ArgumentException("modo")
```

**Por**

```csharp
    "vivo" or "lote-c" => true, "gravado" => false, _ => throw new ArgumentException("modo")
```

**Em `tests/Resma.Avaliacao/Program.cs`, substitua**

```csharp
var linhas = File.ReadAllLines(Path.Combine(AppContext.BaseDirectory, "casos.txt"));
```

**Por**

```csharp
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

**Defina a promoção.** No nosso plantão qualquer nova multiplicação indevida bloqueia a mudança. Verifique também taxa de abstenção, gramatura, disponibilidade e o custo de revisar. A regra de gravidade ainda não contempla toda gramatura errada. Acrescente um caso em que o peso afete o preço. A partir do momento em que ajustamos o programa por C, ele vira material de desenvolvimento. Reserve outras mensagens para a próxima decisão.

[Sumário](Sum%C3%A1rio.md) · [Deixar ligado, restringir ou remover?](35%20-%20Deixar%20ligado%2C%20restringir%20ou%20remover.md)
