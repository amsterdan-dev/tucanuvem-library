# 10. Mensagens que chegam fora de ordem

A mensagem 3 chegou antes da 2. Bia perde a instrução se a tela jogar a 3 fora e o sinal cair novamente. Se a tela mostrar a 3 agora, ela fica sem saber a quem pedir a ficha. Há uma terceira opção. Guarde a 3 por um instante e mantenha o recibo no 1.

![Depois de mostrar 1, a tela guarda 3. Quando chega 2, ela libera 2 e 3 nessa ordem e só então confirma a posição 3.](imagens/lacuna.png)

## O que uma conexão ordenada não resolve

Dentro de uma conexão WebSocket, a ordem de transmissão é parte importante do protocolo. O cenário deste capítulo aparece quando reunimos **fontes diferentes**. A leitura do arquivo pode terminar depois de um aviso ao vivo. Uma repetição de um pedido anterior pode devolver algo que a tela já recebeu. Reconectar em outra máquina acrescenta mais uma origem. A posição do banco permite ordenar os fatos independentemente desse percurso.

## Escreva o marcador como uma consequência da lista

Em `aulas/10.cs` crie uma pequena área de espera indexada pela posição. A lista de mensagens visíveis contém somente uma sequência contínua da sala escolhida. `Ate` é calculado a partir dessa lista. Se uma mensagem não puder ser exibida, não poderá avançar o recibo.

```csharp
static partial class Central
{
    sealed class Tela(string sala)
    {
        readonly SortedDictionary<long, Mensagem> espera = new();
        public readonly List<Mensagem> Visiveis = [];
        public long Ate => Visiveis.LastOrDefault()?.Posicao ?? 0;

        public void Receber(Mensagem m, bool erro = false)
        {
            if (m.Sala != sala || m.Posicao <= Ate) return;
            if (erro) { Visiveis.Add(m); return; }
            espera[m.Posicao] = m;
            while (espera.Remove(Ate + 1, out var proxima)) Visiveis.Add(proxima);
        }
    }

    public static Task Aula10(bool erro, string[] args)
    {
        var tela = new Tela("azul");
        foreach (var n in new[] { 0, 2, 3 }) tela.Receber(Historico[n], erro);
        tela.Receber(Historico[3] with { Posicao = 2 }, erro);
        var parcial = tela.Ate;
        tela.Receber(Historico[1], erro);
        var antesDaRepeticao = tela.Ate;
        tela.Receber(Historico[2], erro);
        Console.WriteLine($"antes={parcial} depois={tela.Ate} total={tela.Visiveis.Count}");
        Exigir(parcial == 1 && antesDaRepeticao == 3 && tela.Visiveis.SequenceEqual(Historico.Take(3)), "lacuna aceita");
        return Task.CompletedTask;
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

Acompanhe os índices do vetor. `0` corresponde à posição 1, `2` corresponde à posição 3 e `3` traz uma mensagem da sala verde. O primeiro recado verde tem posição 1. Nossa tela já chegou ali e poderia ignorá-lo mesmo se faltasse o filtro. Por isso enviamos também uma posição 2 verde. Ela ocuparia justamente o espaço da frase azul que falta. A posição visível ainda deve ser 1. A posição 2 permite retirar duas entradas da espera. Antes de repetir a 3, confira se a tela já chegou até ela. O reenvio poderia esconder que a primeira cópia se perdeu. A segunda cópia da 3 não cria outro item.

O caminho errado escolhe a maior posição recebida e perde o 2. A tela pode acabar indicando `depois=3` nos dois modos. Compare o conjunto de mensagens, a ordem e o estado parcial. Essa combinação detecta uma lacuna mesmo quando o último número parece perfeito.

## Quando esperar se torna perigoso

O objeto é usado por um consumidor de cada vez. Se vários callbacks tentarem modificar a lista ao mesmo tempo, entregue os dados a uma fila com um único leitor ou proteja o trecho crítico. Uma estrutura ordenada não resolve concorrência por conta própria.

A espera também precisa de tamanho e idade máximos. Se chegar a posição um milhão quando o cursor está em 1, não reserve um milhão de posições. Interrompa a entrega incremental e peça um lote a partir da última posição contínua. Se o histórico expirou, inicie uma recuperação explícita. O teste de três frases não impõe esses limites operacionais.

Aplique a regra a um extrato que entrega lançamentos e uma fotografia de saldo. A fotografia pode substituir o saldo anterior. Ela não recupera a descrição do lançamento ausente. Desenhe dois marcadores se a aplicação precisar sustentar as duas promessas.

---

[O histórico que sobrevive à conexão](09%20-%20O%20hist%C3%B3rico%20que%20sobrevive%20%C3%A0%20conex%C3%A3o.md) · [Sumário](Sum%C3%A1rio.md) · [A segunda instância precisa saber](11%20-%20A%20segunda%20inst%C3%A2ncia%20precisa%20saber.md)
