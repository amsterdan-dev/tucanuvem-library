# 15. O plantão da feira

Às 9h duas escolas disputam o painel. A escola A abre duas abas. B abre uma. O relatório diz que atendemos dois dos três pedidos. A diretora de B diz que ninguém da escola conseguiu consultar os preços. As duas informações podem estar corretas?

Este é seu primeiro plantão na feira. Antes de abrir o editor, escreva o parecer que gostaria de entregar. Qual é a unidade de sucesso, um pedido ou uma escola? Quando se esgotam as vagas, o que o cliente pode concluir pelo código HTTP? Depois da rajada, como você vai provar que o serviço continua útil?

## Um contrato que pode reprovar uma execução rápida

O painel da feira terá duas vagas de atendimento no total. Durante a inscrição, a equipe quer que as duas escolas consigam consultar pelo menos uma vez na rajada descrita. Dentro de cada atendimento, mantenha as duas permissões de rede e uma de cálculo do capítulo anterior.

Vamos encenar a chegada na mesma ordem nos dois ensaios. As abas de A chegam primeiro. Um portão as mantém dentro do atendimento **antes de consultar as lojas**. Essa pausa representa trabalho pendente sob controle da prova. Não há loja lenta nem núcleo calculando durante a pausa. Se B falhar aqui, procurar a causa na velocidade de Sul seria um erro de diagnóstico.

| Marco | Política solta | Política por escola |
| --- | --- | --- |
| A1 entra e espera | ocupa uma de duas vagas | ocupa uma de duas vagas |
| A2 chega | ocupa a segunda | excede a cota de A |
| B1 chega | encontra o painel lotado | consulta e recebe o boletim |
| Libere A2, depois A1 | as duas concluem | só A1 aguardava |
| A3 após a rajada | deve passar | deve passar |

Esconda as duas últimas colunas. Desenhe as permissões locais e globais que cada pedido adquiriu. Em particular, se B conseguiu a permissão da escola mas perdeu a disputa pela vaga global, quem devolve a primeira?

## Monte a prova

**Arquivo `Radar/Plantao.cs`**

```csharp
static class Plantao
{
    static TaskCompletionSource Sinal() =>
        new(TaskCreationOptions.RunContinuationsAsynchronously);

    public static async Task<int> Comparar(bool justo)
    {
        int a = await Rodada(justo, "A", "B");
        int b = await Rodada(justo, "B", "A");
        return a == b ? a : 35;
    }

    static Task<int> Rodada(bool justo, string primeira, string outra) =>
        Painel.ComLojas(async origem =>
    {
        using var painel = new Painel(origem, 1, _ => Task.CompletedTask);
        using var total = new SemaphoreSlim(2, 2);
        int teto = justo ? 1 : 2;
        using var escolaA = new SemaphoreSlim(teto, teto);
        using var escolaB = new SemaphoreSlim(teto, teto);
        var entrou = new[] { Sinal(), Sinal() };
        var abrir = new[] { Sinal(), Sinal() };

        async Task<IResult> Atender(string escola, int ordem, CancellationToken ct)
        {
            if (escola is not ("A" or "B") || ordem is < 1 or > 3)
                return Results.BadRequest();
            var local = escola == "A" ? escolaA : escolaB;
            if (!await local.WaitAsync(0, ct)) return Results.StatusCode(429);
            try
            {
                if (!await total.WaitAsync(0, ct)) return Results.StatusCode(503);
                try
                {
                    if (escola == primeira && ordem <= 2)
                    {
                        entrou[ordem - 1].TrySetResult();
                        await abrir[ordem - 1].Task.WaitAsync(ct);
                    }
                    return await painel.Atender(ct);
                }
                finally { total.Release(); }
            }
            finally { local.Release(); }
        }

        return await Bancada.Rodar(app =>
        {
            app.MapGet("/escolas/{escola}/{ordem:int}", Atender);
        }, async cliente =>
        {
            Task<int> Pedir(string pedido) => Boletim.Pedir(cliente, "/escolas/" + pedido);
            var prazo = TimeSpan.FromSeconds(5);
            var inicial = Pedir(primeira + "/1");
            Task<int>? repetida = null;
            int vizinha;
            try
            {
                await entrou[0].Task.WaitAsync(prazo);
                repetida = Pedir(primeira + "/2");
                await Task.WhenAny(entrou[1].Task, repetida).WaitAsync(prazo);
                vizinha = await Pedir(outra + "/1");
                Console.WriteLine($"{outra}1={vizinha} vagas durante a pausa={total.CurrentCount}");
                abrir[1].TrySetResult();
                await repetida;
            }
            catch
            {
                foreach (var porta in abrir) porta.TrySetResult();
                await Boletim.Drenar(inicial, repetida);
                throw;
            }
            abrir[0].TrySetResult();

            int um = await inicial, dois = await repetida;
            int volta = await Pedir(primeira + "/3");
            int aceitos = new[] { um, dois, vizinha }.Count(x => x == 200);
            Console.WriteLine($"{primeira}1={um} {primeira}2={dois} aceitos={aceitos} volta={volta} livres={total.CurrentCount}");
            if (!painel.Conferir() || total.CurrentCount != 2 || escolaA.CurrentCount != teto ||
                escolaB.CurrentCount != teto || um != 200 || volta != 200 || aceitos != 2)
                return 35;
            return (dois, vizinha) switch { (200, 503) => 34, (429, 200) => 0, _ => 35 };
        });
    });
}
```

Na primeira rodada, só A tenta abrir duas abas. No modo `justo`, dar duas permissões a B por engano já faria a conferência do saldo final falhar. Mas e se o serviço devolvesse 503 em vez de 429 apenas quando B atingisse a própria cota? A primeira rodada passaria. Por isso `Comparar` inverte os papéis em um painel novo. Agora B mantém a primeira aba aberta e tenta abrir a segunda. Com a resposta errada, a prova termina com 35 mesmo que todas as vagas sejam devolvidas.

Leia os dois `try` de dentro para fora. Se o serviço não tem mais vagas, o `return` ainda passa pela liberação da permissão da escola. Se foi a própria escola que chegou à cota, não há nada a liberar. O código 429 comunica o limite daquele cliente. O 503 comunica falta de capacidade compartilhada neste serviço. Os dois motivos são importantes para a operação e para quem decide quando tentar novamente.

A segunda aba cria uma dificuldade no teste. Se for aceita, precisamos aguardar até ela entrar. Se for rejeitada, esse sinal nunca virá. `WhenAny` permite avançar diante do sinal **ou** do término do pedido. Ele apenas informa que um dos dois terminou. Ainda precisamos aguardar `repetida` para observar falhas e o resultado HTTP. Aguardar uma tarefa mais de uma vez não repete o pedido.

Os portões abrem em ordem para que as operações aceitas não disputem por acaso a vaga de cálculo. O efeito dessa outra disputa foi isolado no capítulo 14. Se a conferência falhar ou estourar o prazo, o `catch` abre ambos os portões e aguarda com `Boletim.Drenar` as tarefas já iniciadas antes de relançar o erro. Se a segunda ainda não começou, a variável `repetida` vale `null` e a limpeza a ignora. No caminho normal, só começamos A3 quando as solicitações anteriores já terminaram.

**Em `Radar/Program.cs`, substitua**

```csharp
Console.Error.WriteLine("Uso: ambiente [esperado] | pacotes n | fila | pausa pronta|pendente | encontro fila|juntas | paralelo n grau | falhas primeira|todas | cancelar local|usuario|prazo | limite reter|liberar | vaga ler|trocar | caixas ciclo|ordem | pool bloquear|aguardar | canal perder|esperar | painel exceder|limitar");
```

**Por**

```csharp
if (args is ["plantao", "solto" or "justo"])
    return await Plantao.Comparar(args[1] == "justo");

Console.Error.WriteLine("Uso: ambiente [esperado] | pacotes n | fila | pausa pronta|pendente | encontro fila|juntas | paralelo n grau | falhas primeira|todas | cancelar local|usuario|prazo | limite reter|liberar | vaga ler|trocar | caixas ciclo|ordem | pool bloquear|aguardar | canal perder|esperar | painel exceder|limitar | plantao solto|justo");
```

## Faça o plantão

```bash
# Máquina A
docker compose run --rm -T dev dotnet run --project Radar -c Release -- plantao solto
echo "$?"
docker compose run --rm -T dev dotnet run --project Radar -c Release -- plantao justo
echo "$?"
```

Ignore a ordem dos relatos de chegada às livrarias. Recolha os marcos que identificam pedidos e recursos.

```text
B1=503 vagas durante a pausa=0
A1=200 A2=200 aceitos=2 volta=200 livres=2
rede=2 cálculo=1
A1=503 vagas durante a pausa=0
B1=200 B2=200 aceitos=2 volta=200 livres=2
rede=2 cálculo=1
34
B1=200 vagas durante a pausa=1
A1=200 A2=429 aceitos=2 volta=200 livres=2
rede=2 cálculo=1
A1=200 vagas durante a pausa=1
B1=200 B2=429 aceitos=2 volta=200 livres=2
rede=2 cálculo=1
0
```

Por que uma vaga livre na primeira rodada do modo `justo` se B acabou de conseguir entrar? O cliente já recebeu a resposta de B quando medimos. B devolveu a vaga e A1 continua parada. Uma amostra do contador de vagas não reconstrói sozinha o histórico de ocupação.

O retorno 34 identifica o conflito com a meta das escolas. O 35 indica quebra das condições do ensaio. Interrompa a comparação se a recuperação, o número de sucessos ou as permissões finais divergirem. Um erro no corpo de uma resposta bem-sucedida também encerra a prova com erro.

Agora guarde o comando curto e repita com uma CPU. Use a mesma cota nos dois modos. O significado dos resultados deve permanecer. A duração pode mudar.

**Em `m`, substitua**

```bash
  help) echo "ambiente | pacotes | fila | pausa | encontro | paralelo | falhas | cancelar | limite | vaga | caixas | pool | canal | painel | dotnet | shell | down" ;;
```

**Por**

```bash
  help) echo "ambiente | pacotes | fila | pausa | encontro | paralelo | falhas | cancelar | limite | vaga | caixas | pool | canal | painel | plantao | dotnet | shell | down" ;;
  plantao) radar plantao "$@" ;;
```

```bash
# Máquina A
./m plantao solto
echo "$?"
./m plantao justo
echo "$?"
```

```bash
# Máquina A
RADAR_CPUS=1 ./m plantao solto
echo "$?"
RADAR_CPUS=1 ./m plantao justo
echo "$?"
```

## Seu parecer

Se alguém olhar apenas para o total de respostas 200 durante a rajada, as duas políticas empatam em 2 de 3. Por escola, a cobertura passa de 1 de 2 para 2 de 2. O segundo resultado satisfaz nosso objetivo. Há um custo. Se só A estiver presente, sua segunda aba ficará de fora mesmo com uma vaga global ociosa. A regra rígida privilegia cobertura no cenário combinado. Um empréstimo de capacidade ociosa exigiria outra política e outra prova.

O nome `justo` vale para o critério que declaramos. Com três escolas e duas vagas, uma delas ainda pode perder todas as disputas. `SemaphoreSlim` não garante ordem de chegada. Uma promessa de espera máxima exigiria observar a fila, a duração dos atendimentos e o destino de cada cliente ao longo do tempo.

Há também uma fronteira de confiança. A letra na URL é apenas uma etiqueta para duas entidades conhecidas do laboratório. Em um serviço real, derive a partição de uma identidade verificada e de uma autorização válida. Limite quantas chaves podem existir e por quanto tempo. Não deixe um chamador criar uma partição por requisição ou escolher a escola vizinha. Estude os [limitadores particionados do ASP.NET Core](https://learn.microsoft.com/en-us/aspnet/core/performance/rate-limit?view=aspnetcore-10.0) e a [semântica de 429](https://www.rfc-editor.org/rfc/rfc6585.html#section-4) antes de escrever seu próprio middleware. Um teto de simultaneidade regula ocupação. Pedidos rápidos podem atravessá-lo muitas vezes por segundo.

## Desafio de encerramento

A próxima feira quer dobrar o número de escolas. Redija cinco linhas para a equipe com observação, mecanismo, escolha, risco e teste que faria você rever a escolha. Considere também os chamados do primeiro capítulo. Você compraria CPU? Colocaria `async` em todos os métodos? Decida que dado pedir antes de qualquer mudança.

### Um parecer possível

- **Observação.** Com duas vagas, as duas execuções serviram o mesmo número de pedidos. Só uma atendeu ambas as escolas. A3 funcionou e todas as permissões voltaram.
- **Mecanismo.** A ocupou a entrada antes de começar a E/S. O painel devolveu 503 a B sem consultar lojas. Limitar A a uma vaga transferiu a recusa para sua segunda aba.
- **Escolha.** Na janela de inscrição dessas duas escolas, aplicar a cota por identidade. Acompanhar escolas atendidas, recusas por causa, duração por fase e resultados corretos. Manter uma forma de voltar à política anterior.
- **Risco.** Uma escola sozinha pode ver capacidade ociosa. Instâncias adicionais também mudam o alcance dos contadores. Medir por escola sem expor dados pessoais e sem criar uma série de métricas ilimitada.
- **Próxima prova.** Repetir com quatro escolas, variar a ordem, manter a mesma carga oferecida entre políticas e inserir uma origem lenta em ensaio separado. Observar tempo de espera e percentis por grupo, inclusive as recusas. Se a mesma escola nunca entrar, investigar uma fila por escola com rodízio, prazo e capacidade finita.

Volte ao desenho da primeira aula. Para as ofertas, observe quantas consultas se sobrepõem, quanto tempo cada origem leva e onde há espera. Para os pacotes, comece pelas contagens e compare custo de CPU e tempo decorrido sob uma cota conhecida. No plantão, confira quem conseguiu entrar antes de discutir velocidade. Este ensaio controlado explica uma decisão de admissão. Para estimar requisições por segundo, ainda faltam um gerador de carga independente, uma distribuição realista de custos, aquecimento, repetições e observação de saturação.

Encerre a bancada como aprendeu no início. Permanecem os fontes e o caderno de evidências. Se outra pessoa puder refazer a falha e explicar por que o conserto funciona dentro dos limites que você registrou, ela já tem como avaliar sua recomendação.

```bash
# Máquina A
docker compose down
./m down
```

## A linha que o relatório omitiu

O relatório do plantão diz que, depois da limpeza, não sobrou trabalho. O autor concluiu que todas as desistências liberaram as vagas imediatamente. Que resultado do Radar você apresentaria para contestar a conclusão?

**Resposta comentada.** O modo `local` termina limpo e mesmo assim devolve 21. Guarde a sequência completa. Quem desistiu, qual era a atividade da origem e o que a limpeza fez. Nenhuma dessas medidas sozinha dá o tempo real até a liberação. Para estimá-lo seria preciso marcar os instantes nos dois lados e repetir o ensaio.

[Voltar ao sumário](Sum%C3%A1rio.md)
