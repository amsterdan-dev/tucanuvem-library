# 1. A busca que não encontra a praça

Joana reconheceria a praça pela fonte azul. Ainda se lembra de uma fotografia em que o pai aparece no degrau mais baixo. Escreve “praca” no computador da casa de memória do bairro. Nenhuma foto. A atendente acrescenta a cedilha e encontra o álbum.

As duas queriam a mesma coisa. Por que a diferença de uma letra decidiu quem conseguiu vê-la?

Vamos construir o **Acervo**, uma busca para essa coleção. Hoje temos duas fichas sobre a mesa. Quando elas virarem milhares, queremos continuar sabendo dizer qual deveria aparecer e por quê.

## Prepare a mesa de trabalho

Quer escrever também a infraestrutura? Siga a [montagem a partir de uma pasta vazia](Montagem%20A%20-%20Uma%20%C3%BAnica%20cedilha.md). Ao voltar, mantenha a pasta que criou e comece no bloco que começa com `sufixo=`. O download e a extração a seguir são a alternativa pronta.

Guarde o [pacote de Acervo](arquivos/acervo.tar.gz) como `acervo.tar.gz` em uma pasta vazia. Abra um terminal Bash nesse diretório. Se estiver no Windows, use o Bash do WSL com a integração do Docker habilitada. Separe um editor de texto e Docker com Compose. O SDK e os serviços ficarão nos contêineres. Para construir a bancada pela primeira vez, tenha acesso à internet.

```bash
docker version
docker compose version
docker run --rm --network none --user "$(id -u):$(id -g)" \
  -v "$PWD:/estudo" -w /estudo mcr.microsoft.com/dotnet/sdk:10.0.405 \
  tar xzf acervo.tar.gz
```

Com a pasta pronta por qualquer dos dois caminhos, dê um nome à instalação. Anote o nome impresso. O banco de estudo pertence a essa bancada.

```bash
sufixo=$(docker run --rm --network none --entrypoint cat mcr.microsoft.com/dotnet/sdk:10.0.405 /proc/sys/kernel/random/uuid) || exit 1
export COMPOSE_PROJECT_NAME="acervo-${sufixo:?}"
echo "$COMPOSE_PROJECT_NAME"
docker compose build dev
docker compose up -d --wait db busca
docker compose ps
docker compose run --rm -T dev dotnet --version
```

O Docker baixa a imagem antes da extração. `--network none` deixa o processo de extração sem rede. `--user` mantém os arquivos editáveis pelo seu usuário. `-v` mostra a pasta ao contêiner e `-w` escolhe onde começar. Se escolheu o pacote, extraia uma segunda cópia para consulta e volte à de estudo. Se montou à mão, use o bloco C# de cada aula como referência e crie o arquivo quando a aula pedir que o abra. Tente resolver o exercício antes de consultar a resposta. Para retomar em outro Bash, volte à pasta e exporte `COMPOSE_PROJECT_NAME` com o nome anotado. Se usou `./m down`, rode `./m up` e confira `db` e `busca` em `docker compose ps`. Gere outro nome só para outra instalação.

A imagem `dev` traz o SDK 10.0.405. O `Dockerfile` restaura as dependências pelas versões do arquivo de trava. `--wait` espera os serviços com teste de saúde ficarem prontos. Se houver falha, confira `docker compose ps` e o serviço indicado. O código de estudo fica montado para leitura em `/livro`. A compilação acontece em uma pasta temporária.

`db` guarda o diário das fichas no PostgreSQL 18.7. `busca` traz o [OpenSearch em Docker](https://docs.opensearch.org/latest/install-and-configure/install-opensearch/docker/) 3.10.1, que monta estruturas para pesquisa. A primeira subida pode levar um tempo. Confira `docker compose logs --tail 30 busca` se faltar memória. Reservamos até 1.100 MiB para esse serviço, dos quais 384 MiB para o heap da JVM. Ainda é preciso espaço para o restante do ambiente.

Use a composição numa bancada exclusiva. Ela dispensa autenticação na rede interna, sem portas publicadas. Não conecte uma base real. Recriaremos os índices de treino e a tabela `diario`. Execute as aulas em série.

## Comece pela decisão

Escreva em `aulas/01.cs` uma função que encontre “Praça das Artes” com “praca”. Inclua “Mercado de Flores” como controle. Exija o título com a grafia de origem. Uma solução que devolva as duas fotos seria tão enganosa quanto a tela vazia.

Compare primeiro as duas entradas em minúsculas. “Praça” vira “praça”. A inicial já coincide com a de “praca”. Que diferença ainda resta? No segundo ensaio separe a base da letra e o sinal, descarte as marcas combinantes deste exemplo e mantenha a comparação em minúsculas. Faça isso só na hora de comparar.

```csharp
static partial class Acervo
{
    static string Chave(string valor) => string.Concat(valor.Normalize(NormalizationForm.FormD)
        .Where(c => char.GetUnicodeCategory(c) != System.Globalization.UnicodeCategory.NonSpacingMark)).ToLowerInvariant();

    public static Task Aula01(bool erro, string[] args)
    {
        string[] fichas = ["Praça das Artes", "Mercado de Flores"];
        string Texto(string s) => erro ? s.ToLowerInvariant() : Chave(s);
        var achados = fichas.Where(f => Texto(f).Contains(Texto("praca"))).ToArray();
        Console.WriteLine($"achados={achados.Length}");
        if (erro && achados.Length != 0) throw new Exception("controle da cedilha");
        foreach (var titulo in achados) Console.WriteLine(titulo);
        Exigir(achados.SequenceEqual(["Praça das Artes"]), "localizar só a praça");
        return Task.CompletedTask;
    }
}
```

```bash
docker compose run --rm -T dev bash montar 01 erro
docker compose run --rm -T dev bash montar 01 aula
docker compose run --rm -T dev bash validar 01
```

O primeiro ensaio imprime zero e falha. O segundo encontra uma ficha e imprime “Praça das Artes”. Confira maiúsculas e cedilha. Compare com o título escrito na prova. Se normalizássemos a própria lista e usássemos seu primeiro item como expectativa, a alteração poderia passar despercebida. Na decomposição Unicode usada aqui, `ç` pode ser lido como `c` seguido da cedilha. A função remove a marca e mantém a grafia da ficha no resultado porque o filtro apenas seleciona a string original.

No editor, troque `Texto("praca")` por `Texto("aca")` e rode `docker compose run --rm -T dev bash montar 01 aula`. Procure `achados=1`. Restaure “praca”. O pedaço “aca” também ocorre dentro da chave de “Praça”. A comparação de pedaços serve ao nosso primeiro pedido e aceita coincidências que ninguém solicitou. Registre esse custo. Além disso, a cada busca transformamos todas as fichas de novo.

Em `montar`, veja como são reunidos `Base.cs` e os arquivos de `aulas` até o número escolhido. `partial` permite manter o trabalho anterior na mesma classe. `Entrada.txt` fornece o modelo do programa que chama a aula. `Exigir` acusa um compromisso quebrado com código 42. `validar` exige sucesso, falha pelo motivo previsto e recuperação. Um erro de compilação não satisfaz o teste. Escolha os comandos completos ou seus atalhos. Um `erro` intencional encerra aquela execução com código 42. Para exercitar a sequência de uma vez, use o comando com `validar` e o número da aula. A forma sem número exige os 14 arquivos e fica para a montagem completa. Edite um arquivo por vez e guarde os números de dois dígitos.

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
  up) docker compose up -d --wait db busca ;;
  down) docker compose down ;;
  sql) docker compose exec -T db psql -U postgres -d fichas -v ON_ERROR_STOP=1 "$@" ;;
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

## O teste que falta

Imagine a pesquisa de uma marca chamada “Avó” num catálogo que também vende “Avô”. Escreva a chave das duas. Ambos viram `avo`. A regra que ajudou Joana pode esconder uma distinção essencial. Guarde os nomes originais e, se a diferença importar, ofereça também uma comparação exata.

Na próxima etapa vamos preparar uma cópia para pesquisar. Descobriremos que uma gravação pode ter dado certo e ainda faltar na lista.

---

[Sumário](Sum%C3%A1rio.md) · [A ficha e a sua cópia de consulta](02%20-%20A%20ficha%20e%20a%20sua%20c%C3%B3pia%20de%20consulta.md)
