# 1. O segundo lugar que não existe

A locutora abre a classificação e lê em voz alta “Caju em primeiro, Duna em segundo”. A torcida de Duna protesta. Os dois times fizeram 18 pontos. A locutora contou as linhas do telão de cima para baixo. O regulamento mandava fazer outra conta.

Neste torneio a posição de uma equipe é um mais o número de equipes com pontuação estritamente maior. Pegue a folha da rodada e responda antes de olhar o desenho. Quantas equipes têm mais pontos que Duna? E quantas têm mais que Lago, que marcou 12?

![Caju e Duna têm 18 pontos e nenhuma equipe à frente. Lago tem 12 pontos e duas equipes à frente. As posições são 1, 1 e 3.](imagens/posicoes.png)

## A ordem do texto não muda a premiação

O telão precisa colocar uma linha antes da outra. Usaremos o identificador em ordem crescente para organizar equipes empatadas. A classificação pública segue o regulamento. Essa diferença será essencial quando passarmos a consultar uma estrutura que já devolve os itens em ordem.

Há outra decisão importante. A mesa guarda os resultados no PostgreSQL. O telão mantém uma representação pronta para consulta rápida no Redis. Uma cópia usada para responder sem refazer o trabalho mais caro é um cache. Quando clientes de vários processos compartilham essa cópia, precisamos pensar em quem pode alterá-la e por quanto tempo ela ainda representa os fatos.

## Prepare a mesa de trabalho

Quer escrever também a infraestrutura? Siga a [montagem a partir de uma pasta vazia](Montagem%20A%20-%20Dois%20atletas%20no%20mesmo%20segundo.md). Ao voltar, mantenha a pasta que criou e comece no bloco que começa com `sufixo=`. O download e a extração a seguir são a alternativa pronta.

Guarde o [pacote de Placar](arquivos/placar.tar.gz) como `placar.tar.gz` em uma pasta vazia. Abra um terminal Bash nesse diretório. Se estiver no Windows, use o Bash do WSL com a integração do Docker habilitada. Separe um editor de texto e Docker com Compose. O SDK e os serviços ficarão nos contêineres. Para construir a bancada pela primeira vez, tenha acesso à internet.

```bash
docker version
docker compose version
docker run --rm --network none --user "$(id -u):$(id -g)" \
  -v "$PWD:/estudo" -w /estudo mcr.microsoft.com/dotnet/sdk:10.0.405 \
  tar xzf placar.tar.gz
```

Com a pasta pronta por qualquer dos dois caminhos, dê um nome à instalação. Anote o nome impresso e continue no mesmo terminal. Ele separa o diário e os dados do Redis das demais bancadas.

```bash
sufixo=$(docker run --rm --network none --entrypoint cat mcr.microsoft.com/dotnet/sdk:10.0.405 /proc/sys/kernel/random/uuid) || exit 1
export COMPOSE_PROJECT_NAME="placar-${sufixo:?}"
echo "$COMPOSE_PROJECT_NAME"
docker compose build dev
docker compose up -d --wait db redis
docker compose ps
docker compose run --rm -T dev dotnet --version
```

O Docker baixa a imagem antes da extração. `--network none` deixa o processo de extração sem rede. `--user` mantém os arquivos editáveis pelo seu usuário. `-v` mostra a pasta ao contêiner e `-w` escolhe onde começar. Se escolheu o pacote, extraia uma segunda cópia para consulta e volte à de estudo. Se montou à mão, use o bloco C# de cada aula como referência e crie o arquivo quando a aula pedir que o abra. Tente resolver o exercício antes de consultar a resposta. Para retomar em outro Bash, exporte `COMPOSE_PROJECT_NAME` com o nome anotado. Gere outro nome só para uma instalação nova. Se encerrou com `./m down`, entre na pasta, exporte o nome anotado e execute `./m up` e `docker compose ps`. Espere `db` e `redis` ficarem saudáveis antes de usar `exec`.

A imagem `dev` traz o SDK 10.0.405. O `Dockerfile` restaura as dependências pelas versões do arquivo de trava. `--wait` espera os serviços com teste de saúde ficarem prontos. Se houver falha, confira `docker compose ps` e o serviço indicado. O código de estudo fica montado para leitura em `/livro`. A compilação acontece em uma pasta temporária.

A rede interna conecta `db` e `redis` aos exercícios. O Redis da bancada é descartável, sem persistência, com 32 MiB de limite para os dados segundo a configuração de memória. A senha nasce em um volume local e o usuário do SDK recebe apenas leitura do arquivo. O PostgreSQL aceita conexões de confiança nessa rede. A preparação limpa o diário de treino. Não use dados reais, portas públicas ou serviços já existentes.

## Comece pela decisão

Abra `aulas/01.cs`. Escreva as três linhas esperadas com base no regulamento e mantenha essa referência independente do cálculo. Receba as inscrições na ordem Duna, Lago e Caju. Ordene por pontos decrescentes e, dentro de cada empate, por identificador crescente. Compare a posição pela ordem da lista com a posição calculada pela quantidade de adversários à frente.

```csharp
static partial class Placar
{
    public record Linha(string Equipe, int Pontos, long Lugar);
    static readonly Linha[] Esperado = [
        new("caju", 18, 1), new("duna", 18, 1), new("lago", 12, 3)
    ];

    public static Task Aula01(bool erro, string[] args)
    {
        (string Equipe, int Pontos)[] inscricoes = [("duna", 18), ("lago", 12), ("caju", 18)];
        var ordem = inscricoes.OrderByDescending(x => x.Pontos)
                              .ThenBy(x => x.Equipe, StringComparer.Ordinal);
        var placar = ordem.Select((x, i) => new Linha(x.Equipe, x.Pontos,
            erro ? i + 1 : 1 + inscricoes.Count(y => y.Pontos > x.Pontos))).ToArray();
        Console.WriteLine(string.Join(",", placar.Select(l => l.Equipe)));
        Console.WriteLine(string.Join(",", placar.Select(l => l.Lugar)));
        Exigir(placar.SequenceEqual(Esperado), "desempate inventado");
        return Task.CompletedTask;
    }
}
```

```bash
docker compose run --rm -T dev bash montar 01 erro
docker compose run --rm -T dev bash montar 01 aula
docker compose run --rm -T dev bash validar 01
```

As duas execuções imprimem `caju,duna,lago`. O segundo critério, `ThenBy`, compara os identificadores sem depender do idioma da máquina. Apague mentalmente esse critério. Duna continuaria empatada em pontos, mas apareceria primeiro por ter chegado antes. `SequenceEqual` também compara os nomes.

A execução defeituosa produz `1,2,3`. A correta deve mostrar `1,1,3`. A solução conta os adversários de novo para cada linha. Para três equipes, o benefício é conseguir ler a própria regra no código. Com muitas equipes, repetir a varredura para cada uma fica caro. No capítulo 3 faremos uma única passagem pelo resultado ordenado.

Em `montar`, veja como são reunidos `Base.cs` e os arquivos de `aulas` até o número escolhido. `partial` permite manter o trabalho anterior na mesma classe. `Entrada.txt` fornece o modelo do programa que chama a aula. `Exigir` acusa um compromisso quebrado com código 42. `validar` exige sucesso, falha pelo motivo previsto e recuperação. Um erro de compilação não satisfaz o teste. Escolha os comandos completos ou seus atalhos. O modo `erro` só vale para aquela execução. As alterações que ele faz nos dados podem continuar depois que o comando termina. Antes de inspecionar o resultado correto, execute outra vez o modo `aula` ou conclua a sequência de validação. Use `validar` com o número da aula para fazer as três passagens de uma vez. Reserve a forma sem número para o fim da montagem, pois ela exige os 15 arquivos. Edite um arquivo por vez e guarde os números de dois dígitos.

## Encurte os comandos sem perder a CLI

`run` cria uma execução e `--rm` recolhe o contêiner no fim. `-T` dispensa o terminal interativo. Se fez a montagem, releia o arquivo `m` que criou. Na instalação pronta, abra o mesmo arquivo. Compare com o bloco abaixo e localize o primeiro argumento que escolhe a tarefa. Conheceremos os comandos específicos quando precisarmos deles.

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
  up) docker compose up -d --wait db redis ;;
  down) docker compose down ;;
  redis) docker compose exec -T redis sh -c 'REDISCLI_AUTH="$(cat /chave/local)" exec redis-cli "$@"' consulta "$@" ;;
  sql) docker compose exec -T db psql -U postgres -d pontos -v ON_ERROR_STOP=1 "$@" ;;
  help) echo './m up | aula NN [argumentos] | erro NN | shell | dotnet [argumentos] | redis [argumentos] | sql [argumentos] | down' ;;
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

## Um regulamento diferente

Em um concurso, a comissão quer numerar somente as faixas de pontuação. Que resultado receberia Lago? Há uma faixa acima, a dos 18 pontos. A posição seria 2. Guarde os dois resultados. A implementação de um critério pode parecer perfeitamente razoável e ainda assim contrariar o documento daquele torneio.

---

[Sumário](Sum%C3%A1rio.md) · [Uma conexão para a equipe inteira](02%20-%20Uma%20conex%C3%A3o%20para%20a%20equipe%20inteira.md)
