# 1. A ficha que o balcão ainda usa

Joana confere a etiqueta do casaco. O número é 42. Ela digita o número na tela e recebe um SIM. Ao lado, num caderno, alguém escreveu a letra P e deixou um espaço. A equipe quer eliminar essas anotações esquisitas. Por onde começar?

A primeira entrega do seu plantão é simples de descrever. Mostre que você consegue receber a mesma resposta de Joana antes de mudar a primeira linha do programa.

**Legado** é o projeto deste livro. Você recebe a parte do sistema que responde se uma roupa pode ser retirada. Ele é pequeno o bastante para caber numa bancada. O risco está nas decisões que outras pessoas já tomam com base na resposta.

## Prepare a mesa de trabalho

Quer escrever também a infraestrutura? Siga a [montagem a partir de uma pasta vazia](Montagem%20A%20-%20Uma%20ficha%20antes%20da%20mudan%C3%A7a.md). Ao voltar, mantenha a pasta que criou e comece no bloco que começa com `sufixo=`. O download e a extração a seguir são a alternativa pronta.

Guarde o [pacote de Legado](arquivos/legado.tar.gz) como `legado.tar.gz` em uma pasta vazia. Abra um terminal Bash nesse diretório. Se estiver no Windows, use o Bash do WSL com a integração do Docker habilitada. Separe um editor de texto e Docker com Compose. O SDK e os serviços ficarão nos contêineres. Para construir a bancada pela primeira vez, tenha acesso à internet.

```bash
docker version
docker compose version
docker run --rm --network none --user "$(id -u):$(id -g)" \
  -v "$PWD:/estudo" -w /estudo mcr.microsoft.com/dotnet/sdk:10.0.405 \
  tar xzf legado.tar.gz
```

Com a pasta pronta por qualquer dos dois caminhos, dê um nome à instalação. Anote o nome impresso. Os dados de estudo pertencem a essa bancada.

```bash
sufixo=$(docker run --rm --network none --entrypoint cat mcr.microsoft.com/dotnet/sdk:10.0.405 /proc/sys/kernel/random/uuid) || exit 1
export COMPOSE_PROJECT_NAME="legado-${sufixo:?}"
echo "$COMPOSE_PROJECT_NAME"
docker compose build dev
docker compose up -d --wait db
docker compose ps
docker compose run --rm -T dev dotnet --version
```

O Docker baixa a imagem antes da extração. `--network none` deixa o processo de extração sem rede. `--user` mantém os arquivos editáveis pelo seu usuário. `-v` mostra a pasta ao contêiner e `-w` escolhe onde começar. Se escolheu o pacote, extraia uma segunda cópia para consulta e volte à de estudo. Se montou à mão, use o bloco C# de cada aula como referência e crie o arquivo quando a aula pedir que o abra. Tente resolver o exercício antes de consultar a resposta. Para retomar em outro Bash, volte à pasta e exporte `COMPOSE_PROJECT_NAME` com o nome anotado. Se usou `./m down`, rode `./m up` e confira `db` em `docker compose ps`. Gere outro nome só para outra instalação.

A imagem `dev` traz o SDK 10.0.405. O `Dockerfile` restaura as dependências pelas versões do arquivo de trava. `--wait` espera os serviços com teste de saúde ficarem prontos. Se houver falha, confira `docker compose ps` e o serviço indicado. O código de estudo fica montado para leitura em `/livro`. A compilação acontece em uma pasta temporária.

O banco é PostgreSQL 18.7 e o programa usa Npgsql 10.0.4. Os serviços confiam na rede interna e não publicam portas. Use exclusivamente dados descartáveis, com uma aula em execução por vez. Cada ensaio recria a tabela `ficha` no banco `encomendas`. Nunca conecte esse projeto a dados reais. A [ordem de inicialização do Compose](https://docs.docker.com/compose/how-tos/startup-order/) explica a diferença entre iniciar o banco e aguardar o teste de saúde.

Se estiver montando à mão, salve primeiro o bloco C# da seção “Comece pela decisão” em `aulas/01.cs`, sem modificar o comportamento. Se usou o pacote, deixe o arquivo fechado por enquanto. Nos dois casos, faça a primeira execução antes de investigar como a resposta foi produzida.

```bash
docker compose run --rm -T dev bash montar 01 aula
docker compose run --rm -T dev bash montar 01 aula 99
```

## Comece pela decisão

Anote o código e o corpo para a ficha 42. Na segunda execução, observe também a resposta para 99. Abra `aulas/01.cs`. A parte herdada começa em `Herdado`. `Preparar` cria os exemplos fictícios e `Ler` representa o programa que a tela usa. Cubra o trecho de `Aula01` a partir de `var real` e escreva a comparação com a primeira resposta.

```csharp
static partial class Legado
{
    static async Task Preparar(NpgsqlConnection db)
    {
        await Alterar(db, """
            drop table if exists ficha;
            create table ficha (id int primary key, selo text not null);
            insert into ficha values (41,'L'),(42,'P '),(43,'E'),(44,' P'),(45,'P');
            """);
    }

    static void Herdado(WebApplication app)
    {
        app.MapGet("/fichas/{id:int}", async (int id) =>
        {
            await using var db = await Abrir();
            var valor = await Valor(db, "select selo from ficha where id=$1", id);
            if (valor is not string selo) return Results.NotFound();
            return Results.Text(selo.TrimEnd(' ') == "P" ? "SIM" : "NAO");
        });
    }

    record Resposta(int Codigo, string Corpo);
    static async Task<Resposta> Ler(HttpClient cliente, int id)
    {
        using var r = await cliente.GetAsync($"/fichas/{id}");
        return new((int)r.StatusCode, await r.Content.ReadAsStringAsync());
    }

    public static async Task Aula01(bool erro, string[] args)
    {
        await using var db = await Abrir();
        await Preparar(db);
        await using var app = Servidor();
        Herdado(app);
        using var cliente = await Cliente(app);
        var real = await Ler(cliente,42);
        Console.WriteLine(real);
        if (erro && real != new Resposta(200, "SIM"))
            throw new Exception("controle da ficha 42");
        Exigir(real == new Resposta(200,erro ? "NAO" : "SIM"), "reproduzir a ficha 42");
        if (args.Length == 1) Console.WriteLine(await Ler(cliente,int.Parse(args[0])));
    }
}
```

```bash
docker compose run --rm -T dev bash montar 01 erro
docker compose run --rm -T dev bash montar 01 aula
docker compose run --rm -T dev bash validar 01
```

A ficha 42 existe. A função remove os espaços comuns do fim e decide que a peça está pronta. O resultado é 200 com `SIM`. A ficha 99 não existe. Você viu 404 com corpo vazio. Nesta aula a segunda leitura é uma observação manual. O teste automático cobre a 42. Na aula 03 vamos incluir a 99 entre as seis respostas exigidas. A variante defeituosa troca a expectativa sobre a ficha 42. Confira a falha específica. A recuperação restabelece a observação, sem tocar no método herdado.

Em `Base.cs`, `Servidor` cria uma aplicação ASP.NET Core. O endereço com porta zero deixa o sistema escolher uma porta livre dentro do contêiner. `Cliente` inicia o servidor e usa o endereço efetivo. Cada execução atravessa HTTP, a rota de uma [Minimal API](https://learn.microsoft.com/en-us/aspnet/core/fundamentals/minimal-apis?view=aspnetcore-10.0) e uma consulta real. Não há navegador, autenticação ou publicação externa neste exercício.

Em `montar`, veja como são reunidos `Base.cs` e os arquivos de `aulas` até o número escolhido. `partial` permite manter o trabalho anterior na mesma classe. `Entrada.txt` fornece o modelo do programa que chama a aula. `Exigir` acusa um compromisso quebrado com código 42. `validar` exige sucesso, falha pelo motivo previsto e recuperação. Um erro de compilação não satisfaz o teste. Escolha os comandos completos ou seus atalhos. Um `erro` intencional encerra aquela execução com código 42. Para exercitar a sequência de uma vez, use o comando com `validar` e o número da aula. A forma sem número exige os 16 arquivos e fica para a montagem completa. Edite um arquivo por vez e guarde os números de dois dígitos. Nos ensaios de erro, confira também a mensagem. Se outro resultado tomar o lugar do defeito combinado, o controle da aula interrompe o exercício. Compare a primeira diferença com sua previsão antes de seguir.

## Encurte os comandos sem perder a CLI

`run` cria uma execução e `--rm` recolhe o contêiner no fim. `-T` dispensa o terminal interativo. Localize o arquivo `m` que criou na montagem ou recebeu no pacote. Compare com o bloco a seguir e encontre o argumento que escolhe a tarefa. Conheceremos os comandos específicos quando precisarmos deles.

```bash
#!/usr/bin/env bash
set -euo pipefail
cd "$(dirname "$0")"
modo=${1:-help}
if (($#)); then shift;fi
dev(){ docker compose run --rm -T dev "$@"; }
case "$modo" in
  aula|erro) dev bash montar "${1:?informe o capítulo com dois dígitos}" "$modo" "${@:2}" ;;
  dotnet) dev dotnet "$@" ;;
  shell) docker compose run --rm dev bash "$@" ;;
  up) docker compose up -d --wait db ;;
  down) docker compose down ;;
  sql) docker compose exec -T db psql -U postgres -d encomendas -v ON_ERROR_STOP=1 "$@" ;;
  help) echo './m up | aula NN [argumentos] | erro NN | shell | dotnet [argumentos] | sql [argumentos] | down' ;;
  *) echo 'Use ./m help' >&2;exit 2;;
esac
```

`shift` retira a ação já lida. `"$@"` repassa os outros argumentos separadamente. Isso nos permite experimentar qualquer comando do .NET mesmo quando o roteiro oferece um atalho.

```bash
chmod +x m
docker compose run --rm -T dev dotnet --list-sdks
./m dotnet --list-sdks
./m up
./m erro 01
./m aula 01
docker compose run --rm dev bash
```

No terminal do contêiner, a partir de `/livro`, reserve uma pasta vazia só para essa compilação.

```bash
pasta=$(mktemp -d)
DESTINO="$pasta" bash montar 01 preparar
cd "$pasta"
dotnet run --no-build -c Release -- aula
cd /livro
```

Ao repetir o bloco, crie outra pasta. Se `montar` avisar que há arquivos, preserve a compilação anterior e recomece com `mktemp`. Explore `dotnet build --help`. Saia com `exit` e volte quando quiser com `./m shell`. O conteúdo de `/tmp` se perde ao sair. Para uma alteração permanente use o editor na pasta de estudo. Ao encerrar a sessão, `docker compose down` ou `./m down` preserva os volumes nomeados.

**Outra mesa.** Uma catraca recebe um número de bilhete e responde com luz vermelha. Guarde só a cor e perderá uma informação. Um bilhete ausente pode pedir conferência na bilheteria, enquanto um bilhete usado deve impedir a segunda passagem. Por isso começamos com dois campos na resposta.

---

[Sumário](Sum%C3%A1rio.md) · [Quem mexe no pedido além da tela](02%20-%20Quem%20mexe%20no%20pedido%20al%C3%A9m%20da%20tela.md)
