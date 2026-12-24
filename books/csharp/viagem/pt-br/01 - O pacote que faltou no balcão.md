# 1. O pacote que faltou no balcão

“Posso sair de casa?” Nina está com a mala pronta e tem dez minutos até o ônibus passar pelo bairro. O hotel confirmou o quarto e há um comprovante de pagamento. Da empresa de ônibus, nenhuma resposta. O atendente deve dizer que a viagem está confirmada?

Coloque três cartões sobre a mesa. Em cada um escreva quem pode confirmar uma parte do pacote. Vire o do ônibus para baixo. O verso em branco pode significar que não há poltrona, que a empresa ainda está procurando ou que a resposta se perdeu. Em todos esses casos, falta uma confirmação para autorizar Nina a sair.

## Um programa antes de várias máquinas

Começaremos em um único programa. A hospedagem responde pelo quarto, a viação pelo lugar e o caixa pelo pagamento simulado. A agência reúne as respostas e decide o que prometer. Quando essas responsabilidades se separam no código mas chegam juntas à instalação, temos um ponto de partida para um monólito modular. Separar processos será uma decisão posterior, com um custo que vamos provocar.

## Prepare a mesa de trabalho

Quer escrever também a infraestrutura? Siga a [montagem a partir de uma pasta vazia](Montagem%20A%20-%20A%20reserva%20vista%20do%20balc%C3%A3o.md). Ao voltar, mantenha a pasta que criou e comece no bloco que começa com `sufixo=`. O download e a extração a seguir são a alternativa pronta.

Guarde o [pacote de Viagem](arquivos/viagem.tar.gz) como `viagem.tar.gz` em uma pasta vazia. Abra um terminal Bash nesse diretório. Se estiver no Windows, use o Bash do WSL com a integração do Docker habilitada. Separe um editor de texto e Docker com Compose. O SDK e os serviços ficarão nos contêineres. Para construir a bancada pela primeira vez, tenha acesso à internet.

```bash
docker version
docker compose version
docker run --rm --network none --user "$(id -u):$(id -g)" \
  -v "$PWD:/estudo" -w /estudo mcr.microsoft.com/dotnet/sdk:10.0.405 \
  tar xzf viagem.tar.gz
```

Com a pasta pronta por qualquer dos dois caminhos, use Compose 2.20.2 ou posterior para a verificação inicial da fila e dê um nome à instalação. Anote o nome impresso. Os dados de estudo pertencem a essa bancada.

```bash
sufixo=$(docker run --rm --network none --entrypoint cat mcr.microsoft.com/dotnet/sdk:10.0.405 /proc/sys/kernel/random/uuid) || exit 1
export COMPOSE_PROJECT_NAME="viagem-${sufixo:?}"
echo "$COMPOSE_PROJECT_NAME"
docker compose build dev
docker compose up -d --wait db broker painel
docker compose ps
docker compose run --rm -T dev dotnet --version
```

O Docker baixa a imagem antes da extração. `--network none` deixa o processo de extração sem rede. `--user` mantém os arquivos editáveis pelo seu usuário. `-v` mostra a pasta ao contêiner e `-w` escolhe onde começar. Se escolheu o pacote, extraia uma segunda cópia para consulta e volte à de estudo. Se montou à mão, use o bloco C# de cada aula como referência e crie o arquivo quando a aula pedir que o abra. Tente resolver o exercício antes de consultar a resposta. Para retomar em outro Bash, volte à pasta e exporte `COMPOSE_PROJECT_NAME` com o nome anotado. Se usou `./m down`, rode `./m up` e confira `db`, `broker` e `painel` em `docker compose ps`. Gere outro nome só para outra instalação.

A imagem `dev` traz o SDK 10.0.405. O `Dockerfile` restaura as dependências pelas versões do arquivo de trava. `--wait` espera os serviços com teste de saúde ficarem prontos. Se houver falha, confira `docker compose ps` e o serviço indicado. O código de estudo fica montado para leitura em `/livro`. A compilação acontece em uma pasta temporária.

**Use dados de treino.** Na rede privada de Compose, `db` guarda o estado em PostgreSQL com confiança local, `broker` guarda mensagens no RabbitMQ e `painel` recebe sinais no Aspire. Nenhuma porta é publicada pelo arquivo padrão. O painel local dispensa autenticação. A senha temporária da fila é gerada dentro da bancada. Não divulgue o volume nem conecte esses serviços a bases ou redes reais. A preparação redefine dados a cada exercício.

## Comece pela decisão

Em `aulas/01.cs` represente três respostas numa oferta. Faça `Avaliar` devolver `confirmada` apenas se as três forem afirmativas. Para que o teste descubra uma condição esquecida, tire uma confirmação diferente a cada tentativa. A função ainda não guarda reservas. Ela protege a palavra dada ao cliente.

```csharp
static partial class Viagem
{
    record Oferta(bool Quarto, bool Lugar, bool Pagamento);
    static string Avaliar(Oferta o, bool erro = false) =>
        o.Quarto && (erro || o.Lugar) && o.Pagamento ? "confirmada" : "pendente";

    public static Task Aula01(bool erro, string[] args)
    {
        var incompleta = Avaliar(new(true, false, true), erro);
        Console.WriteLine($"sem poltrona={incompleta}");
        if ((erro && incompleta != "confirmada") || Avaliar(new(true,true,true)) != "confirmada" ||
            Avaliar(new(false,true,true)) != "pendente" || Avaliar(new(true,true,false)) != "pendente")
            throw new Exception("controle da oferta");
        Exigir(incompleta == "pendente", "promessa sem assento");
        return Task.CompletedTask;
    }
}
```

```bash
docker compose run --rm -T dev bash montar 01 erro
docker compose run --rm -T dev bash montar 01 aula
docker compose run --rm -T dev bash validar 01
```

O primeiro comando deixa o programa ignorar a passagem e acusa `FALHA 01 promessa sem assento`. A versão correta informa `sem poltrona=pendente`. Aqui `false` significa que falta uma confirmação. Para decidir se devemos insistir ou desfazer o que já foi reservado, precisaremos distinguir a recusa definitiva da ausência de resposta.

Em `montar`, veja como são reunidos `Base.cs` e os arquivos de `aulas` até o número escolhido. `partial` permite manter o trabalho anterior na mesma classe. `Entrada.txt` fornece o modelo do programa que chama a aula. `Exigir` acusa um compromisso quebrado com código 42. `validar` exige sucesso, falha pelo motivo previsto e recuperação. Um erro de compilação não satisfaz o teste. Escolha os comandos completos ou seus atalhos. Um `erro` intencional encerra aquela execução com código 42. Para exercitar a sequência de uma vez, use o comando com `validar` e o número da aula. A forma sem número exige os 16 arquivos e fica para a montagem completa. Edite um arquivo por vez e guarde os números de dois dígitos. O erro precisa reproduzir o sintoma previsto. Uma exceção nos controles indica que aconteceu outra coisa. Confira a primeira diferença antes de prosseguir. `RECUPERADA` confirma que outra execução com o código correto voltou a passar. Quando a aula reinicia tabelas ou filas, essa execução começa com dados novos. Nas aulas 13 e 16, procure a retomada da mesma viagem dentro de uma execução, entre os processos.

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
  up) docker compose up -d --wait db broker painel ;;
  painel) docker compose -f compose.yaml -f painel.yaml run --rm -T dev bash montar 14 aula ;;
  down) docker compose -f compose.yaml -f painel.yaml down ;;
  sql) docker compose exec -T db psql -U postgres -d viagens -v ON_ERROR_STOP=1 "$@" ;;
  help) echo './m up | aula NN [argumentos] | erro NN | shell | dotnet [argumentos] | sql [argumentos] | painel | down' ;;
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

Ao repetir o bloco, crie outra pasta. Se `montar` avisar que há arquivos, preserve a compilação anterior e recomece com `mktemp`. Explore `dotnet build --help`. Saia com `exit` e volte quando quiser com `./m shell`. O conteúdo de `/tmp` se perde ao sair. Para uma alteração permanente use o editor na pasta de estudo. Ao encerrar a sessão use `docker compose -f compose.yaml -f painel.yaml down` ou `./m down`. A inclusão do painel também recolhe a rede opcional que conheceremos no capítulo 14. Os volumes nomeados ficam preservados.

Nas experiências que pedem uma alteração, guarde o original fora de `aulas`. Edite o arquivo com o mesmo nome dentro de `aulas` na sua bancada. O comando `montar` lê esse caminho a cada rodada. Restaure o original e valide a aula antes de prosseguir.

## Troque o passeio

Se um passeio de barco oferecer um almoço opcional, a falta do almoço deveria bloquear a saída? Só se o contrato escolhido o tornar obrigatório. Desenhe os itens exigidos pelo pacote antes de escolher quais respostas esperar. No próximo capítulo vamos impedir que uma equipe altere o cartão da outra.

---

[Sumário](Sum%C3%A1rio.md) · [Três donos dentro do mesmo programa](02%20-%20Tr%C3%AAs%20donos%20dentro%20do%20mesmo%20programa.md)
