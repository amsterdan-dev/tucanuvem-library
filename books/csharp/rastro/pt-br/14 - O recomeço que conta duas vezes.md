# 14. O recomeço que conta duas vezes

A soma das medições já estava em 45 quando a equipe salvou um ponto de retomada. O diário ainda começa na operação 1. Ler tudo outra vez parece prudente. Qual é o risco?

Reexecutar uma soma não é idempotente. O estado salvo precisa informar até onde ele já incorpora mudanças. Esse par de estado e posição é um checkpoint da aplicação. A posição diz onde começar a procurar trabalho novo. Perder um lado do par compromete a retomada.

A soma inicial já representa a operação 1. O teste normal começa com marca 1, ignora a primeira entrada e aplica a de número 2. Sem a marca certa, a recuperação usa o mesmo estado inicial e aplica as duas. O exemplo simula a leitura de um par salvo, sem persistir um checkpoint real.

### Arquivo `aulas/14Reinicio.cs`

```csharp
public sealed class Reinicio() : Etapa(14, "90", "135")
{
    public override Task<string> Medir(Mesa mesa, bool risco)
    {
        int soma=45,marca=risco?0:1;
        foreach(var (seq,x) in new[]{(1,45),(2,45)})
            if(seq>marca) { soma+=x;marca=seq; }
        return Task.FromResult(soma.ToString());
    }
}
```

## Faça a prova

A soma incorreta de 135 contém três contribuições, embora o diário tenha apenas duas. Compare com a recuperação desde zero na aula anterior. Guardar uma marca avançada com um estado antigo criaria o defeito simétrico. A soma ficaria pequena.

```bash
docker compose run --rm -T dev bash montar aula 14
docker compose run --rm -T dev bash montar erro 14
docker compose run --rm -T dev bash montar aula 14
```

```text
14 OK | 90 | alvo 90
14 DIVERGIU | 135 | alvo 90
14 OK | 90 | alvo 90
```

Com o atalho, rode `./m aula 14`, depois `./m erro 14` (saída 42) e novamente `./m aula 14`.

## Agora é com você

Se a aplicação gravar a soma no banco e a marca em um arquivo cinco segundos depois, o que precisa de teste?

## Uma forma de conferir

Interrompa entre as duas gravações. Ao voltar, identifique se a contribuição aparece duas vezes. Uma transação compartilhada para o efeito e a posição evita a janela. Outra saída é tornar o efeito idempotente por identidade do evento. Uma marca única ainda pressupõe uma ordem sem lacunas.

[Quando vale a pena guardar fatos para reconstruir o estado](https://learn.microsoft.com/pt-br/azure/architecture/patterns/event-sourcing) · [A ordem de escrita do WAL](https://www.postgresql.org/docs/18/wal-intro.html)

---

[O arquivo termina no meio de um número](13%20-%20O%20arquivo%20termina%20no%20meio%20de%20um%20n%C3%BAmero.md) · [Sumário](Sum%C3%A1rio.md) · [O contador que perde um caminhão](15%20-%20O%20contador%20que%20perde%20um%20caminh%C3%A3o.md)
