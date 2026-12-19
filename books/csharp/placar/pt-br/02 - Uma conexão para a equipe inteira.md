# 2. Uma conexão para a equipe inteira

No sábado Caju disputa a prova da areia. No domingo joga na grama. O site de domingo mostra 18 pontos antes de começar, exatamente a pontuação do sábado. O que as duas telas têm em comum além da equipe?

Uma resposta guardada pede um endereço. Se usarmos apenas `equipe:caju`, as duas provas mandam a mesma pergunta ao Redis. Comece com papel e caneta. Circule tudo que muda a resposta. Aqui são a modalidade e a equipe. Em um campeonato anual, também seria a edição.

## Converse com o servidor

```bash
docker compose exec -T redis sh -c 'REDISCLI_AUTH="$(cat /chave/local)" redis-cli PING'
./m redis PING
```

O shell dentro do serviço lê a senha no volume de treino e a coloca no ambiente do cliente só para o comando. `PONG` confirma uma conversa. No atalho `consulta` ocupa a posição de nome do shell para que os argumentos de `"$@"` comecem pelo comando Redis. Evite exibir o conteúdo de `/chave/local`. Se o aplicativo não conseguir abri-lo, confira o proprietário e o modo definidos pelo Compose. Nesta imagem o usuário `app` tem identificador 1654.

## Dois acessos à mesma conexão lógica

O [cliente StackExchange.Redis](https://stackexchange.github.io/StackExchange.Redis/Basics) oferece um objeto que administra as conexões e distribui operações entre elas. Chamamos isso de multiplexação. `GetDatabase` fornece uma interface leve para enviar comandos. Pedir outra interface ao mesmo objeto não cria um ambiente privado para cada atendimento.

Em `aulas/02.cs` faça uma escrita por cada interface e leia pela outra. A configuração da bancada usa uma tentativa inicial sem repetição adicional e um prazo curto para evidenciar falhas. Em uma API, mantenha o multiplexador durante a vida da aplicação, administrando a recuperação de uma conexão. A cada aula o processo termina, por isso a conexão acompanha o exercício.

```csharp
using StackExchange.Redis;

static partial class Placar
{
    static async Task<ConnectionMultiplexer> Conexao(string host = "redis", int porta = 6379)
    {
        var cfg = new ConfigurationOptions
        {
            EndPoints = { { host, porta } }, ConnectRetry = 0, ConnectTimeout = 3000,
            Password = (await File.ReadAllTextAsync("/chave/local")).Trim(),
            AbortOnConnectFail = true
        };
        return await ConnectionMultiplexer.ConnectAsync(cfg);
    }

    public static async Task Aula02(bool erro, string[] args)
    {
        using var rede = await Conexao();
        var a = rede.GetDatabase();
        var b = rede.GetDatabase();
        string Chave(string prova) => erro ? "equipe:caju" : $"placar:{prova}:equipe:caju";
        await a.StringSetAsync(Chave("areia"), 18);
        await b.StringSetAsync(Chave("grama"), 9);
        int areia = (int)await b.StringGetAsync(Chave("areia"));
        int grama = (int)await a.StringGetAsync(Chave("grama"));
        Console.WriteLine($"areia={areia} grama={grama}");
        Exigir(areia == 18 && grama == 9, "provas misturadas");
    }
}
```

```bash
docker compose run --rm -T dev bash montar 02 aula
docker compose run --rm -T dev bash montar 02 erro

./m aula 02
./m erro 02
docker compose run --rm -T dev bash validar 02
```

Espere `areia=18 grama=9`. Com a chave abreviada, a segunda gravação substitui a primeira e as duas leituras devolvem 9. O defeito não está na conexão compartilhada. Duas conexões diferentes perguntariam pela mesma chave no mesmo servidor. Separe o significado dos dados no nome.

```bash
docker compose exec -T redis sh -c 'REDISCLI_AUTH="$(cat /chave/local)" redis-cli GET placar:areia:equipe:caju'
./m redis GET placar:areia:equipe:caju
```

A consulta deve devolver 18 após a execução correta. No código usamos inteiros. No endereço do Redis guardamos uma string que o cliente consegue converter. Valor inexistente, zero e falha de comunicação serão tratados de maneiras diferentes.

## Quando um prefixo basta?

Um portal serve a mesma notícia em dois idiomas. Inclua o idioma ao guardar a representação pronta. Para uma resposta que varia por permissão, confira o acesso antes da leitura e evite misturar versões públicas e privadas. Um prefixo facilita organizar o espaço de chaves. Ele não substitui as permissões do servidor. Logo precisaremos de outra estrutura para responder sem consultar cada equipe isoladamente.

---

[O segundo lugar que não existe](01%20-%20O%20segundo%20lugar%20que%20n%C3%A3o%20existe.md) · [Sumário](Sum%C3%A1rio.md) · [A lista que já nasce ordenada](03%20-%20A%20lista%20que%20j%C3%A1%20nasce%20ordenada.md)
