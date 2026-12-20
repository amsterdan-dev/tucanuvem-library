# 17. Quem deve saber da saída

O guichê quer tocar uma campainha quando o caminhão sair. O programa que aponta a saída deveria esperar pelo som para responder ao funcionário?

Uma chamada direta é uma boa primeira escolha quando precisamos do resultado imediato do vizinho. Para uma reação que pode mudar de destinatário, podemos passar uma função que será chamada depois da gravação. Quem registra conhece o fato e a assinatura da reação. Quem monta o fluxo conhece os detalhes da campainha.

`Action<string>` recebe o código da carga. A função roda no mesmo processo, em sequência, antes do retorno. Ela é síncrona. Um erro nela pode fazer o chamador observar falha mesmo depois de a saída ter sido gravada. Isso serve para um aviso dispensável. Seria uma base frágil para a cobrança.

### Arquivo `aulas/17Aviso.cs`

```csharp
public sealed class Aviso() : Etapa(17, "1,0", "1,1")
{
    public static async Task<int> Concluir(Banco db, Movimento m, Action<string> avisar, bool sempre=false)
    {
        var codigo = await Portaria.Mover(db,m);
        if (sempre || (codigo == 204 && m.Destino == "saiu")) avisar(m.Carga);
        return codigo;
    }

    public override async Task<string> Medir(Mesa mesa, bool risco)
    {
        var db = mesa.Db;
        await Reenvio.Reservar(db,new Pedido(16,"A16","Mar"));
        await Portaria.Mover(db,new Movimento("A16",1,"patio"));
        var local = 0;
        Action<string> reagir = _ => local++;
        var a = await Concluir(db,new Movimento("A16",2,"saiu"), reagir);
        var antes = local;
        var b = await Concluir(db,new Movimento("A16",2,"saiu"), reagir,risco);
        Mesa.Exigir(a==204 && b==409,"transição");
        return $"{antes},{local-antes}";
    }
}
```

## Antes de conferir

A primeira saída toca uma vez. A segunda é rejeitada. Medimos quantos toques a repetição acrescentou. Forçar o aviso em qualquer resposta cria o segundo toque. Resta outro defeito possível mesmo com o if correto. A aplicação pode parar depois de confirmar a gravação e antes de chamar a função.

```bash
docker compose run --rm -T dev bash montar aula 17
docker compose run --rm -T dev bash montar erro 17
docker compose run --rm -T dev bash montar aula 17
```

```text
17 OK | 1,0 | alvo 1,0
17 DIVERGIU | 1,1 | alvo 1,0
17 OK | 1,0 | alvo 1,0
```

Com o atalho, rode `./m aula 17`, depois `./m erro 17` (saída 42) e novamente `./m aula 17`.

## Agora é com você

Coloque uma exceção na reação em um ensaio separado. Consultar o estado após capturá-la mostraria qual situação?

## Uma forma de conferir

Para fazer a experiência, substitua a reação por `_ => throw new InvalidOperationException("campainha")`. Dentro de `Medir`, declare `int a;` antes do `try`. Mova apenas a primeira chamada de `Concluir` para dentro do `try`, trocando `var a = await` por `a = await`. Assim o teste que usa `a` depois do bloco continua compilando. Capture a exceção esperada com `catch (InvalidOperationException e) when (e.Message == "campainha")` e, ali mesmo, leia `await db.Ler("select estado from agenda where carga='A16'")`. Imprima o resultado e relance a exceção com `throw`. Assim você consegue verificar a escrita antes da limpeza do ensaio. Esse erro extra não é a saída 42. Desfaça a experiência e rode novamente a aula.

A atualização já terminou em uma conexão independente. A carga continua como saiu. Repetir o movimento encontrará uma transição proibida. Para não depender de sobreviver a esse intervalo precisamos deixar uma obrigação durável junto do fato.

[Como evitar o efeito duplicado de uma mensagem](https://learn.microsoft.com/pt-br/dotnet/architecture/microservices/multi-container-microservice-net-applications/subscribe-events)

---

[A balança fala em segundos](16%20-%20A%20balan%C3%A7a%20fala%20em%20segundos.md) · [Sumário](Sum%C3%A1rio.md) · [O aviso que aguarda o próximo turno](18%20-%20O%20aviso%20que%20aguarda%20o%20pr%C3%B3ximo%20turno.md)
