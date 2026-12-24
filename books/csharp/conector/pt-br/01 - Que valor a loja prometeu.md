# 1. Que valor a loja prometeu

Separe quatro papeizinhos. Escreva R$ 5,00, R$ 3,00, R$ 2,10 e R$ 0,80. Vire o segundo para baixo. As três compras viradas para cima já foram pagas. A que está de costas ainda espera resposta.

Uma pessoa soma tudo o que os clientes pediram. Outra soma só o dinheiro confirmado. Nenhuma errou a adição. Se ambas escreverem “total” no rodapé, o dono da loja precisará adivinhar o que cada uma mediu.

## Faça o primeiro acordo

Para o caixa de número 7, anote em uma folha o que entregaria à loja. Inclua a unidade, o momento em que uma venda entra na conta e o que acontece quando alguém pede um caixa que não existe. Compare depois com esta proposta.

| Pergunta da loja | Garantia do Conector |
| --- | --- |
| Qual é a identificação deste fechamento? | Um inteiro positivo que identifica o relatório |
| Quanto foi confirmado? | A soma das vendas confirmadas, em centavos de real |
| Onde entram os R$ 3,00 pendentes? | Ficam fora até a confirmação |
| E se não houver relatório com esse número? | O serviço responde 404 |

Para a nossa folha, a resposta esperada é `{"id":7,"totalCentavos":790}`. O nome do campo faz parte da promessa. Um programa procura o nome exato que aprendeu. Não é capaz de concluir sozinho que outro nome talvez queira dizer a mesma coisa.

## Prepare a oficina

Quer escrever também a infraestrutura? Siga a [montagem a partir de uma pasta vazia](Montagem%20A%20-%20Dois%20caixas%20leem%20a%20mesma%20etiqueta.md). Ao voltar, mantenha a pasta que criou e comece no bloco do `export`. O download e a extração a seguir são a alternativa pronta.

Salve o [pacote de estudo](arquivos/conector.tar.gz) como `conector.tar.gz` dentro de uma pasta vazia. Use Bash, no WSL integrado ao Docker se estiver no Windows. Execute na pasta escolhida.

```bash
docker version
docker compose version
docker run --rm --network none --user "$(id -u):$(id -g)" \
  -v "$PWD:/estudo" -w /estudo mcr.microsoft.com/dotnet/sdk:10.0.405 \
  tar xzf conector.tar.gz
```

Com a pasta pronta por qualquer dos dois caminhos, dê um nome à instalação. Anote o nome que aparece no fim do bloco e continue nesse terminal. Para retomar em outro Bash, exporte `COMPOSE_PROJECT_NAME` com o nome anotado. Gere outro para uma pasta nova, pois cópias com o mesmo nome compartilham as tabelas que os exercícios esvaziam.

```bash
sufixo=$(docker run --rm --network none --entrypoint cat mcr.microsoft.com/dotnet/sdk:10.0.405 /proc/sys/kernel/random/uuid) || exit 1
export COMPOSE_PROJECT_NAME="conector-${sufixo:?}"
echo "$COMPOSE_PROJECT_NAME"
```

O Docker obtém a imagem se necessário. A extração roda sem rede. `-v` mostra a pasta atual como `/estudo` dentro do contêiner. `-w` é o ponto de partida e `--user` permite editar o resultado com o usuário do terminal. Guarde para consulta outra cópia do pacote, se o baixou. No percurso manual, use os exemplos completos da página para conferir seu trabalho. Se já salvou `contratos/v1.json` e `m` na Montagem A, confira os dois blocos desta aula sem sobrescrevê-los. Vamos entender as escolhas de cada arquivo. A cada aula, tente construir o método pedido em `aulas/NN.cs` antes de comparar com a solução.

## Do papel a um documento que programas leem

Um contrato descreve a conversa possível entre cliente e serviço. [OpenAPI](https://spec.openapis.org/oas/v3.0.3.html) é uma forma padronizada de escrevê-lo. Em `contratos/v1.json`, comece por `paths`. Cada caminho associa uma pergunta a uma operação. O nome entre chaves indica a parte variável do endereço. O método `get` significa que a loja quer consultar. O parâmetro `id` vem do próprio caminho.

```json
{
  "openapi": "3.0.3",
  "info": {
    "title": "Conector · consulta de caixa",
    "version": "1.0.0"
  },
  "paths": {
    "/v1/relatorios/{id}": {
      "get": {
        "operationId": "consultarFechamento",
        "parameters": [
          {
            "name": "id",
            "in": "path",
            "required": true,
            "schema": {
              "type": "integer",
              "format": "int32",
              "minimum": 1
            }
          }
        ],
        "responses": {
          "200": {
            "description": "Vendas confirmadas no fechamento",
            "content": {
              "application/json": {
                "schema": {
                  "$ref": "#/components/schemas/Fechamento"
                }
              }
            }
          },
          "404": {
            "description": "Relatório ausente"
          }
        }
      }
    }
  },
  "components": {
    "schemas": {
      "Fechamento": {
        "type": "object",
        "required": [
          "id",
          "totalCentavos"
        ],
        "properties": {
          "id": {
            "type": "integer",
            "format": "int32"
          },
          "totalCentavos": {
            "type": "integer",
            "format": "int32",
            "minimum": 0,
            "description": "Vendas confirmadas em centavos de real, sem as pendentes."
          }
        }
      }
    }
  }
}
```

Siga `$ref` como uma seta. A descrição da resposta 200 aponta para o modelo `Fechamento` em `components.schemas`. A lista `required` indica o que precisa vir no objeto. O formato `int32` delimita o inteiro usado pelo cliente antigo. O mínimo zero permite um fechamento sem vendas. A descrição explica uma escolha que o tipo sozinho não consegue expressar.

O campo `openapi` identifica a linguagem usada para descrever o acordo. `info.version` identifica a versão do documento da API. O trecho `v1` no endereço é uma decisão de roteamento do Conector. Trocar um desses números não atualiza os outros por mágica. O contrato que entregamos ao parceiro cobre a **consulta de fechamento**. Outras rotas de exercício, como a preparação de lotes, têm acordos próprios discutidos nos capítulos correspondentes.

## Construa o ambiente e verifique o acordo

```bash
docker compose build dev
docker compose up -d --wait db
docker compose ps
docker compose run --rm -T dev dotnet --version
```

A construção inicial precisa de internet. O `Dockerfile` gera e compila os programas das lojas em ambientes separados. A imagem de trabalho recebe os artefatos e o SDK .NET 10.0.405. O capítulo 3 abre essa construção. Ao alterar um contrato ou os clientes, repita `docker compose build dev`. Os exemplos em C# são lidos diretamente da pasta, montada somente para leitura em `/livro`.

O PostgreSQL persiste no volume da bancada. `--wait` espera o teste de saúde definido no Compose. Não publicamos sua porta. A autenticação de confiança é exclusiva desta rede interna de estudo. Nunca conecte estes exercícios a dados de verdade. O modo de estudo reinicia tabelas ao preparar os ensaios de escrita. Use uma aula de cada vez.

Abra `aulas/01.cs`. Faça a leitura do arquivo avançar da raiz pelas mesmas chaves que percorremos no papel. Retire a indicação de unidade apenas da cópia em memória. Que parte do acordo ainda é válida para o computador?

```csharp
static partial class Conector
{
    const string Rota = "/v1/relatorios/{id}";
    public static Task Aula01(bool erro, string[] args)
    {
        string texto = Arquivo("contratos/v1.json");
        if (erro) texto = texto.Replace("centavos de real", "unidades");
        using var contrato = JsonDocument.Parse(texto);
        var raiz = contrato.RootElement;
        var op = raiz.GetProperty("paths").GetProperty(Rota).GetProperty("get");
        var tipo = raiz.GetProperty("components").GetProperty("schemas").GetProperty("Fechamento");
        var campo = tipo.GetProperty("properties").GetProperty("totalCentavos");
        string regra = campo.GetProperty("description").GetString()!;
        Console.WriteLine($"{op.GetProperty("operationId")} · {regra}");
        Exigir(regra.Contains("centavos de real") && regra.Contains("sem as pendentes"),
                "unidade ausente");
        return Task.CompletedTask;
    }
}
```

```bash
docker compose run --rm -T dev bash montar 01 aula
docker compose run --rm -T dev bash montar 01 erro
echo "$?"
docker compose run --rm -T dev bash validar 01
```

O primeiro comando mostra a operação e a regra. No segundo o arquivo ainda pode ser lido. Nossa verificação adicional acusa `FALHA 01 unidade ausente` e sai com 42. Essa é uma proteção editorial específica. Um texto que contenha essas palavras ainda pode contradizer o caixa. No capítulo 4 confrontaremos o resultado com a conta de verdade.

`montar` reúne `Base.cs`, o projeto, as dependências fixadas e só as aulas até o número escolhido. Os arquivos parciais formam uma única classe. `Entrada.txt` vira o ponto de entrada que chama a etapa correspondente. `validar` exige sucesso, a falha prevista pelo motivo exato e uma recuperação. Uma falha de compilação não vale como contraprova.

## Escreva o atalho

Use `run` quando quiser um novo contêiner. `--rm` remove esse contêiner ao final e `-T` permite executar sem um terminal interativo. Para alternar só a ação, escreva o arquivo `m`. Vamos usar as ações de banco e portal quando formos estudar suas formas completas.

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
  portal) docker compose -f compose.portal.yaml run --rm -T -p 127.0.0.1:5081:5081 portal bash montar 15 aula portal ;;
  up) docker compose up -d --wait db ;;
  down) docker compose down ;;
  sql) docker compose exec -T db psql -U postgres -d relatorios -v ON_ERROR_STOP=1 "$@" ;;
  help) echo './m up | aula NN [argumentos] | erro NN | portal | shell | dotnet [argumentos] | sql [argumentos] | down' ;;
  *) echo 'Use ./m help' >&2;exit 2;;
esac
```

`shift` remove a primeira palavra de ação. As aspas em `"$@"` conservam os argumentos de quem usa o script. Experimente a ferramenta do .NET livremente nos dois formatos.

```bash
chmod +x m
docker compose run --rm -T dev dotnet --list-sdks
./m dotnet --list-sdks
./m up
./m aula 01
./m erro 01
docker compose run --rm dev bash
```

Dentro do terminal, rode `DESTINO=/tmp/meu bash montar 01 preparar`. Entre com `cd /tmp/meu` e use `dotnet run --no-build -c Release -- aula`. Veja também `dotnet build --help`. Saia com `exit`. O atalho seguinte para entrar é `./m shell`. Edite arquivos permanentes na pasta original. Para parar a bancada sem perder o banco use `docker compose down` ou `./m down`. Ao reabrir o terminal, exporte `COMPOSE_PROJECT_NAME` com o nome anotado para reencontrar o mesmo banco.

## Uma unidade que custa caro

Uma transportadora manda `{"peso":750}`. Um parceiro assume gramas e outro, quilogramas. Tornar o campo obrigatório resolveria a disputa?

**Comentário.** Os dois já têm o campo. Defina a unidade, a regra de arredondamento e um exemplo cuja resposta os parceiros consigam calcular sozinhos. O equivalente da balança aqui serão os quatro papéis do início. Vamos colocar o serviço do outro lado da chamada.

---

[Sumário](Sum%C3%A1rio.md) · [Do papel à primeira resposta](02%20-%20Do%20papel%20%C3%A0%20primeira%20resposta.md)
