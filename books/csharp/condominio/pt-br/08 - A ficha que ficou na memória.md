# 8. A ficha que ficou na memória

A busca pela ficha 7 demora. Lia costuma abri-la cinco vezes durante o atendimento. Um colega decide guardar a resposta da primeira consulta durante dois minutos. Na Ipê, a mudança parece ótima. Na Maré, o primeiro acesso passa a ser rápido demais. Como poderia vir uma resposta pronta para uma pergunta que ninguém ali havia feito?

## Descubra qual pergunta ficou guardada

Uma resposta guardada para reutilização é uma entrada de cache. A chave descreve as circunstâncias em que ela continua servindo. Rabisque as três primeiras consultas numa folha e cubra a primeira coluna.

| Empresa | Número | Versão dos dados | Conteúdo esperado |
| --- | ---: | ---: | --- |
| Ipê | 7 | 1 | Pintura |
| Maré | 7 | 1 | Revisão |
| Ipê | 7 | 2 | Entregue |

Sem a primeira coluna, as duas primeiras perguntas são idênticas. Sem a terceira, a primeira e a última se confundem. Uma falha expõe uma ficha alheia. A outra deixa o cliente com informação vencida. Reduzir o tempo de validade para um segundo diminui a duração de ambas. Basta uma chamada no instante errado para o problema reaparecer.

## Force um acerto enganoso

Em `aulas/08.cs` passe a ficha que a fonte forneceria caso precisássemos consultá-la. Isso permite mudar a resposta da fonte sem mudar a chave. O delegado de `GetOrCreate` só fornece o conteúdo quando a busca precisa preencher a entrada. No serviço real, a leitura cara ficaria dentro dele.

```csharp
using Microsoft.Extensions.Caching.Memory;

static partial class Condominio
{
    record Chave(string Empresa, int Numero, int Versao);

    static Ficha Ler(IMemoryCache cache, Ficha origem, int versao, bool misturar = false)
    {
        var chave = new Chave(misturar ? "*" : origem.Empresa, origem.Numero, versao);
        return cache.GetOrCreate(chave, item =>
        {
            item.AbsoluteExpirationRelativeToNow = TimeSpan.FromMinutes(2);
            return origem;
        })!;
    }

    public static Task Aula08(bool erro, string[] args)
    {
        using var memoria = new MemoryCache(new MemoryCacheOptions());
        var a = Ler(memoria, Iniciais[0], 1, erro);
        var b = Ler(memoria, Iniciais[1], 1, erro);
        var nova = a with { Servico = "Entregue" };
        var antiga = Ler(memoria, nova, 1, erro);
        var atual = Ler(memoria, nova, 2, erro);
        Console.WriteLine($"Maré={b.Servico} antiga={antiga.Servico} atual={atual.Servico}");
        if (erro && (a != Iniciais[0] || b != a || antiga != a || atual != nova))
            throw new Exception("controle do cache");
        Exigir(a == Iniciais[0] && b == Iniciais[1] && antiga == a && atual == nova,
               "resposta cruzada");
        return Task.CompletedTask;
    }
}
```

```bash
docker compose run --rm -T dev bash montar 08 aula
docker compose run --rm -T dev bash montar 08 erro

./m aula 08
./m erro 08
docker compose run --rm -T dev bash validar 08
```

Primeiro aqueça com Ipê. A leitura de Maré deve trazer Revisão. Na contraprova, substituímos a empresa por um valor comum. O resultado incorreto vem de uma leitura bem-sucedida na memória. Uma investigação limitada ao SQL pode até concluir que Rui nem consultou o sistema.

Veja agora `antiga=Pintura atual=Entregue`. Mesmo entregando ao método uma origem nova, o cache aceita a resposta antiga para a mesma versão. O argumento `versao` representa uma revisão que alguém precisa manter. Em uma restauração, repetir o número antigo pode trazer de volta entradas da história errada. Uma alternativa é avançar uma geração da empresa a cada troca e incluir a geração na chave. Publique a revisão junto com a alteração, planeje o que fazer se a geração estiver indisponível e limite a retenção das entradas antigas.

## Decida o que se pode compartilhar

O [cache em memória do ASP.NET Core](https://learn.microsoft.com/en-us/aspnet/core/performance/caching/memory?view=aspnetcore-10.0) reside no processo. Cada réplica pode observar uma versão diferente. Este exemplo pressupõe chamadas sucessivas e chaves controladas. Leituras concorrentes podem iniciar mais de um preenchimento. Uma fonte cara pode exigir coordenação por chave e um limite de tamanho.

Em um relatório, só a gerência vê a margem de lucro. A chave da oficina identifica a versão permitida para a recepção? Autorize antes de ler. Uma solução é guardar os dados comuns internamente e montar o resultado autorizado por pessoa. Outra é separar as representações pela política aplicável. Se a permissão for revogada no minuto seguinte, uma resposta pronta jamais deve substituir a decisão de acesso.

---

[O custo de um banco por empresa](07%20-%20O%20custo%20de%20um%20banco%20por%20empresa.md) · [Sumário](Sum%C3%A1rio.md) · [Os dois anexos chamados recibo](09%20-%20Os%20dois%20anexos%20chamados%20recibo.md)
