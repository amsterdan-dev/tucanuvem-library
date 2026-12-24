# 3. A permissão que vale só em uma loja

Lia levou a bicicleta até o balcão da Maré e conferiu a revisão. Quem deve registrar a entrega? Na Ipê, Lia toma essa decisão sozinha. Na Maré, ela ajuda a localizar as fichas e encaminha qualquer mudança a Rui. A tela pode ter a mesma aparência nas duas lojas. A responsabilidade muda.

Escreva duas perguntas em linhas separadas. “Lia gerencia alguma loja?” e “Lia gerencia a loja da ficha que quer alterar?” Responda às duas com a ficha da Maré em mãos. Você acaba de construir o caso que distingue duas implementações quase idênticas.

## Uma palavra que custa uma entrega

A primeira pergunta tem resposta afirmativa. Um programa que guarda o papel `Gerente` junto ao nome da pessoa tem dificuldade de expressar a segunda. No capítulo anterior guardamos três coisas juntas em `Vinculo`. A posição da permissão nessa estrutura importa tanto quanto o seu valor.

| Pessoa | Loja escolhida | Pode consultar | Pode entregar |
| --- | --- | --- | --- |
| Lia | Ipê | Sim | Sim |
| Lia | Maré | Sim | Não |
| Rui | Ipê | Não | Não |
| Rui | Maré | Sim | Sim |

Faça o cálculo à mão. Primeiro procure uma linha para a combinação exata de pessoa e empresa. A ausência de vínculo encerra a operação. Se a linha existe, leia a última coluna dela. Ao procurar o nome novamente em toda a tabela, você descarta justamente a escolha da loja.

## Faça a chamada que o botão escondido impediria

Em `aulas/03.cs` adicione uma rota de escrita. Para manter a atenção na permissão, a única representação de destino que o exemplo aceita é a ficha entregue. Uma chamada repetida volta a escrever o mesmo estado. Usamos um dicionário em memória com requisições sucessivas, sem prometer segurança para alterações concorrentes.

```csharp
static partial class Condominio
{
    static bool PodeEditar(Vinculo v, bool global = false) =>
        global ? Equipe.Any(x => x.Pessoa == v.Pessoa && x.Gerente) : v.Gerente;

    public static async Task Aula03(bool erro, string[] args)
    {
        await using var app = Servidor();
        Identificar(app);
        var dados = Iniciais.ToDictionary(f => (f.Empresa, f.Numero));
        app.MapPut("/lojas/{loja}/fichas/7", (HttpContext ctx, string loja) =>
        {
            var v = Resolver(ctx, loja);
            if (v is null || !PodeEditar(v, erro)) return Results.StatusCode(403);
            dados[(loja, 7)] = new(loja, 7, "Entregue");
            return Results.NoContent();
        });
        using var http = await Cliente(app);
        using var a = await Chamar(http, "lia", "ipe", "ipe", HttpMethod.Put);
        using var b = await Chamar(http, "lia", "mare", "mare", HttpMethod.Put);
        Console.WriteLine($"Ipê={(int)a.StatusCode} Maré={(int)b.StatusCode}");
        if (erro && ((int)a.StatusCode != 204 || (int)b.StatusCode != 204 ||
                     dados[("ipe", 7)] != (Iniciais[0] with { Servico = "Entregue" }) ||
                     dados[("mare", 7)] != (Iniciais[1] with { Servico = "Entregue" })))
            throw new Exception("controle do vínculo");
        Exigir((int)a.StatusCode == 204 && (int)b.StatusCode == 403 &&
               dados[("ipe", 7)].Servico == "Entregue" && dados[("mare", 7)] == Iniciais[1],
               "permissão emprestada");
        using var rui = await Chamar(http, "rui", "mare", "mare", HttpMethod.Put);
        Console.WriteLine($"Rui na Maré={(int)rui.StatusCode}");
        Exigir((int)rui.StatusCode == 204 && dados[("mare", 7)] == (Iniciais[1] with { Servico = "Entregue" }),
               "gerente da Maré");
    }
}
```

Repare onde `PodeEditar` entra. A primeira expressão de `||` interrompe o teste quando o vínculo é nulo. A segunda recebe exatamente o vínculo que o servidor acabou de resolver. Essa é a ideia de [autorizar com base no recurso](https://learn.microsoft.com/en-us/aspnet/core/security/authorization/resource-based?view=aspnetcore-10.0). Quando a regra se repete em vários endpoints, uma política e um manipulador do ASP.NET Core podem receber esse objeto. Deixar cada tela reconstruir a pergunta cria versões diferentes da mesma regra.

```bash
docker compose run --rm -T dev bash montar 03 aula
docker compose run --rm -T dev bash montar 03 erro

./m aula 03
./m erro 03
docker compose run --rm -T dev bash validar 03
```

`204` indica que a alteração terminou sem corpo de resposta. `403` preserva a ficha da Maré. Na contraprova `Any` encontra a gerência da Ipê para as duas escritas. São dois `204`. Observe também a comparação do registro inteiro no fim. Uma implementação que alterasse a ficha e só depois respondesse `403` passaria por uma verificação limitada ao código HTTP.

## Faça a prova inversa

A segunda chamada continua sendo de Lia. Precisamos ver o 403 e a ficha da Maré intacta antes que outra atualização possa esconder uma gravação errada. Na execução correta, localize a terceira chamada, de Rui. Procure `Rui na Maré=204` e confira a condição que exige `Entregue` na mesma ficha. Se vier 403, procure uma negação incondicional. Na variação defeituosa a prova termina antes de chamar Rui. Para cada regra que protege uma escrita, escolha também alguém que deva conseguir terminar o serviço.

Uma médica assina altas na unidade Norte e só consulta exames na unidade Sul. Uma alta requer conhecer ainda a internação e o plantão. Onde colocar o plantão? Leve a internação, a unidade resolvida e o horário à decisão no servidor. Acrescentar outro papel global voltaria ao primeiro erro.

---

[O endereço e a chave da porta](02%20-%20O%20endere%C3%A7o%20e%20a%20chave%20da%20porta.md) · [Sumário](Sum%C3%A1rio.md) · [Uma tabela para duas empresas](04%20-%20Uma%20tabela%20para%20duas%20empresas.md)
