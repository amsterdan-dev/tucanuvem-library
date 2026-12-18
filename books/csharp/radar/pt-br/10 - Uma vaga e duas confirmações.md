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
        return leituras == 2 && vendas == 1 && livres == 0 ? 0 : 25;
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

A versão `ler` deve produzir `leituras=2 vendas=2 livres=0` e saída 25. Na versão `trocar`, procure `leituras=2 vendas=1 livres=0` e saída 0. A mesma linha de saldo aparece nas duas saídas. Volte à pergunta da abertura. Não havia consulta ao saldo atual capaz de distinguir os históricos.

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

Suponha que a confirmação também precise gravar o documento do comprador em uma lista local. Se o processo ficar sem memória depois da troca, quem ocupa a vaga? Um número protegido não torna atômica a atualização de uma segunda estrutura. Uma região crítica curta sob uma chave comum pode ser mais legível para um estado composto mantido em memória. Defina o que fazer se a segunda operação lançar uma exceção. A exclusão mútua por si só não desfaz alterações.

Para duas réplicas com estado durável, a memória de cada uma é independente. Uma condição de escrita no armazenamento comum, uma restrição de unicidade e uma transação podem ser necessárias conforme a regra. Evite segurar uma trava local enquanto espera um serviço externo. As outras réplicas nem enxergam essa trava.

## A última vaga de outra sessão

1. Imagine que a vaga foi vendida, cancelada e oferecida novamente entre a leitura e a troca. O valor passou de 1 a 0 e voltou a 1. Quando o algoritmo continua válido? Quando precisamos de uma versão?
2. Um palco tem duas fileiras com dez lugares. Uma empresa quer reservar um lugar em cada fileira ou sair sem nenhuma reserva. Dois `CompareExchange` independentes bastam?

### Depois da tentativa

Se o compromisso se refere a qualquer vaga disponível ao preço atual, talvez a nova disponibilidade seja aceitável. Se o comprador confirmou um preço, sessão ou condição anterior, o valor numérico igual pode esconder mudança de significado. Compare também a identidade ou a versão do objeto de oferta. Esse retorno aparente ao estado inicial é conhecido como problema ABA.

Dois sucessos independentes podem deixar uma reserva parcial quando a segunda fileira se esgotar. Uma saída é reunir as duas posições sob a mesma autoridade e proteger a decisão conjunta. Se a solução precisar tomar duas travas distintas, a próxima pergunta é em que ordem adquiri-las.

[Voltar ao sumário](Sum%C3%A1rio.md)
