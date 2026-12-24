# 1. A venda de um único vale

O caixa da feira abre a gaveta. Há uma nota de dez reais. Rita olha o vale e vê três. A dona da barraca tem um papel que diz sete. Se somarmos todos os números sem perguntar o que representam, vai parecer que apareceram vinte reais.

O que existe na gaveta? Quem tem direito a receber alguma coisa da feira? Vamos olhar o mesmo dia do ponto de vista da organização.

**Razão** é o programa que vamos construir para explicar cada um desses valores. Todas as pessoas e operações são fictícias.

## Prepare a mesa de trabalho

Quer escrever também a infraestrutura? Siga a [montagem a partir de uma pasta vazia](Montagem%20A%20-%20Onde%20foram%20parar%20os%20centavos.md). Ao voltar, mantenha a pasta que criou e comece no bloco do `export`. O download e a extração a seguir são a alternativa pronta.

Guarde o [pacote de Razão](arquivos/razao.tar.gz) como `razao.tar.gz` em uma pasta vazia. Abra um terminal Bash nesse diretório. Se estiver no Windows, use o Bash do WSL com a integração do Docker habilitada. Separe um editor de texto e Docker com Compose. O SDK e os serviços ficarão nos contêineres. Para construir a bancada pela primeira vez, tenha acesso à internet.

```bash
docker version
docker compose version
docker run --rm --network none --user "$(id -u):$(id -g)" \
  -v "$PWD:/estudo" -w /estudo mcr.microsoft.com/dotnet/sdk:10.0.405 \
  tar xzf razao.tar.gz
```

Com a pasta pronta por qualquer dos dois caminhos, dê um nome à instalação.

```bash
export COMPOSE_PROJECT_NAME=razao_estudo
docker compose build dev
docker compose up -d --wait db
docker compose ps
docker compose run --rm -T dev dotnet --version
```

O Docker baixa a imagem antes da extração. `--network none` deixa o processo de extração sem rede. `--user` mantém os arquivos editáveis pelo seu usuário. `-v` mostra a pasta ao contêiner e `-w` escolhe onde começar. Se escolheu o pacote, extraia uma segunda cópia para consulta e volte à de estudo. Se montou à mão, use o bloco C# de cada aula como referência e crie o arquivo quando a aula pedir que o abra. Tente resolver o exercício antes de consultar a resposta. Repita a definição de `COMPOSE_PROJECT_NAME` quando abrir outro terminal. Use um nome diferente para cada instalação simultânea.

A imagem `dev` traz o SDK 10.0.405. O `Dockerfile` restaura as dependências pelas versões do arquivo de trava. `--wait` espera os serviços com teste de saúde ficarem prontos. Se houver falha, confira `docker compose ps` e o serviço indicado. O código de estudo fica montado para leitura em `/livro`. A compilação acontece em uma pasta temporária.

O serviço `db` usa PostgreSQL 18.7. A conexão de estudo usa Npgsql 10.0.4. A rede interna dispensa senha e não publica portas. O programa recria as tabelas `conta`, `recibo` e `movimento`, a visão `pernas` e usa um papel de teste chamado `conferencia`. Trabalhe apenas no ambiente isolado e com os dados do pacote. Execute uma aula por vez. Nunca conecte esse laboratório a um banco que contenha informações reais.

## Comece pela decisão

Desenhe duas colunas. Na primeira escreva “o que a feira guarda”. Na segunda escreva “a quem ela deve”. No instante da carga, há dez reais no caixa e dez devidos a Rita. Depois da compra, o dinheiro continua na gaveta. Só muda quem tem direito a ele. O acordo do exercício é pagar a barraca no fim do dia.

Em `aulas/01.cs` trabalhe em centavos. Apague por um instante o comprovante da barraca. A tela de Rita ainda dá o valor correto? E a conta da feira inteira?

```csharp
static partial class Razao
{
    public static Task Aula01(bool erro, string[] args)
    {
        long recebido = 1000, compra = 700;
        long vale = recebido - compra;
        long barraca = erro ? 0 : compra;
        Console.WriteLine($"recebido={recebido} vale={vale} barraca={barraca}");
        Exigir(vale == 300 && barraca == 700 && recebido == vale + barraca,
            "explicar os mil centavos");
        return Task.CompletedTask;
    }
}
```

```bash
docker compose run --rm -T dev bash montar 01 erro
docker compose run --rm -T dev bash montar 01 aula
docker compose run --rm -T dev bash validar 01
```

No caminho ruim, o vale mostra 300 e a barraca aparece com zero. A pessoa que confere apenas a tela de Rita aprovaria o resultado. A organização não consegue explicar 700 dos 1.000 centavos que guarda. No caminho recuperado, `1000 = 300 + 700`. Conferimos cada parte e também a relação entre elas.

Em `montar`, veja como são reunidos `Base.cs` e os arquivos de `aulas` até o número escolhido. `partial` permite manter o trabalho anterior na mesma classe. `Entrada.txt` fornece o modelo do programa que chama a aula. `Exigir` acusa um compromisso quebrado com código 42. Execute os exemplos de erro linha a linha em um terminal interativo. Logo após cada um, `echo $?` mostra o código. Confira também a mensagem de `FALHA` que explica o motivo. `validar` exige sucesso, falha pelo motivo previsto e recuperação. Um erro de compilação não satisfaz o teste. Edite um arquivo por vez e guarde os números de dois dígitos.

## Encurte os comandos sem perder a CLI

`run` cria uma execução e `--rm` recolhe o contêiner no fim. `-T` dispensa o terminal interativo. Abra o arquivo `m` que você criou na montagem ou recebeu no pacote. Compare com o bloco a seguir e veja como o primeiro argumento escolhe a tarefa. Conheceremos os comandos específicos quando precisarmos deles.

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
  sql) docker compose exec -T db psql -U postgres -d feirinha -v ON_ERROR_STOP=1 "$@" ;;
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

No terminal do contêiner experimente `pasta=$(mktemp -d)`, `DESTINO="$pasta" bash montar 01 preparar`, `cd "$pasta"` e `dotnet run --no-build -c Release -- aula`. Explore `dotnet build --help`. Saia com `exit` e volte quando quiser com `./m shell`. O conteúdo de `/tmp` se perde ao sair. Para uma alteração permanente use o editor na pasta de estudo. Ao encerrar a sessão, `docker compose down` ou `./m down` preserva os volumes nomeados.

## Faça outra venda

Mude o valor para 250. Antes de executar, atualize sua previsão do vale e da barraca. A regra geral ainda fecha e os valores esperados no teste precisam mudar para 750 e 250. Ao terminar, restaure `aulas/01.cs` pelo bloco C# deste capítulo ou pela cópia separada do pacote e repita `./m aula 01`.

Um programa de pontos também precisa explicar cada transferência. A igualdade que escolhemos depende das regras da nossa feira. Quando houver taxas, repasses e descontos, teremos de dar um lugar a cada parcela. Na próxima aula vamos decidir quais valores conseguem entrar sem perder a menor unidade.

---

[Sumário](Sum%C3%A1rio.md) · [Um centavo não pode desaparecer](02%20-%20Um%20centavo%20n%C3%A3o%20pode%20desaparecer.md)
