# 4. Quando o mesmo número muda de sentido

A equipe comercial pediu para acompanhar vendas em andamento. A solução mais rápida parece tirar um filtro. O campo continua inteiro, o nome não muda e o programa em Go abre normalmente. Por que o caixa acaba de ganhar três reais que ainda não recebeu?

## Escolha um exemplo que separa as duas regras

Retome os quatro papéis. Se todos estivessem confirmados, somar vendas confirmadas e somar todas as vendas produziria o mesmo resultado. Um conjunto de testes com cem dias assim continuaria incapaz de distinguir as duas definições. Precisamos de uma única pendência de valor diferente de zero.

| Regra | Cálculo em centavos | Resultado |
| --- | --- | ---: |
| Antiga | 500 + 210 + 80 | 790 |
| Proposta | 500 + 300 + 210 + 80 | 1.090 |

Chame de compatibilidade estrutural a preservação da forma que o cliente sabe ler. A compatibilidade semântica preserva o que o cliente pode concluir depois da leitura. O domínio fornece um critério simples. Pôr um papel pendente na mesa não deve alterar o total confirmado.

## Construa uma prova independente

Em `aulas/04.cs` separe três observações. Primeiro, o objeto contém uma identificação esperada e um valor inteiro admissível? Depois, o consumidor distribuído consegue terminar? Por último, a decisão que sairá do caixa coincide com o recibo em papel?

```csharp
static partial class Conector
{
    public static async Task Aula04(bool erro, string[] args)
    {
        await using var app = Servidor();
        VersaoUm(app, misturar: erro);
        using var http = await Cliente(app);
        var dados = await http.GetFromJsonAsync<JsonElement>("/v1/relatorios/7");
        int valor = dados.GetProperty("totalCentavos").GetInt32();
        if (valor < 0 || dados.GetProperty("id").GetInt32() != 7) throw new Exception("forma");
        var caixa = await Executar("caixa", app.Urls.Single());
        if (caixa.Codigo != 0) throw new Exception("contrato ilegível");
        Console.WriteLine($"estrutura aceita · cliente={caixa.Saida}");
        Exigir(caixa.Saida == "BRL 790" && valor == 500 + 210 + 80, "incluiu pendências");
    }
}
```

A expressão `500 + 210 + 80` parece repetir conhecimento. Essa repetição é deliberada. Se o teste chamasse a mesma função que seleciona as vendas no servidor, um defeito compartilhado apareceria nas duas pontas da igualdade. O papel fornece um resultado de referência pequeno, verificável sem ler o código. Um teste que compara duas implementações deve dizer qual decisão independente sustenta cada lado.

```bash
docker compose run --rm -T dev bash montar 04 aula
docker compose run --rm -T dev bash montar 04 erro

./m aula 04
./m erro 04
docker compose run --rm -T dev bash validar 04
```

Na execução defeituosa aparece `estrutura aceita · cliente=BRL 1090`. O leitor gerado aceitou o tipo e os nomes. Nossa conferência manual é que recusa o resultado. A inspeção de propriedades aqui é focal. Ela não valida todas as palavras-chave de um esquema OpenAPI.

## Responda ao pedido comercial

Se houver demanda para ver os dois números, mantenha o significado do antigo e proponha outra medida com nome e descrição próprios, por exemplo `pendenteCentavos`. Onde publicar essa medida? Lembre o teste com `loja` da oficina anterior. O cliente instalado rejeita até um campo adicional. Mantenha o corpo da v1 intacto e ofereça a medida em outra representação, com documento próprio e adesão explícita. Escreva testes para a passagem de uma venda de pendente para confirmada. O que deve aumentar? O que deve cair? É válido somar os dois números se houver parcelas estornadas?

A [orientação de desenho de APIs](https://learn.microsoft.com/en-us/azure/architecture/best-practices/api-design) ajuda a discutir quando preservar uma representação e quando versionar. No nosso exemplo, mudar o significado sem aviso custaria à loja uma conciliação incorreta. Manter dois campos custa explicar a relação entre eles, inclusive as regras de estorno que ainda não modelamos.

## Um prazo também é um contrato

Uma entrega continua prometida em cinco dias. Ontem eram cinco dias úteis. A partir de hoje contam os domingos. Qual data você escolheria para um teste?

**Resposta comentada.** Escolha uma data cuja janela atravesse o fim de semana e congele o calendário aplicável. Compare o dia de chegada que o parceiro comunica ao cliente. Se o teste só exigir um inteiro positivo, ele aceitará os dois calendários. A próxima diferença invisível também envolve tempo. Duas vendas podem acontecer no mesmo minuto.

---

[A loja que não pode atualizar](03%20-%20A%20loja%20que%20n%C3%A3o%20pode%20atualizar.md) · [Sumário](Sum%C3%A1rio.md) · [Duas vendas no mesmo instante](05%20-%20Dois%20fechamentos%20no%20mesmo%20instante.md)
