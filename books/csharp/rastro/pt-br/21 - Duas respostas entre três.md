# 21. Duas respostas entre três

Três unidades mantêm cópias. Duas já registraram a versão 2, uma ainda tem a 1. Se o plantonista puder esperar duas respostas, o que consegue garantir?

Um quórum é uma quantidade de participantes exigida por uma decisão. Com três membros fixos, escrever em dois e ler dois obriga os conjuntos a se cruzarem. Dois grupos disjuntos desse tamanho precisariam de quatro membros. A interseção é uma propriedade de conjuntos. Para transformá-la numa leitura correta precisamos de outras garantias do protocolo.

Representamos os servidores pelas posições de um vetor. A e B têm a versão 2 e C tem a 1. Ler C e A e escolher a versão mais alta dá 2. Consideramos uma única atualização já concluída, versões comparáveis e respostas verdadeiras de participantes distintos. A própria leitura não conserta C.

### Arquivo `aulas/21Quorum.cs`

```csharp
public sealed class Quorum() : Etapa(21, "2", "1")
{
    public override Task<string> Medir(Mesa mesa, bool risco)
    {
        int[] versoes=[2,2,1];
        int[] ler=risco?[2]:[2,0];
        var maxima=ler.Max(i => versoes[i]);
        return Task.FromResult(maxima.ToString());
    }
}
```

## O instante da escolha

Imagine que a estrada esteja sem comunicação com o porto. Um lado aceita uma correção e o outro continua respondendo com a versão antiga. Se o contrato exige leitura de uma atualização já confirmada em qualquer unidade, a resposta antiga viola o acordo. Se a unidade isolada recusa a leitura para preservar esse acordo, perde disponibilidade para o cliente daquele lado. Declare o que cada operação promete durante a interrupção. Para a posição informativa podemos mostrar a última evidência com hora. Para conceder autoridade exclusiva a um coordenador precisamos de uma decisão mais restritiva.

## Antes de conferir

A leitura só em C consegue responder rápido e devolve a versão antiga. A regra geral de interseção para uma composição fixa é que a quantidade de confirmações de escrita somada à quantidade de leitores seja maior que o total. Ela não resolve sozinha atualizações concorrentes, escritas incompletas ou mudanças de membros.

```bash
docker compose run --rm -T dev bash montar aula 21
docker compose run --rm -T dev bash montar erro 21
docker compose run --rm -T dev bash montar aula 21
```

```text
21 OK | 2 | alvo 2
21 DIVERGIU | 1 | alvo 2
21 OK | 2 | alvo 2
```

Com o atalho, rode `./m aula 21`, depois `./m erro 21` (saída 42) e novamente `./m aula 21`.

## Agora é com você

Repita a conta com cinco máquinas e três confirmações de gravação. Duas respostas são suficientes?

## Uma forma de conferir

Duas podem vir exatamente das duas máquinas que ficaram para trás. Exija ao menos três para ter interseção com aquele conjunto de escrita. Se a ligação dividir as máquinas em grupos de dois e três, apenas um lado consegue reunir três. Decida o que o outro lado pode mostrar com uma indicação explícita de atraso.

[Como o protocolo Raft trata mandatos, eleições e segurança](https://raft.github.io/raft.pdf) · [O que o PostgreSQL envia a uma réplica](https://www.postgresql.org/docs/18/warm-standby.html)

---

[A cópia que ainda vê o pátio](20%20-%20A%20c%C3%B3pia%20que%20ainda%20v%C3%AA%20o%20p%C3%A1tio.md) · [Sumário](Sum%C3%A1rio.md) · [Dois candidatos ao mesmo plantão](22%20-%20Dois%20candidatos%20ao%20mesmo%20plant%C3%A3o.md)
