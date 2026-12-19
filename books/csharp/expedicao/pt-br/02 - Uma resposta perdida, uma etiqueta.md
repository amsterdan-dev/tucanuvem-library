# 2. Uma resposta perdida, uma etiqueta

Caio localiza dois horários. Às 10h03min12s a transportadora registrou uma etiqueta. Às 10h03min13s o balcão informou que a confirmação não chegou.

**Em qual lado do registro você colocaria a falha?** Se a chamada cair antes da emissão, há zero etiquetas. Se cair depois, há uma. Para o balcão as duas situações podem parecer idênticas.

## Controle o instante da perda

Retome a bancada com `./m up` se precisar. Mantenha a implementação do capítulo 1 e acrescente os três casos abaixo antes de corrigi-la.

Numere uma folha de papel e dobre-a ao meio. Na parte da transportadora, anote a etiqueta que acaba de ser criada. Na metade de Bia, não escreva nada. Essa é a nossa perda de resposta. A transportadora sabe o número e Bia ainda não. O que precisa atravessar a segunda tentativa para que ambas possam reconhecer o mesmo envio?

![A transportadora guarda a etiqueta. A primeira resposta se perde. O balcão tenta de novo com a mesma remessa e recebe a etiqueta guardada.](imagens/perda.png)

**Arquivo `tests/Checks/RetryTests.cs`**

```csharp
using Shipping;
using Xunit;

public class RetryTests
{
    private sealed class LostReply(Depot depot) : ICarrier
    {
        public int Attempts { get; private set; }
        public Label? FirstConfirmation { get; private set; }

        public Label Issue(Guid key, Parcel parcel)
        {
            Attempts++;
            var confirmed = depot.Issue(key, parcel);
            if (Attempts == 1)
            {
                FirstConfirmation = confirmed;
                throw new TimeoutException();
            }
            return confirmed;
        }
    }

    [Fact]
    public void UmaRespostaPerdidaNaoDuplicaAEtiqueta()
    {
        var depot = new Depot();
        var carrier = new LostReply(depot);
        var desk = new Desk(carrier);
        var parcel = new Parcel(Guid.NewGuid(), 500);

        var label = desk.Send(parcel);

        Assert.Equal(2, carrier.Attempts);
        Assert.Equal(parcel.Shipment, label.Shipment);
        Assert.Equal(1, depot.Count);
        var original = Assert.IsType<Label>(carrier.FirstConfirmation);
        Assert.Equal(parcel.Grams, original.Grams);
        Assert.True(original.Number > 0);
        Assert.Equal(original, label);
    }

    [Fact]
    public void RepetirAMesmaRemessaDevolveOComprovanteOriginal()
    {
        var depot = new Depot();
        var parcel = new Parcel(Guid.NewGuid(), 500);

        var first = new Desk(depot).Send(parcel);
        var other = new Desk(depot).Send(new Parcel(Guid.NewGuid(), parcel.Grams));
        var again = new Desk(depot).Send(parcel);

        Assert.NotEqual(first.Number, other.Number);
        Assert.Equal(first, again);
        Assert.Equal(2, depot.Count);
    }

    [Fact]
    public void PesoDiferenteComAMesmaChaveNaoSubstituiOOriginal()
    {
        var depot = new Depot();
        var desk = new Desk(depot);
        var parcel = new Parcel(Guid.NewGuid(), 500);
        var first = desk.Send(parcel);

        Assert.Throws<KeyConflict>(() => desk.Send(parcel with { Grams = 501 }));

        Assert.Equal(first, desk.Send(parcel));
        Assert.Equal(1, depot.Count);
    }
}
```

Leia `LostReply.Issue` com o dedo na linha que chama o depósito. Quando a exceção é lançada, o depósito já guardou a etiqueta. Não precisamos desligar uma placa de rede ou acertar um intervalo de milissegundos. Estamos escolhendo uma ordem precisa de acontecimentos. O teste de unidade ainda não dirá como o cliente HTTP de uma transportadora real informa esse problema.

O primeiro caso guarda a confirmação que só a transportadora viu. Depois de contar as tentativas e as etiquetas, compara os campos da confirmação com a resposta que chegou ao balcão. O depósito poderia ter uma etiqueta só e o balcão ainda assim imprimir o número errado.

O segundo caso intercala duas caixas de mesmo peso e cria outro atendente sobre a mesma transportadora. Os números das duas etiquetas devem ser diferentes. Quando voltamos à primeira caixa, queremos recuperar exatamente sua etiqueta. Uma chave guardada apenas em um campo de `Desk` não seria suficiente. O terceiro muda a intenção e depois confere se o registro original continua disponível.

## Faça o erro aparecer na linha certa

```bash
# Máquina
docker compose exec dev dotnet test --project tests/Checks --filter-class RetryTests --minimum-expected-tests 3
echo $?
```

`--filter-class` seleciona a classe do xUnit. O mínimo de três casos evita confundir um erro de seleção com uma aprovação. Espere três falhas e código diferente de zero. Localize `UmaRespostaPerdidaNaoDuplicaAEtiqueta`. Na nossa execução, a comparação de `depot.Count` mostrou o seguinte.

```text
Expected: 1
Actual:   2
```

Se houver erro de compilação ou nenhum teste descoberto, ainda não reproduzimos o incidente. E se uma conferência anterior falhou, o xUnit interrompeu aquele método antes de medir a contagem. Comece pela primeira divergência do caso que está investigando.

## Escolha uma identidade que atravesse duas chamadas

A transportadora cumpre a regra combinada. O balcão está pedindo uma chave nova a cada tentativa. Vamos usar o identificador de remessa que o cliente precisa conservar.

**Em `src/Shipping/Dispatch.cs`, substitua**

```csharp
    {
        Label Attempt() => carrier.Issue(Guid.NewGuid(), parcel);
        try
```

**Por**

```csharp
    {
        Label Attempt() => carrier.Issue(parcel.Shipment, parcel);
        try
```

O acordo deste laboratório é **uma etiqueta por remessa**, com peso imutável após a emissão. Uma remessa dividida em três volumes exigiria outra unidade de identificação. Um identificador de volume poderia compor a chave. Aumentar o número de tentativas não resolveria uma identidade mal escolhida.

```bash
# Máquina
./m test --filter-class RetryTests --minimum-expected-tests 3
./m test --minimum-expected-tests 4
```

Devem passar os três casos novos e, na segunda execução, também o primeiro. Inicie `./m run` em A e abra `./m shell` em B. Use a mesma remessa duas vezes.

```bash
# dev B
api=http://127.0.0.1:5097/etiquetas
data='{"shipment":"11111111-1111-4111-8111-111111111111","grams":500}'
curl -fsS "$api" --json "$data" | jq .number
curl -fsS "$api" --json "$data" | jq .number
curl -sS -o /dev/null -w '%{http_code}\n' "$api" --json "$(jq '.grams=501' <<<"$data")"
exit
```

Com o servidor novo, espere 1, 1 e 409. A última chamada muda o peso. `-o` descarta o corpo e `-w` imprime o status. Pare A. Ao reiniciar o processo o depósito esquece as chaves. Essa é a fronteira da nossa garantia por enquanto.

## O número que ninguém conferiu

Depois da correção, mude apenas o retorno dentro do `catch` para `return Attempt() with { Number = 0 };`. Sem executar, diga se a contagem do depósito muda. Agora rode a classe como no início da aula. Procure a primeira comparação que encontrou a diferença e restaure a linha.

**Resposta comentada.** O depósito tem uma etiqueta e a transportadora recebeu duas chamadas. O número foi perdido na volta ao balcão. `Assert.Equal(original, label)` detecta essa alteração porque `Label` é um registro e seus campos participam da igualdade. O número positivo observado no depósito impede que duas cópias igualmente inválidas passem por esse teste.

## Guarde a seleção por classe

Vamos selecionar classes com frequência. Para o atalho geral basta exigir ao menos um teste. Quando souber a quantidade exata que deveria ter encontrado, mantenha a opção explícita no comando livre.

**Em `m`, substitua**

```sh
    test) dev dotnet test --project tests/Checks "$@" ;;
    watch) fixed "$@"; dev dotnet watch --project src/Shipping run --no-launch-profile -- --urls http://0.0.0.0:5097 ;;
```

**Por**

```sh
    test) dev dotnet test --project tests/Checks "$@" ;;
    only)
        [ "$#" -eq 1 ] || { echo 'Informe uma classe de teste' >&2; exit 2; }
        dev dotnet test --project tests/Checks --filter-class "$1" --minimum-expected-tests 1 ;;
    watch) fixed "$@"; dev dotnet watch --project src/Shipping run --no-launch-profile -- --urls http://0.0.0.0:5097 ;;
```

**Em `m`, substitua**

```sh
  test [opções]       Executar a suíte em dev
  watch               Acompanhar alterações da API
```

**Por**

```sh
  test [opções]       Executar a suíte em dev
  only Classe         Executar uma classe e exigir pelo menos um teste
  watch               Acompanhar alterações da API
```

```bash
# Máquina
./m only RetryTests
./m only NaoExiste
echo $?
```

O último filtro deve falhar. Na versão usada aqui o executor encerrou com código 8. O ponto decisivo é que zero casos não vira uma aprovação.

## Exercício · Uma mudança que resolve metade do chamado

Dentro de `Send`, experimente criar `var key = Guid.NewGuid();` antes da função local e usar `carrier.Issue(key, parcel)`. Rode `./m only RetryTests`. Restaure o uso de `parcel.Shipment`.

**Resposta comentada.** A perda interna fica protegida. As duas tentativas do mesmo `Send` compartilham uma chave. O pedido manual seguinte entra em outro `Send` e ganha outra chave. A repetição externa e a recusa do peso alterado falham. Dois testes parecidos na leitura capturam defeitos diferentes.

**A seguir** · [O primeiro grama a mais](03%20-%20O%20primeiro%20grama%20a%20mais.md)
