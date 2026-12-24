# 2. A conta das consultas vazias

Imagine uma pessoa no balcão perguntando a cada dois segundos “já responderam?”. Durante um minuto ela faz trinta perguntas. Se a resposta chegar uma única vez, quantas dessas idas poderiam ter sido poupadas?

Vamos começar com a solução que quase toda equipe sabe operar. A tela pergunta por HTTP se há alguma coisa nova. A central devolve uma lista e encerra a resposta. Esse método de consulta periódica costuma receber o nome de *polling*. Antes de trocá-lo, meça que trabalho ele está fazendo.

## Um relógio que cabe em seis linhas

Na rodada 2 a central publica a primeira mensagem. Na rodada 5 publica a segunda. As demais rodadas não trazem novidade. Faça a conta com duas estratégias. Na primeira sempre peça tudo o que existe. Na segunda peça apenas o que vier depois da última posição vista.

| Rodada | Posições existentes | Resposta a partir do início | Resposta depois da última leitura |
| --- | --- | --- | --- |
| 1 | Nenhuma | Vazia | Vazia |
| 2 | 1 | 1 | 1 |
| 3 | 1 | 1 | Vazia |
| 4 | 1 | 1 | Vazia |
| 5 | 1 e 2 | 1 e 2 | 2 |
| 6 | 1 e 2 | 1 e 2 | Vazia |

Guarde as mensagens completas. Duas respostas com as posições certas ainda poderiam exibir o texto errado. Compare a sala, a posição e a frase de cada registro com os dois primeiros itens de `Historico`.

Em `aulas/02.cs` a rodada funciona como relógio lógico. A preferência por rodadas nos permite reproduzir a ordem sem esperar seis intervalos reais. `Servidor` e `Cliente`, em `Base.cs`, iniciam o Kestrel em uma porta livre da própria bancada. Cada pergunta atravessa HTTP de verdade.

```csharp
static partial class Central
{
    public static async Task Aula02(bool erro, string[] args)
    {
        await using var app = Servidor();
        long publicada = 0;
        app.MapGet("/avisos", (long apos) =>
            Historico.Where(m => m.Sala == "azul" && m.Posicao > apos && m.Posicao <= publicada).ToArray());
        using var http = await Cliente(app);
        int vazias = 0;
        var lidas = new List<Mensagem>();
        for (int rodada = 1; rodada <= 6; rodada++)
        {
            if (rodada == 2 || rodada == 5) Interlocked.Increment(ref publicada);
            long apos = erro ? 0 : lidas.LastOrDefault()?.Posicao ?? 0;
            var respostas = await http.GetFromJsonAsync<Mensagem[]>($"/avisos?apos={apos}");
            if (respostas!.Length == 0) vazias++;
            lidas.AddRange(respostas);
        }
        Console.WriteLine($"pedidos=6 vazios={vazias} itens={lidas.Count}");
        Exigir(vazias == 4 && lidas.SequenceEqual(Historico.Take(2)), "consulta repetitiva");
    }
}
```

```bash
docker compose run --rm -T dev bash montar 02 aula
docker compose run --rm -T dev bash montar 02 erro

./m aula 02
./m erro 02
docker compose run --rm -T dev bash validar 02
```

Procure `pedidos=6 vazios=4 itens=2`. A versão defeituosa traz sete itens ao todo. Não criamos dados novos. O excesso corresponde a repetir linhas que a tela já recebeu. Repare que o número de pedidos permanece seis. Um cursor reduz o que vem na resposta. Para mudar a quantidade de chamadas precisaremos alterar a conversa entre cliente e servidor.

## Quando aceitar o custo

Com seis mil telas e uma pergunta a cada dois segundos, a média idealizada fica em três mil pedidos por segundo. Isso pressupõe distribuição uniforme e ignora variações de tempo de resposta. Se todas iniciarem juntas, a carga pode se concentrar em rajadas. A espera percebida por uma novidade pode se aproximar de dois segundos, além do tempo de rede e processamento.

Um painel que acompanha um caminhão a cada cinco minutos pode tolerar consultas espaçadas. Um atendente esperando a resposta a uma pergunta curta pode precisar de algo bem mais rápido. Pergunte qual atraso ainda permite realizar o trabalho. Reduzir o intervalo pela metade também dobra a frequência de pedidos.

Há uma alternativa intermediária. A central pode segurar a pergunta até chegar uma resposta ou terminar um prazo. Esse mecanismo, chamado *long polling*, evita algumas respostas vazias e inicia outra consulta depois de cada conclusão. Vamos primeiro experimentar uma opção em que muitas novidades percorrem a mesma resposta.

---

[A frase que ninguém ouviu](01%20-%20A%20frase%20que%20ningu%C3%A9m%20ouviu.md) · [Sumário](Sum%C3%A1rio.md) · [Um aviso por vez com SSE](03%20-%20Um%20aviso%20por%20vez%20com%20SSE.md)
