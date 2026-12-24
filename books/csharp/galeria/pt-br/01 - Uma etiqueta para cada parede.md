# 1. Uma etiqueta para cada parede

A placa ao lado da primeira gravura diz apenas “Vento”. Um visitante aponta o celular e quer saber também quem a fez. A pessoa que montou a exposição sabe responder às duas perguntas. O que ela precisa entregar a cada visitante?

Na **Galeria**, um aparelho fixo, o totem, continua mostrando os títulos como faz há anos. Vamos acrescentar um guia de bolso que pede mais detalhes sem obrigar o aparelho antigo a mudar no mesmo dia.

Comece com uma condição simples. Se o totem pede um título, a única coisa que entra na resposta é o título.

## Prepare a mesa de trabalho

Quer escrever também a infraestrutura? Siga a [montagem a partir de uma pasta vazia](Montagem%20A%20-%20Uma%20etiqueta%20sem%20o%20verso%20da%20ficha.md). Ao voltar, mantenha a pasta que criou e comece no bloco que começa com `sufixo=`. O download e a extração a seguir são a alternativa pronta.

Guarde o [pacote de Galeria](arquivos/galeria.tar.gz) como `galeria.tar.gz` em uma pasta vazia. Abra um terminal Bash nesse diretório. Se estiver no Windows, use o Bash do WSL com a integração do Docker habilitada. Separe um editor de texto e Docker com Compose. O SDK e os serviços ficarão nos contêineres. Para construir a bancada pela primeira vez, tenha acesso à internet.

```bash
docker version
docker compose version
docker run --rm --network none --user "$(id -u):$(id -g)" \
  -v "$PWD:/estudo" -w /estudo mcr.microsoft.com/dotnet/sdk:10.0.405 \
  tar xzf galeria.tar.gz
```

Com a pasta pronta por qualquer dos dois caminhos, dê um nome à instalação. Anote o nome exibido e continue no mesmo terminal. O nome identifica o banco desta cópia. Se duas cópias usarem o mesmo nome, uma poderá apagar as tabelas de estudo da outra.

```bash
sufixo=$(docker run --rm --network none --entrypoint cat mcr.microsoft.com/dotnet/sdk:10.0.405 /proc/sys/kernel/random/uuid) || exit 1
export COMPOSE_PROJECT_NAME="galeria-${sufixo:?}"
echo "$COMPOSE_PROJECT_NAME"
docker compose build dev
docker compose up -d --wait db
docker compose ps
docker compose run --rm -T dev dotnet --version
```

O Docker baixa a imagem antes da extração. `--network none` deixa o processo de extração sem rede. `--user` mantém os arquivos editáveis pelo seu usuário. `-v` mostra a pasta ao contêiner e `-w` escolhe onde começar. Se escolheu o pacote, extraia uma segunda cópia para consulta e volte à de estudo. Se montou à mão, use o bloco C# de cada aula como referência e crie o arquivo quando a aula pedir que o abra. Tente resolver o exercício antes de consultar a resposta. Para voltar à mesma bancada em outro terminal, exporte `COMPOSE_PROJECT_NAME` com o nome que anotou. Gere outro somente para uma nova instalação.

A imagem `dev` traz o SDK 10.0.405. O `Dockerfile` restaura as dependências pelas versões do arquivo de trava. `--wait` espera os serviços com teste de saúde ficarem prontos. Se houver falha, confira `docker compose ps` e o serviço indicado. O código de estudo fica montado para leitura em `/livro`. A compilação acontece em uma pasta temporária.

`db` é o PostgreSQL 18.7. Ele ficará à espera até precisarmos medir consultas. A rede é interna e a autenticação do banco foi dispensada para a bancada isolada. As aulas recriam as tabelas `obra` e `artista`. Use só o ambiente descartável deste livro, uma execução por vez. Os ensaios HTTP usam endereços internos de retorno, com servidor e cliente dentro da mesma execução.

## Comece pela decisão

Escreva à mão a resposta para o totem. Depois desenhe a ficha de que a equipe precisa. O número da obra identifica a peça, o nome vai para a parede, o código de artista ajuda a localizar a autoria e o último campo indica se todos já podem vê-la.

Em `aulas/01.cs` escreva as quatro fichas e produza a etiqueta com a menor quantidade de dados possível. Escolha Vento para testar quais campos da ficha chegam à parede. Registre “Amanhã” com `Publica` igual a `false`. A aula 6 vai verificar se o público consegue vê-la pela lista ou pelo código. Compare com a alternativa de entregar uma cópia da ficha inteira.

```csharp
static partial class Galeria
{
    record Obra(int Id, string Titulo, int Artista, bool Publica = true);
    static readonly Obra[] obras = [
        new(1, "Vento", 7), new(2, "Pátio", 8), new(3, "Riacho", 7),
        new(4, "Amanhã", 8, false)
    ];

    public static Task Aula01(bool erro, string[] args)
    {
        var o = obras[0];
        object etiqueta = erro ? o : new { titulo = o.Titulo };
        var json = JsonSerializer.SerializeToNode(etiqueta, JsonSerializerOptions.Web)!.AsObject();
        Console.WriteLine(json.ToJsonString());
        Exigir(json.Count == 1 && (string)json["titulo"]! == "Vento", "responder somente com o título");
        return Task.CompletedTask;
    }
}
```

```bash
docker compose run --rm -T dev bash montar 01 erro
docker compose run --rm -T dev bash montar 01 aula
docker compose run --rm -T dev bash validar 01
```

Na primeira rodada aparecem também `id`, `artista` e `publica`. O título está correto e a experiência falha mesmo assim. Na segunda, o resultado é `{"titulo":"Vento"}`. A comparação mede a forma e o conteúdo do que sai. Remover informações só depois que chegam à tela não faria essa prova passar.

Em `montar`, veja como são reunidos `Base.cs` e os arquivos de `aulas` até o número escolhido. `partial` permite manter o trabalho anterior na mesma classe. `Entrada.txt` fornece o modelo do programa que chama a aula. `Exigir` acusa um compromisso quebrado com código 42. `validar` exige sucesso, falha pelo motivo previsto e recuperação. Um erro de compilação não satisfaz o teste. Nas aulas seguintes, escolha a forma completa ou os atalhos para percorrer o experimento. O modo `erro` só vale para aquela execução. O comando `validar` com o número da aula faz sozinho as três passagens. Sem número ele exige os 14 arquivos, por isso guarde essa forma para o fim da montagem. Edite um arquivo por vez e guarde os números de dois dígitos.

## Encurte os comandos sem perder a CLI

`run` cria uma execução e `--rm` recolhe o contêiner no fim. `-T` dispensa o terminal interativo. Se já montou `m`, confira o conteúdo abaixo. O atalho reúne essa parte. Use o primeiro argumento para escolher a tarefa. Compare com a solução incluída no pacote. Conheceremos os comandos específicos quando precisarmos deles.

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
  sql) docker compose exec -T db psql -U postgres -d mostra -v ON_ERROR_STOP=1 "$@" ;;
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

No terminal do contêiner experimente `DESTINO=/tmp/primeiro bash montar 01 preparar`, `cd /tmp/primeiro` e `dotnet run --no-build -c Release -- aula`. Explore `dotnet build --help`. Saia com `exit` e volte quando quiser com `./m shell`. O conteúdo de `/tmp` se perde ao sair. Para uma alteração permanente use o editor na pasta de estudo. Ao encerrar a sessão, `docker compose down` ou `./m down` preserva os volumes nomeados.

## Decida se precisa de mais uma linguagem

Se a galeria tivesse uma única tela estável, uma rota HTTP que devolvesse a etiqueta pronta poderia encerrar o trabalho aqui. Agora imagine três tamanhos de painel, um catálogo para a equipe e um aplicativo com atualizações independentes. Queremos oferecer um conjunto de campos e deixar cada cliente escolher uma combinação permitida.

É essa a parte de GraphQL que vamos experimentar primeiro. Continuaremos responsáveis pelas permissões e pelo trabalho necessário para atender cada combinação. Guarde sua etiqueta de papel. Ela vai virar o primeiro contrato do totem.

---

[Sumário](Sum%C3%A1rio.md) · [O contrato da exposição](02%20-%20O%20contrato%20da%20exposi%C3%A7%C3%A3o.md)
