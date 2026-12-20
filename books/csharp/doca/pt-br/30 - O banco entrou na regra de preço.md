# 30. O banco entrou na regra de preço

Na revisão de uma mudança, alguém sugere entregar a conexão do banco diretamente à regra de preço. A função continua devolvendo o mesmo valor. Um teste de cobrança perceberia?

Uma propriedade arquitetural pode ser observada na estrutura do código. Vamos tornar verificável uma proibição pequena. Nenhum construtor público das classes selecionadas como núcleo pode receber o tipo concreto `Banco`. A medida deve poder cair com uma mudança que não altere a resposta de negócio.

A reflexão lê os tipos carregados. Para cada classe, examinamos os construtores e seus parâmetros. Incluímos como testemunha a agenda em memória. Colocar `AgendaSql` dentro do conjunto representa classificar infraestrutura como núcleo. Ela depende legitimamente do banco, e o teste detecta a fronteira incorreta.

### Arquivo `aulas/30Dependencias.cs`

```csharp
public sealed class Dependencias() : Etapa(30, "0", "1")
{
    public override Task<string> Medir(Mesa mesa, bool risco)
    {
        Type[] nucleo = [typeof(Programar), typeof(Fluxo),typeof(BlocoIniciado),
            risco ? typeof(AgendaSql) : typeof(AgendaMemoria)];
        var presos = nucleo.Where(t => t.GetConstructors()
            .Any(c => c.GetParameters().Any(p => p.ParameterType == typeof(Banco)))).ToArray();
        foreach (var tipo in presos) Console.WriteLine($"depende de Banco: {tipo.Name}");
        return Task.FromResult(presos.Length.ToString());
    }
}
```

## Faça a prova

A saída zero vale para a seleção positiva. No ensaio de falha procure o nome do tipo além do número 1. Uma classe que abrisse uma conexão dentro de um método escaparia. Uma propriedade privada ou parâmetro genérico também escaparia. A regra mede uma forma específica de acoplamento.

```bash
docker compose run --rm -T dev bash montar aula 30
docker compose run --rm -T dev bash montar erro 30
docker compose run --rm -T dev bash montar aula 30
```

```text
30 OK | 0 | alvo 0
30 DIVERGIU | 1 | alvo 0
30 OK | 0 | alvo 0
```

Com o atalho, rode `./m aula 30`, depois `./m erro 30` (saída 42) e novamente `./m aula 30`.

## Agora é com você

O que mudaria se três equipes passassem a trabalhar no mesmo núcleo e a revisão manual ficasse cara?

## Uma forma de conferir

Colocaria contratos e regras em uma biblioteca sem referência ao adaptador. O projeto de infraestrutura dependeria dela. A composição faria as ligações. A compilação rejeitaria parte dos usos indevidos, e um teste de referências impediria reintroduzir dependências proibidas. Compare o custo de projetos adicionais com a frequência real das mudanças.

[Como a Microsoft separa núcleo e infraestrutura](https://learn.microsoft.com/pt-br/dotnet/architecture/modern-web-apps-azure/common-web-application-architectures) · [O que preservar num registro de decisão](https://learn.microsoft.com/pt-br/azure/well-architected/architect-role/architecture-decision-record)

---

[Fechar as entradas antigas](29%20-%20Fechar%20as%20entradas%20antigas.md) · [Sumário](Sum%C3%A1rio.md) · [Costurar duas pontas de uma investigação](31%20-%20Costurar%20duas%20pontas%20de%20uma%20investiga%C3%A7%C3%A3o.md)
