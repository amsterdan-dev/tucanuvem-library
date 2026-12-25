# 35. Deixar ligado, restringir ou remover?

Imagine que a regra encontrou três resmas em um instante. Clara percebe o erro em vinte segundos. Corrige em dez e relê toda a compra em trinta. A mesma tarefa manual demoraria quarenta. Quem ganhou? A unidade de medida é o atendimento correto, incluindo revisão.

## Uma chave reversível na aplicação

Separe digitação, referência por regras e opção assistida. Mantenha cálculo e autorização iguais nas três. Desligar o botão visual ainda deixaria um cliente chamar a API. Confira o modo também na entrada da cota.

**Arquivo `src/Resma.Web/Operacao/Modo.cs`**

```csharp
public record Modo(string Nome)
{
    public bool Assistido => Nome == "assistido";
    public bool Regras => Nome is "regras" or "assistido";
}
```

**Em `src/Resma.Web/Program.cs`, substitua**

```csharp
builder.Services.AddSingleton<Cota>();
```

**Por**

```csharp
var modo = new Modo(builder.Configuration["RESMA_MODO"] ??
    (builder.Environment.IsDevelopment() ? "assistido" : "manual"));
if (modo.Nome is not ("manual" or "regras" or "assistido"))
    throw new InvalidOperationException("Modo desconhecido.");
builder.Services.AddSingleton(modo);
builder.Services.AddSingleton<Cota>();
```

**Em `src/Resma.Web/Operacao/Cota.cs`, substitua**

```csharp
public class Cota
```

**Por**

```csharp
public class Cota(Modo modo)
```

**Em `src/Resma.Web/Operacao/Cota.cs`, substitua**

```csharp
        var local = empresas.GetOrAdd(empresa, _ => new(1, 1));
```

**Por**

```csharp
        if (!modo.Assistido) return Medidas.Recusar(modo.Regras ? "regras" : "manual", Results.StatusCode(503));
        var local = empresas.GetOrAdd(empresa, _ => new(1, 1));
```

**Em `tests/Resma.Tests/Fila.cs`, substitua**

```csharp
        var c = new Cota();
```

**Por**

```csharp
        var c = new Cota(new("assistido"));
```

A ajuda fica na vista parcial que construímos no capítulo 30. Substitua as duas escolhas fixas pela decisão da aplicação. Só a leitura por regras fica disponível no modo intermediário. Em manual, continuam a conversa, os produtos, o prazo calculado, o histórico e a revisão.

**Em `src/Resma.Web/Pages/_Apoio.cshtml`, substitua**

```cshtml
@{ var assistido = true; var regras = true; }
```

**Por**

```cshtml
@inject Modo ModoAtual
@{ var assistido = ModoAtual.Assistido; var regras = ModoAtual.Regras; }
```

No capítulo 33, `./m observar` configurou a exportação. Já `./m modo` escolhe a experiência sem iniciar a coleta. Para observar uma recusa, precisamos passar as duas variáveis à mesma execução do serviço web.

**Em `m`, substitua**

```bash
    dc run --rm --service-ports -e OTEL_EXPORTER_OTLP_ENDPOINT=http://coletor:4317 web ;;
```

**Por**

```bash
    dc run --rm --service-ports -e RESMA_MODO="${1:-assistido}" \
      -e OTEL_EXPORTER_OTLP_ENDPOINT=http://coletor:4317 web ;;
```

Pare o servidor, deixe o banco ativo e use `docker compose run --rm --service-ports -e RESMA_MODO=manual web`. Confirme a ausência de sugestões. Como Clara, crie ou escolha uma ficha salva e ainda aberta. Se a 7 já foi aprovada, use **Novo orçamento**, digite uma mensagem, salve e anote o número. Na aba Console do navegador da própria mesa, troque 7 pelo número salvo. O script da página agora é um módulo e mantém `api` fora do escopo global. Faça uma requisição de diagnóstico sem imprimir o token.

```javascript
await (async () => {
  const {token} = await (await fetch("/sessao")).json()
  const r = await fetch("/orcamentos/7/sugestoes", {method:"POST", headers:{"X-CSRF":token}})
  return r.status
})()
```

Espere 503 e confira que a edição continua operante. No modo `regras` a rota de IA também devolve 503, mas a primeira leitura textual fica disponível na página. O contador registra o nome do modo que bloqueou o acesso. Para conferir, pare o serviço web de primeiro plano, inicie `./m observar manual`, entre como Clara e repita a requisição acima. Em outro terminal na mesma pasta repita o `export` do capítulo 1 e use `docker compose --profile observar logs -f coletor`. Aguarde a exportação de `resma.recusas` e confira `motivo` igual a `manual`. Pare a primeira execução com Ctrl+C e repita com `./m observar regras`. O motivo deve mudar para `regras`, mantendo 503. O comando sem argumento continua iniciando o modo assistido. A ficha ausente dá 404. A já aprovada retorna 412 antes de consultar a cota. Em ambos os casos retome com uma ficha aberta e salva da própria empresa.

**Em `m`, substitua**

```bash
  preparar) dc build dev ;;
```

**Por**

```bash
  preparar) dc build dev ;;
  modo) dc run --rm --service-ports -e RESMA_MODO="$1" web ;;
```

## Um piloto pequeno e honesto

Prepare três conjuntos de dificuldade parecida. Cada um precisa de pedido simples, correção histórica e conteúdo de embalagem. Faça três passagens com `./m modo manual`, `./m modo regras` e `./m modo assistido`. Pare cada uma antes da próxima. Mude a ordem para o próximo participante. Repetir a mesma frase na mesma ordem favorece a última condição pela memória.

| Passagem | Primeiro conjunto | Segundo conjunto | Terceiro conjunto |
| --- | --- | --- | --- |
| Clara | Manual | Regras | Assistido |
| Davi | Assistido | Manual | Regras |
| Próximo vendedor | Regras | Assistido | Manual |

Cronometre da abertura à primeira proposta correta, anote tentativas, campos corrigidos, erros remanescentes e recusas. Se não houve proposta correta, marque a falha em vez de eliminá-la da amostra. Os nomes acima ilustram a escala. Não realizamos um piloto humano nesta edição.

**Escolha antes de ver o resultado.** O que faria se a mediana melhorasse, mas uma caixa errada sobrevivesse até a aprovação? Para esta distribuidora isso bloqueia o uso automático. Na entrega vamos começar em modo manual. A aplicação tem um caminho para ativar a ajuda e outro para retirá-la sem migrar dados. Só recomende ampliar o uso quando conseguir mostrar um ganho na tarefa inteira.

[Sumário](Sum%C3%A1rio.md) · [A imagem que sai da máquina de desenvolvimento](36%20-%20A%20imagem%20que%20sai%20da%20m%C3%A1quina%20de%20desenvolvimento.md)
