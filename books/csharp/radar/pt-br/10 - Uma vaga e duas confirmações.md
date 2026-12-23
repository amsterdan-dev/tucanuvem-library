# 10. Uma vaga e duas confirmações

A última vaga para a oficina de encadernação saiu do painel. O saldo agora é zero. À porta chegam duas pessoas, cada uma com um comprovante. Que consulta ao saldo detectaria a duplicidade?

A portaria do capítulo anterior devolvia uma permissão depois de usar um serviço. Aqui uma confirmação consome a vaga de forma definitiva, até que outra operação de negócio a devolva. Vamos adotar uma regra pequena o suficiente para desenhar cada instrução envolvida.

## A regra que precisa sobreviver

Em uma disputa sem cancelamentos, partimos de uma vaga disponível e nenhum aceite. Depois de duas tentativas válidas, queremos exatamente um aceite. Em todos os casos, o número de vagas disponíveis somado ao de aceites deve conservar a capacidade inicial. A regra `livres >= 0` é necessária e insuficiente.

| Instante | Caixa A | Caixa B | Saldo | Aceites |
| --- | --- | --- | --- | --- |
| 1 | Lê 1 | | 1 | 0 |
| 2 | | Lê 1 | 1 | 0 |
| 3 | Grava 0 e confirma | | 0 | 1 |
| 4 | | Grava 0 e confirma | 0 | 2 |

Nenhuma leitura precisou enxergar metade de um número. Nenhuma gravação isolada produziu um saldo inválido. O problema está no intervalo entre observar e agir. Mesmo que só uma thread execute de cada vez, uma suspensão entre essas ações permite a outra operação avançar.

## Reproduza exatamente a intercalação

No projeto do capítulo 9, faça as duas tentativas pararem depois da leitura. Repare na diferença entre o título de posse da vaga e uma simples observação do saldo.

No modo `trocar`, depois da experiência com o número, vamos reabrir a oficina em uma segunda simulação. Desta vez a confirmação traz o nome do comprador. Se o saldo cair para zero, só podemos entregar a vaga a quem aparece no comprovante. Antes de escrever, encontre no código onde os dois caixas esperam e onde um deles precisa avançar sozinho.

**Arquivo `Radar/Reserva.cs`**

```csharp
static class Reserva
{
    public static async Task<int> Disputar(bool atomica)
    {
        int livres = 1, leituras = 0;
        var abrir = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);

        async Task<bool> Tentar()
        {
            int visto = Volatile.Read(ref livres);
            if (Interlocked.Increment(ref leituras) == 2) abrir.TrySetResult();
            await abrir.Task.WaitAsync(TimeSpan.FromSeconds(4));
            if (visto != 1) return false;
            if (atomica)
                return Interlocked.CompareExchange(ref livres, 0, 1) == 1;
            Volatile.Write(ref livres, 0);
            return true;
        }

        var aceites = await Task.WhenAll(Tentar(), Tentar());
        int vendas = aceites.Count(sim => sim);
        Console.WriteLine($"leituras={leituras} vendas={vendas} livres={livres}");
        if (leituras != 2 || vendas != 1 || livres != 0) return 25;
        return await ComTitular() ? 0 : 25;
    }

    static async Task<bool> ComTitular()
    {
        var trava = new System.Threading.Lock();
        var abrir = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        int prontas = 0, saldo = 1;
        string? titular = null;

        async Task<string?> Pedir(string nome)
        {
            if (Interlocked.Increment(ref prontas) == 2) abrir.SetResult();
            await abrir.Task.WaitAsync(TimeSpan.FromSeconds(4));
            lock (trava)
            {
                if (saldo == 0) return null;
                titular = nome;
                saldo--;
                return nome;
            }
        }

        var respostas = await Task.WhenAll(Pedir("Lia"), Pedir("Davi"));
        var recibos = respostas.Where(nome => nome is not null).ToArray();
        bool confere = recibos.Length == 1 && recibos[0] == titular;
        Console.WriteLine($"recibos={recibos.Length} saldo={saldo} titular correto={confere}");
        return saldo == 0 && confere;
    }
}
```

A variável `livres` foi declarada uma única vez na chamada a `Disputar`. A função local captura essa variável. Já `visto` pertence a cada execução de `Tentar`. Dois caixas podem guardar cópias com o valor 1 enquanto a vaga real já passou para zero.

Avalie os argumentos de `Task.WhenAll` da esquerda para a direita. A primeira chamada observa 1 e para no portão. A segunda também lê 1 antes de abri-lo. A partir desse ponto a ordem das confirmações é livre. O portão só controla a parte que produz o erro. Repetir um teste concorrente mil vezes esperando ter sorte deixaria essa parte ao acaso.

`Volatile.Read` e `Volatile.Write` expressam requisitos de visibilidade e de ordenação de acessos à memória. Separar uma leitura e uma escrita desse modo ainda permite que os dois caixas tomem a decisão sobre o mesmo retrato. Trocar `int` por outro tipo “mais forte” também não repararia a sequência.

## Onde exatamente uma pessoa ganha?

Em [Interlocked.CompareExchange](https://learn.microsoft.com/en-us/dotnet/api/system.threading.interlocked.compareexchange?view=net-10.0), leia os argumentos em voz alta. Na posição `livres`, grave 0 se o valor atual for 1. A comparação e a troca fazem parte de uma operação indivisível. O método devolve o valor encontrado **antes** da tentativa.

| Antes da tentativa | O que fica na posição | Valor devolvido | O que pode dizer ao comprador |
| --- | --- | --- | --- |
| 1 | 0 | 1 | Confirmado |
| 0 | 0 | 0 | Indisponível |

Uma consulta posterior a `livres` devolveria zero nos dois casos. Só a operação que encontrou 1 tem autorização para emitir o aceite. Chamamos esse ponto, em que a mudança parece acontecer de uma vez aos demais participantes, de ponto de linearização. O registro do resultado em `aceites` permite somar as confirmações depois que todas as tentativas terminaram.

**Em `Radar/Program.cs`, substitua**

```csharp
Console.Error.WriteLine("Uso: ambiente [esperado] | pacotes n | fila | pausa pronta|pendente | encontro fila|juntas | paralelo n grau | falhas primeira|todas | cancelar local|usuario|prazo | limite reter|liberar");
```

**Por**

```csharp
if (args is ["vaga", "ler" or "trocar"])
    return await Reserva.Disputar(args[1] == "trocar");

Console.Error.WriteLine("Uso: ambiente [esperado] | pacotes n | fila | pausa pronta|pendente | encontro fila|juntas | paralelo n grau | falhas primeira|todas | cancelar local|usuario|prazo | limite reter|liberar | vaga ler|trocar");
```

```bash
# Máquina A
docker compose run --rm -T dev dotnet run --project Radar -c Release -- vaga ler
echo "$?"
docker compose run --rm -T dev dotnet run --project Radar -c Release -- vaga trocar
echo "$?"
```

A versão `ler` deve produzir `leituras=2 vendas=2 livres=0` e saída 25. Na versão `trocar`, procure `leituras=2 vendas=1 livres=0` e saída 0. Em `trocar` haverá ainda uma segunda linha, `recibos=1 saldo=0 titular correto=True`. Compare só a primeira linha por enquanto. O saldo disponível é igual nos dois modos. Volte à pergunta da abertura. Não havia consulta ao saldo atual capaz de distinguir os históricos.

**Em `m`, substitua**

```bash
  help) echo "ambiente | pacotes | fila | pausa | encontro | paralelo | falhas | cancelar | limite | dotnet | shell | down" ;;
```

**Por**

```bash
  help) echo "ambiente | pacotes | fila | pausa | encontro | paralelo | falhas | cancelar | limite | vaga | dotnet | shell | down" ;;
  vaga) radar vaga "$@" ;;
```

```bash
# Máquina A
./m vaga ler
echo "$?"
./m vaga trocar
echo "$?"
```

## Escolha a unidade de proteção

Volte a `ComTitular`. A chamada `Pedir` devolve um nome a quem ganhou e `null` a quem perdeu. As duas esperam pelo mesmo portão. Depois da abertura, a primeira a entrar em `lock` verifica a vaga, registra o nome e consome o saldo. A outra só consegue entrar depois que a primeira sair, quando encontrará zero. A leitura final acontece depois de `WhenAll`, quando já não há escritores. Se o painel lesse durante a disputa, também precisaria da mesma trava para ler o par de dados.

Para essa seção curta e síncrona usamos uma instância dedicada de [`System.Threading.Lock`, recomendada desde C# 13 e .NET 9](https://learn.microsoft.com/en-us/dotnet/csharp/language-reference/statements/lock). O compilador reconhece o tipo da variável e usa `EnterScope` para liberar a trava mesmo no `return`. Criar uma trava dentro de cada chamada de `Pedir` deixaria cada caixa proteger apenas a si mesmo. Já esperar o portão dentro da região impediria o outro caixa de avançar se ele precisasse da mesma trava para abri-lo. A linguagem proíbe `await` no corpo do `lock`.

Faça uma previsão na cópia de treino. Troque `if (saldo == 0) return null;` por `if (saldo == 0) { titular = nome; return null; }`. Execute `./m vaga trocar` e confira o código de saída com `echo "$?"`. A trava ainda funciona. Há um único recibo e o saldo final é zero, mas a última pessoa sobrescreveu o nome da primeira. Espere `titular correto=False` e saída 25. Restaure a guarda e procure `True` e saída zero. Evite exigir que Lia ganhe. O compromisso vale para qualquer ordem de entrada.

Suponha agora que a confirmação também precise gravar o documento do comprador em uma lista local. Se o processo ficar sem memória depois da troca, quem ocupa a vaga? Um número protegido não torna atômica a atualização de uma segunda estrutura. Uma região crítica curta sob uma chave comum pode ser mais legível para um estado composto mantido em memória. Defina o que fazer se a segunda operação lançar uma exceção. A exclusão mútua por si só não desfaz alterações.

Para duas réplicas com estado durável, a memória de cada uma é independente. Uma condição de escrita no armazenamento comum, uma restrição de unicidade e uma transação podem ser necessárias conforme a regra. Evite segurar uma trava local enquanto espera um serviço externo. As outras réplicas nem enxergam essa trava.

## A última vaga de outra sessão

1. Imagine que a vaga foi vendida, cancelada e oferecida novamente entre a leitura e a troca. O valor passou de 1 a 0 e voltou a 1. Quando o algoritmo continua válido? Quando precisamos de uma versão?
2. Um palco tem duas fileiras com dez lugares. Uma empresa quer reservar um lugar em cada fileira ou sair sem nenhuma reserva. Dois `CompareExchange` independentes bastam?

### Depois da tentativa

Se o compromisso se refere a qualquer vaga disponível ao preço atual, talvez a nova disponibilidade seja aceitável. Se o comprador confirmou um preço, sessão ou condição anterior, o valor numérico igual pode esconder mudança de significado. Compare também a identidade ou a versão do objeto de oferta. Esse retorno aparente ao estado inicial é conhecido como problema ABA.

Não. Se a primeira troca reservar um lugar e a segunda falhar por falta de vagas, a empresa ficará com uma reserva parcial. Uma saída é reunir as duas posições sob a mesma autoridade e proteger a decisão conjunta. Se a solução precisar tomar duas travas distintas, a próxima pergunta é em que ordem adquiri-las.

[Voltar ao sumário](Sum%C3%A1rio.md)
