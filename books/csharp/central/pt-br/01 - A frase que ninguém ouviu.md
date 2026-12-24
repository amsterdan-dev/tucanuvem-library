# 1. A frase que ninguém ouviu

“Onde ficou a caixa?” foi a primeira frase da conversa. “Na portaria” foi a segunda. “Peça a ficha 27” foi a terceira. O celular de Bia mostrou a pergunta duas vezes e, logo depois, a instrução sobre a ficha. A tela tem três linhas. A central tem três mensagens. Podemos marcar a conversa como entregue?

Recorte três pedaços de papel e numere-os. Entregue a outra pessoa os números 1, 1 e 3. Se ela devolver o número 3 como comprovante de que recebeu tudo até ali, a próxima remessa começará no 4. O texto mais importante ficou para trás.

## Um número com significado

Vamos guardar a maior posição até a qual temos a sequência inteira. Esse número funciona como um marcador de leitura para o programa, também chamado de cursor. Aqui vamos dizer “lida” quando a mensagem já pode ser reproduzida em ordem na tela. Isso não prova que uma pessoa prestou atenção ou entendeu o conteúdo.

A conversa de Bia terá o nome interno `azul`. A de Ivo será `verde`. Cada uma começa em 1. O número 1 identifica a posição dentro de uma conversa. A cor é uma etiqueta da bancada, sem função de senha e sem depender da percepção visual do leitor.

## Prepare a mesa de trabalho

Quer escrever também a infraestrutura? Siga a [montagem a partir de uma pasta vazia](Montagem%20A%20-%20Quando%20acender%20o%20sinal%20de%20entregue.md). Ao voltar, mantenha a pasta que criou e comece no bloco que começa com `sufixo=`. O download e a extração a seguir são a alternativa pronta.

Guarde o [pacote de Central](arquivos/central.tar.gz) como `central.tar.gz` em uma pasta vazia. Abra um terminal Bash nesse diretório. Se estiver no Windows, use o Bash do WSL com a integração do Docker habilitada. Separe um editor de texto e Docker com Compose. O SDK e os serviços ficarão nos contêineres. Para construir a bancada pela primeira vez, tenha acesso à internet.

```bash
docker version
docker compose version
docker run --rm --network none --user "$(id -u):$(id -g)" \
  -v "$PWD:/estudo" -w /estudo mcr.microsoft.com/dotnet/sdk:10.0.405 \
  tar xzf central.tar.gz
```

Com a pasta pronta por qualquer dos dois caminhos, dê um nome à instalação. Anote o nome impresso. O banco de estudo pertence a essa bancada.

```bash
sufixo=$(docker run --rm --network none --entrypoint cat mcr.microsoft.com/dotnet/sdk:10.0.405 /proc/sys/kernel/random/uuid) || exit 1
export COMPOSE_PROJECT_NAME="central-${sufixo:?}"
echo "$COMPOSE_PROJECT_NAME"
docker compose build dev
docker compose up -d --wait db
docker compose ps
docker compose run --rm -T dev dotnet --version
```

O Docker baixa a imagem antes da extração. `--network none` deixa o processo de extração sem rede. `--user` mantém os arquivos editáveis pelo seu usuário. `-v` mostra a pasta ao contêiner e `-w` escolhe onde começar. Se escolheu o pacote, extraia uma segunda cópia para consulta e volte à de estudo. Se montou à mão, use o bloco C# de cada aula como referência e crie o arquivo quando a aula pedir que o abra. Tente resolver o exercício antes de consultar a resposta. Para retomar em outro Bash, volte à pasta e exporte `COMPOSE_PROJECT_NAME` com o nome anotado. Se usou `./m down`, rode `./m up` e confira `db` em `docker compose ps`. Gere outro nome só para outra instalação.

A imagem `dev` traz o SDK 10.0.405. O `Dockerfile` restaura as dependências pelas versões do arquivo de trava. `--wait` espera os serviços com teste de saúde ficarem prontos. Se houver falha, confira `docker compose ps` e o serviço indicado. O código de estudo fica montado para leitura em `/livro`. A compilação acontece em uma pasta temporária.

A API inicia em portas locais livres dentro do contêiner. O PostgreSQL da bancada usa confiança na rede interna sem porta publicada. Os exercícios de persistência recriam dados de treinamento. Use apenas o ambiente descartável do livro e mensagens inventadas.

## Comece pela decisão

Abra `aulas/01.cs`. `Historico` é a fita de referência. A entrada deste primeiro exercício já está restrita à conversa azul. `Receber` acompanha só a posição. Se misturássemos o 1 da sala verde com as mensagens da azul, a posição sozinha não distinguiria as duas salas. Na aula 10 a tela vai filtrar a sala antes de atualizar o cursor. Dê ao programa três entregas da conversa azul, com uma repetição e uma lacuna. Tente fazer o cursor avançar uma posição de cada vez. Antes de conferir a resposta, decida o que ele deve conter quando chega a última frase.

```csharp
static partial class Central
{
    public record Mensagem(string Sala, long Posicao, string Texto);
    static readonly Mensagem[] Historico = [
        new("azul", 1, "Onde ficou a caixa?"), new("azul", 2, "Na portaria."),
        new("azul", 3, "Peça a ficha 27."), new("verde", 1, "Entrega na loja.")
    ];

    public static Task Aula01(bool erro, string[] args)
    {
        var vistas = new[] { Historico[0], Historico[0], Historico[2] };
        long ate = 0;
        void Receber(Mensagem m)
        {
            if (erro || m.Posicao == ate + 1) ate = m.Posicao;
        }
        foreach (var m in vistas) Receber(m);
        Console.WriteLine($"recebidas={vistas.Length} lidas até={ate}");
        Exigir(ate == 1, "recibo adiantado");
        Receber(Historico[1]);
        Receber(Historico[2]);
        if (ate != 3) throw new Exception("recibo não avançou na releitura");
        Console.WriteLine($"após reler 2 e 3={ate}");
        return Task.CompletedTask;
    }
}
```

```bash
docker compose run --rm -T dev bash montar 01 erro
docker compose run --rm -T dev bash montar 01 aula
docker compose run --rm -T dev bash validar 01
```

A versão defeituosa produz `recebidas=3 lidas até=3` e falha pelo recibo adiantado. A correta começa com `recebidas=3 lidas até=1`. Receber o 1 duas vezes não ocupa a posição 2. A primeira versão segura ainda descarta a frase 3 quando ela chega cedo. Por isso precisamos reler 2 e 3 nessa ordem. Procure `após reler 2 e 3=3`. A segunda verificação impede que um programa que sempre responda 1 passe pela prova. Na aula 10 guardaremos o que chegou cedo.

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
  up) docker compose up -d --wait db ;;
  down) docker compose down ;;
  sql) docker compose exec -T db psql -U postgres -d conversas -v ON_ERROR_STOP=1 "$@" ;;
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

## Quando pular pode ser uma boa ideia

Um painel informa quantas pessoas aguardam atendimento. Ele perde a medição de 12 e recebe a de 11. Precisa voltar para exibir 12? Para uma fotografia da fila, o valor mais recente pode bastar. Para a sequência de instruções que Bia pediu, descartar uma frase muda o sentido. Escolher o que significa entregar vem antes de escolher a tecnologia que levará os dados.

---

[Sumário](Sum%C3%A1rio.md) · [A conta das consultas vazias](02%20-%20A%20conta%20das%20consultas%20vazias.md)
