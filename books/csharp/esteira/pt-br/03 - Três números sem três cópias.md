# 3. Três números sem três cópias

Escreva `37;349;7` numa folha. Para entregar o preço a um colega você pode copiar 349 para outro papel ou apontar onde o número começa e termina. As duas ações dão a mesma informação. Em cem mil repetições, quantos papéis você prepara?

## Defina o que precisa continuar igual

O contrato de `Separar` aceita exatamente três inteiros. Vamos usar a linha curta no teste de custo para tirar o tamanho do arquivo da conversa. O preço é 349 centavos em todas as repetições. Se o leitor novo somar o saldo, parecerá eficiente e entregará o total errado. Antes de medir qualquer byte, compare a oferta inteira com a que o método antigo produz.

| Índices | Conteúdo | Recorte |
| --- | --- | --- |
| 0 e 1 | 37 | Do início até o primeiro separador, sem incluí-lo |
| 3 a 5 | 349 | Depois do primeiro até antes do último |
| 7 | 7 | Depois do último até o fim |

## Substitua cópias por intervalos

Abra `aulas/03.cs` e escreva o corpo de `Ler` com esses intervalos. Use `ReadOnlySpan<char>`. Trata-se de uma janela de leitura sobre caracteres já existentes. Ela carrega a informação de onde olhar e de quantos caracteres há ali. `[..a]` exclui a ponta final. O deslocamento `a + 1` pula o próprio separador.

```csharp
static partial class Esteira
{
    static Oferta Ler(ReadOnlySpan<char> texto)
    {
        int a = texto.IndexOf(';');
        int b = texto.LastIndexOf(';');
        if (a <= 0 || b <= a + 1) throw new FormatException("campos incompletos");
        return new(int.Parse(texto[..a]), int.Parse(texto[(a + 1)..b]),
                   int.Parse(texto[(b + 1)..]));
    }

    public static Task Aula03(bool erro, string[] args)
    {
        string linha = "37;349;7";
        if (Ler(linha) != Separar(linha)) throw new Exception("semântica");
        const int vezes = 100_000;
        long soma = 0;
        long inicio = GC.GetAllocatedBytesForCurrentThread();
        for (int i = 0; i < vezes; i++)
            soma += (erro ? Separar(linha) : Ler(linha)).Centavos;
        long bytes = GC.GetAllocatedBytesForCurrentThread() - inicio;
        Console.WriteLine($"centavos={soma} bytes/linha={(double)bytes / vezes:F2}");
        if (soma != 34_900_000) throw new Exception("total");
        Exigir(bytes < vezes * 8L, "alocação por linha");
        return Task.CompletedTask;
    }
}
```

No exemplo, `a` vale 2 e `b` vale 6. Com um único separador, ambos apontariam para o mesmo lugar. Com quatro campos, o trecho central ainda conteria um ponto e vírgula e a conversão falharia. Os espaços ao fim usados em `Gerar` são admitidos pela conversão de inteiros. A janela existe dentro do método síncrono. Devolvemos três números por valor. Assim, nenhum consumidor precisa continuar segurando os caracteres de uma remessa antiga. O [guia de memória do .NET](https://learn.microsoft.com/en-us/dotnet/standard/memory-and-spans/memory-t-usage-guidelines) ajuda a decidir quem pode guardar um trecho e por quanto tempo.

## Leia o contador certo

```bash
docker compose run --rm -T dev bash montar 03 aula
docker compose run --rm -T dev bash montar 03 erro

./m aula 03
./m erro 03
docker compose run --rm -T dev bash validar 03
```

Na preparação desta edição vimos `centavos=34900000` nas duas leituras. Obtivemos 136 bytes por passagem com divisão de strings e 0,00 com os recortes. Primeiro chamamos os dois métodos uma vez. Depois guardamos o valor de `GC.GetAllocatedBytesForCurrentThread`, executamos o laço e subtraímos o início. A escrita na tela fica fora do intervalo. O orçamento de oito bytes por linha é uma cerca para detectar a volta das cópias nesta versão do laboratório. O número exato depende da execução.

Esse contador acompanha alocações gerenciadas no trabalhador atual. Mesmo uma coleta que recuperasse tudo no meio deixaria a contagem crescer. O resultado do capítulo anterior respondia outra pergunta, sobre o que precisava continuar vivo. Uma aplicação pode ter poucas referências duradouras e gastar muito tempo criando e descartando objetos. Também pode reter um único vetor enorme criado antes da medição e registrar zero neste intervalo.

## Tente quebrar a conclusão

Faça um teste separado com `37;34;9;7`. É legítimo simplesmente ler 34 como preço e 7 como saldo? E se a linha fosse um registro de acesso cujo campo central admite o próprio separador entre aspas?

**Resposta comentada.** Na feira, quatro campos indicam dano. Ignorar o terceiro esconderia uma coluna inesperada do fornecedor. No registro de acesso, só a regra de aspas permite determinar onde o campo acaba. Reaproveitar o recorte mudaria o significado dos dados. Até aqui sempre medimos uma sequência contínua de instruções. Quando um preço precisa esperar pela confirmação de outra pessoa, até a identidade do trabalhador pode mudar entre o começo e o fim.

---

[Uma remessa maior que a memória](02%20-%20Uma%20remessa%20maior%20que%20a%20mem%C3%B3ria.md) · [Sumário](Sum%C3%A1rio.md) · [O preço ainda não chegou](04%20-%20O%20pre%C3%A7o%20ainda%20n%C3%A3o%20chegou.md)
