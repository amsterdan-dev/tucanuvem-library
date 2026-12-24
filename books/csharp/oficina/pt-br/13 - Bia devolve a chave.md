# 13. Bia devolve a chave

Rui volta ao balcão com a ordem.

— O cliente aceitou a versão 2, a garantia cobriu a mesma versão e o reparo está liberado.

Bia aponta para a bancada ocupada.

— Certo. E onde você viu que eu comecei?

A resposta está naquele cartão que cobrimos no segundo capítulo. O nosso sistema pode afirmar a liberação. O início continua fora do modelo. Use essa conversa como ponto de partida para uma revisão com alguém que ainda não viu o código.

## Leia o glossário em voz alta

| Palavra | Quem responde | Onde experimentar |
| --- | --- | --- |
| Escopo | Rui compara serviço e preço | `EscopoTests.ComparaConteudo` |
| Proposta aceita | Orçamentos identifica a versão aceita | `PropostaTests.AlteracaoRealInvalidaAceite` |
| Cobertura autorizada | A garantia informa AUT para a referência | `TraducaoTests.PreservaOrigemERevisao` |
| Ordem liberada | Execução reúne duas origens na mesma edição | `OrdemTests.LiberaUmaVezEmQualquerOrdem` |
| Revisão | O atendimento sincroniza as duas raízes | `RevisaoTests.NaoMisturaVersoes` |
| Recibo | O repositório confirma o fato com a ficha | `ConcorrenciaTests.FalhaAoGravarFatoDesfazMudanca` |
| Cartão | O painel copia uma liberação confirmada | `PainelTests.ReconstroiSomenteLiberacoesConfirmadas` |

Peça a quem está ouvindo que invente um exemplo que torne uma linha falsa. Se alguém disser “a garantia aprovou”, pergunte o que aconteceu com o cliente. Se alguém disser “já foi para a fila”, pergunte de quando é a leitura.

**Arquivo `tests/Checks/MapaTests.cs`**

```csharp
using Execucao;
using Orcamentos;
using Xunit;

public class MapaTests
{
    [Theory]
    [InlineData(typeof(Proposta), "Execucao")]
    [InlineData(typeof(Ordem), "Orcamentos")]
    public void DominioNaoImportaOutroContexto(Type raiz, string vizinho)
    {
        var referencias = raiz.Assembly.GetReferencedAssemblies();
        string[] fora = [vizinho, "Aplicacao", "Dados", "Api", "Microsoft.Data.Sqlite"];
        Assert.DoesNotContain(referencias, r => fora.Contains(r.Name));
        Assert.DoesNotContain(raiz.GetProperties(), p => p.Name == "Aprovado");
    }
}
```

```bash
# Máquina
./m only MapaTests
./m revisoes
./m test
```

Confira duas verificações do mapa e 65 testes no conjunto. A reflexão procura referências compiladas indesejadas e a propriedade pública `Aprovado` nas raízes. Um campo renomeado para `Ok` ainda poderia esconder a mesma ambiguidade. O teste ajuda a lembrar o acordo. A conversa é que descobre quando o acordo deixou de servir.

## Faça o pedido cruzar a rede

O último ensaio tira o SDK do processo que atende às requisições. Vamos compilar em um estágio e copiar só a publicação para uma imagem do runtime do ASP.NET Core. Uma lista restrita de arquivos mantém o banco, os testes e o `.env` da bancada fora do contexto de compilação da aplicação.

**Arquivo `.dockerignore`**

```text
**
!global.json
!src/
src/**
!src/Orcamentos/
!src/Execucao/
!src/Aplicacao/
!src/Dados/
!src/Api/
src/*/**
!src/Orcamentos/*.csproj
!src/Orcamentos/*.cs
!src/Execucao/*.csproj
!src/Execucao/*.cs
!src/Aplicacao/*.csproj
!src/Aplicacao/*.cs
!src/Dados/*.csproj
!src/Dados/*.cs
!src/Api/*.csproj
!src/Api/*.cs
```

**Arquivo `Dockerfile`**

```dockerfile
FROM mcr.microsoft.com/dotnet/sdk:10.0.405 AS build
WORKDIR /work
COPY global.json .
COPY src/Orcamentos/*.csproj src/Orcamentos/
COPY src/Execucao/*.csproj src/Execucao/
COPY src/Aplicacao/*.csproj src/Aplicacao/
COPY src/Dados/*.csproj src/Dados/
COPY src/Api/*.csproj src/Api/
RUN dotnet restore src/Api
COPY src/Orcamentos/*.cs src/Orcamentos/
COPY src/Execucao/*.cs src/Execucao/
COPY src/Aplicacao/*.cs src/Aplicacao/
COPY src/Dados/*.cs src/Dados/
COPY src/Api/*.cs src/Api/
RUN dotnet publish src/Api --no-restore -c Release -o /out

FROM mcr.microsoft.com/dotnet/aspnet:10.0.16
WORKDIR /app
COPY --from=build /out .
USER $APP_UID
ENTRYPOINT ["dotnet", "Api.dll"]
```

`USER $APP_UID` seleciona o usuário sem privilégios da imagem. Sem a configuração da bancada, a API usa um arquivo temporário no próprio container. A rede interna não publica portas. O nome `api` resolve o serviço a partir de `client`. Aqui, usar localhost no cliente procuraria um servidor dentro do próprio cliente.

**Arquivo `compose.rede.yaml`**

```yaml
services:
  api:
    build: .
    environment:
      ASPNETCORE_HTTP_PORTS: 8080
  client:
    build: ./dev
    depends_on: [api]
    volumes:
      - ./scripts/rede.sh:/proof/rede.sh:ro
    command: ["bash", "/proof/rede.sh"]
networks:
  default:
    internal: true
```

Na bancada, cada chamada a `ficha` abre uma consulta nova. Faça uma previsão para as quatro leituras, logo depois da revisão, das recusas iniciais, da tentativa com caractere nulo e da tentativa de trocar o serviço após a liberação. A revisão muda o preço. As mensagens rejeitadas e a tentativa de alterar uma ordem já liberada devem preservar o mesmo tensor e os R$ 185,00. Com apenas o número da versão, um erro que gravasse o serviço e esquecesse o preço passaria despercebido.

**Arquivo `scripts/rede.sh`**

```bash
#!/usr/bin/env bash
set -euo pipefail
base=http://api:8080
curl -fsS --retry 15 --retry-delay 1 --retry-connrefused --max-time 5 "$base/pronto" |
    jq -e '.servico == "oficina"'

post() {
    local url=$1 expected=$2 body=${3:-} code
    code=$(curl -sS --max-time 8 -H 'Content-Type: application/json' \
        -o /tmp/reply -w '%{http_code}' -d "$body" "$base$url")
    echo "$url $code"
    test "$code" = "$expected"
}

post /atendimentos 201 '{"servico":"Correia","centavos":18000}'
id=$(jq -er .id /tmp/reply)
path=/atendimentos/$id
old=$(jq -nc --arg id "$id" '{referencia:$id,edicao:1,codigo:"AUT"}')
new=$(jq -nc --arg id "$id" '{referencia:$id,edicao:2,codigo:"AUT"}')
post "$path/pareceres" 200 "$old"
post "$path/revisoes" 200 '{"versao":1,"servico":"Tensor","centavos":18500}'
ficha() {
    curl -fsS --max-time 8 "$base$path" |
        jq -e --arg id "$id" '.id==$id and .servico=="Tensor" and .centavos==18500 and .versao==2'
}
ficha
post "$path/aceites" 400 '{}'
post "$path/revisoes" 400 '{"versao":0,"servico":"Bomba","centavos":40000}'
post "$path/pareceres" 409 "$old"
post "$path/aceites" 409 '{"versao":1}'
ficha
post "$path/aceites" 200 '{"versao":2}'
jq -e '.aceita and (.coberta | not) and (.liberada | not)' /tmp/reply
post "$path/revisoes" 400 '{"versao":2,"servico":"Correia\u0000 e tensor","centavos":18500}'
ficha
curl -fsS --max-time 8 "$base$path" |
    jq -e '.aceita and (.coberta | not) and (.liberada | not)'
post "$path/pareceres" 200 "$new"
post "$path/pareceres" 200 "$new"
jq -e '.liberada and .versao == 2' /tmp/reply
post "$path/revisoes" 409 '{"versao":2,"servico":"Filtro","centavos":4200}'
ficha
curl -fsS --max-time 8 "$base/painel" | jq -e 'length == 0'
post /painel/atualizacoes 200
jq -e '.novos == 1' /tmp/reply
post /painel/atualizacoes 200
jq -e '.novos == 0' /tmp/reply
curl -fsS --max-time 8 "$base/painel" |
    jq -e --arg id "$id" 'length == 1 and .[0].ordem == $id and .[0].versao == 2'
echo 'Somente a versão 2 foi liberada, uma vez.'
```

No pedido de revisão depois do aceite, as aspas simples conservam a sequência `\u0000` no texto enviado. Quem a transforma em um caractere é o leitor JSON no servidor. Antes de enviar a cobertura, o cliente confirma o serviço, o preço, a versão e a presença do aceite anterior.

O cliente espera a prontidão porque iniciar o processo ainda não garante resposta HTTP. `post` captura também os erros esperados. Um 409 da edição antiga faz parte da história. O verificador confere o código e continua. As expressões `jq -e` encerram o ensaio se os dados contradisserem o combinado.

Execute a partir da raiz. O bloco gera um nome exclusivo para separar este laboratório de outros que estejam rodando na mesma máquina.

```bash
# Máquina
(
  set -eu
  id=$(docker run --rm --network none --entrypoint cat mcr.microsoft.com/dotnet/sdk:10.0.405 /proc/sys/kernel/random/uuid)
  project="oficina-ensaio-${id:?}"
  echo "Ensaio $project"
  trap 'docker compose -p "$project" -f compose.rede.yaml down --volumes --rmi local' EXIT
  docker compose -p "$project" -f compose.rede.yaml up --build --abort-on-container-exit --exit-code-from client
)
```

`-p` separa os recursos e `-f` escolhe o arquivo. A saída de `client` encerra a execução conjunta e determina o resultado. Espere “Somente a versão 2 foi liberada, uma vez.” e código zero. Os parênteses isolam o ensaio. O `trap` remove os containers, a rede, os volumes do ensaio e as imagens locais sem etiqueta personalizada mesmo se o cliente falhar.

## Torne a prova repetível

**Em `m`, substitua**

```bash
        dev dotnet test --project tests/Checks --filter-class "$1" --minimum-expected-tests 1 ;;
    watch) fixed "$@"; dev dotnet watch --project src/Api run --no-launch-profile -- --urls http://0.0.0.0:5560 ;;
    revisoes) fixed "$@"; dev dotnet test --project tests/Checks --filter-class RevisaoTests --output Detailed --minimum-expected-tests 5 ;;
    help|-h|--help)
```

**Por**

```bash
        dev dotnet test --project tests/Checks --filter-class "$1" --minimum-expected-tests 1 ;;
    watch) fixed "$@"; dev dotnet watch --project src/Api run --no-launch-profile -- --urls http://0.0.0.0:5560 ;;
    wire) fixed "$@"
        id=$(docker run --rm --network none --entrypoint cat mcr.microsoft.com/dotnet/sdk:10.0.405 /proc/sys/kernel/random/uuid)
        project="oficina-rede-${id:?}"
        echo "Ensaio $project" >&2
        lab() { docker compose -p "$project" -f compose.rede.yaml "$@"; }
        trap 'lab down --volumes --rmi local' EXIT
        lab up --build --abort-on-container-exit --exit-code-from client ;;
    revisoes) fixed "$@"; dev dotnet test --project tests/Checks --filter-class RevisaoTests --output Detailed --minimum-expected-tests 5 ;;
    help|-h|--help)
```

**Em `m`, substitua**

```bash
  revisoes            Mostrar os cinco casos de revisão em detalhe
  watch               Rodar a API com recarga na porta interna 5560
HELP
        ;;
```

**Por**

```bash
  revisoes            Mostrar os cinco casos de revisão em detalhe
  watch               Rodar a API com recarga na porta interna 5560
  wire                Verificar a oficina na imagem Release
HELP
        ;;
```

O atalho usa um identificador aleatório novo a cada execução e pede a limpeza ao sair. Em caso de interrupção abrupta, confira `docker compose ls` antes de limpar um ensaio pelo nome. A bancada de estudo tem vida independente.

```bash
# Máquina
./m help
./m wire
```

Use a bancada ainda ligada para o último exercício.

## Exercício · A garantia mudou o contrato

Experimente acrescentar `public bool Aprovado => Aceita;` à proposta. Rode `./m only MapaTests` e retire a propriedade. Depois mova um cartão novo para a parede. “Cobertura revogada” caiu entre “Reparo liberado” e “Reparo iniciado”. Quem pode decidir agora?

**Resposta comentada.** O teste acusa o nome ambíguo. A segunda parte exige uma decisão do negócio. Uma proposta para Bia avaliar seria exigir nova consulta no início, registrar o instante do início e bloquear uma ordem revogada que ainda aguarda bancada. O painel poderia estar atrasado. A confirmação teria de ocorrer onde a decisão é tomada.

Antes de implementar, pergunte se a revogação vale pela hora de emissão ou de recebimento e quem assume o custo de um reparo em curso. Reabrir uma ordem também mudaria a chave do recibo e o significado de um cartão. O programa construído aqui encerra o fluxo na primeira liberação. Esse limite agora tem nome, exemplo e teste.

## Registre sua decisão

Em quatro linhas, descreva o risco de aceitar a revogação, escolha quem deve decidir o início, indique um exemplo que sustenta a escolha e diga o que faria você mudar de ideia. Mostre a resposta a outra pessoa e peça que ela tente iniciar indevidamente um reparo no seu desenho.

Confira mais uma vez a suíte e pare a bancada.

```bash
# Máquina
./m test
./m down
```

`./m down` preserva o volume. Para voltar, rode `./m up` e `./m watch` com o nome de projeto original. Só se quiser descartar **o banco fictício e o cache** dessa bancada, confirme o projeto e use `docker compose down --volumes`.

Para revisar as escolhas, retome os capítulos 1 a 6 e 12 de *Learning Domain-Driven Design*, de Vlad Khononov, se tiver acesso ao livro. Leve o mapa da oficina e tente redesenhá-lo supondo que a garantia passe a administrar também os orçamentos.

[Voltar ao sumário](Sum%C3%A1rio.md)
