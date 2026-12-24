# 13. O preço que sobreviveu à restauração

O incidente de desempenho acabou. A equipe respira até que alguém abre uma venda de teste. O terceiro produto da segunda loja custa 99.999 centavos. O endpoint devolve 200 em menos de 150 ms. Tanto `/vivo` quanto `/pronto` passam.

O que Bia precisa apresentar para autorizar a volta do tráfego?

## Faça uma prova que consiga reprovar

A sonda curta verifica se o esquema permite uma leitura. A conferência a seguir percorre as duas lojas pelo HTTP e compara os cinco códigos, preços, posições e revisões. Estes valores pertencem ao conjunto fixo de treinamento. Em produção, escolha uma fonte de referência autorizada e atual. Preços reais mudam.

**Arquivo `src/Api/Conferencia.cs`**

```csharp
using System.Net.Http.Json;

public static class Conferencia
{
    public static bool Confere(int loja, Item[]? itens) =>
        itens is { Length: 5 } &&
        itens.SequenceEqual(Enumerable.Range(1, 5)
            .Select(i => new Item(i, loja * 1000 + i)
            {
                Revisao = (loja, i) switch { (1, 2) => 4, (1, 4) => 7, _ => 1 }
            }));

    public static async Task<int> Executar()
    {
        using var http = new HttpClient
        {
            BaseAddress = new Uri("http://localhost:8080/"), Timeout = TimeSpan.FromSeconds(5)
        };
        foreach (int loja in new[] { 1, 2 })
        {
            var itens = await http.GetFromJsonAsync<Item[]>($"busca/{loja}");
            if (!Confere(loja, itens)) return 3;
        }
        return 0;
    }
}
```

O mesmo executável terá uma segunda entrada. Ao receber `conferir`, ele age como cliente dentro do contêiner da API e termina. O servidor já está ativo em outro processo no mesmo contêiner. Reservamos o código 3 para divergência de conteúdo.

**Em `src/Api/Program.cs`, substitua**

```csharp
using OpenTelemetry.Metrics;
using OpenTelemetry.Trace;

var builder = WebApplication.CreateBuilder(args);
```

**Por**

```csharp
using OpenTelemetry.Metrics;
using OpenTelemetry.Trace;

if (args is ["conferir"])
{
    Environment.ExitCode = await Conferencia.Executar();
    return;
}

var builder = WebApplication.CreateBuilder(args);
```

**Arquivo `tests/Checks/ConferenciaTests.cs`**

```csharp
using Xunit;

public class ConferenciaTests
{
    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    public async Task DetectaDano(int loja)
    {
        var itens = (await new Amostra().Ler(loja, TestContext.Current.CancellationToken))
            .Select(p => p with { Revisao = 1 }).ToArray();
        if (loja == 1)
        {
            Assert.False(Conferencia.Confere(loja, itens));
            itens[1] = itens[1] with { Revisao = 4 };
            itens[3] = itens[3] with { Revisao = 7 };
        }
        Assert.True(Conferencia.Confere(loja, itens));
        Assert.False(Conferencia.Confere(loja, itens.Reverse().ToArray()));
        Assert.False(Conferencia.Confere(loja, itens[..4]));
        var original = itens[2];
        itens[2] = original with { Codigo = 30 };
        Assert.False(Conferencia.Confere(loja, itens));
        itens[2] = original with { Revisao = 9 };
        Assert.False(Conferencia.Confere(loja, itens));
        itens[2] = original with { Centavos = 99999 };
        Assert.False(Conferencia.Confere(loja, itens));
    }

    [Fact]
    public void RejeitaVersaoAntiga()
    {
        var antigos = Enumerable.Range(1, 5).Select(i => new Item(i, 1000 + i)).ToArray();
        Assert.False(Conferencia.Confere(1, antigos));
    }
}
```

```bash
# Máquina
./m only ConferenciaTests
./m test
```

Espere 46 casos. A conferência da loja 1 depende das duas revisões distintas preparadas na bancada de rede do capítulo 12. A loja 2 ainda tem revisão 1 em todos os produtos. O teste entrega primeiro uma resposta com cinco revisões iguais para a loja 1. Confira por que a mesma sequência de revisões serve à loja 2 e precisa ser recusada na loja 1. Recuse a sequência invertida, a página curta e o formato antigo. Depois parta sempre do terceiro item original. Troque só o código, só a revisão e só o preço, em três ensaios separados. Por que inverter a página inteira não basta? Se a conferência ignorasse o código, a inversão também trocaria os preços de lugar. A falha esconderia a omissão. Se você ordenar o vetor recebido antes de compará-lo, o caso de ordem incorreta deixa de ser detectado. Experimente e restaure.

## Restaure ao lado do original

O ensaio usa o banco descartável de `compose.rede.yaml`. Mantenha a bancada de estudo separada. A variável `BANCO_ALVO` permite redirecionar a API sem apagar a base danificada.

**Em `compose.rede.yaml`, substitua**

```yaml
      ASPNETCORE_HTTP_PORTS: "8080"
      BANCO_CHAVE: ${BANCO_CHAVE:-}
      Dados: vitrine
      Nova: ${NOVA:-false}
      Cache: "off"
```

**Por**

```yaml
      ASPNETCORE_HTTP_PORTS: "8080"
      BANCO_CHAVE: ${BANCO_CHAVE:-}
      Dados: ${BANCO_ALVO:-vitrine}
      Nova: ${NOVA:-false}
      Cache: "off"
```

Com a configuração nova e saudável, o roteiro gera uma impressão SHA-256 das linhas ordenadas e usa [pg_dump e pg_restore](https://www.postgresql.org/docs/current/backup-dump.html) em formato de arquivo personalizado. Não há gravações concorrentes entre as duas operações. Depois do backup, o ensaio corrompe uma linha. Exigimos mudança de hash e código 3 antes de aceitar a recuperação.

Por que guardar cada resumo em uma variável antes de comparar? Imagine que a consulta falhe e o programa seguinte calcule o hash de uma entrada vazia. Se compararmos diretamente dentro de `test`, o resultado diferente pode parecer prova de dano. Com `pipefail`, a falha da consulta chega à atribuição. Com `set -e`, a execução para nessa linha. Só com a leitura concluída faz sentido decidir se os dados mudaram.

**Em `scripts/rede.sh`, substitua**

```bash
BANCO_CHAVE=$(docker run --rm --network none mcr.microsoft.com/dotnet/sdk:10.0.405 cat /proc/sys/kernel/random/uuid)
export BANCO_CHAVE
lab() { docker compose -f compose.rede.yaml "$@"; }
```

**Por**

```bash
BANCO_CHAVE=$(docker run --rm --network none mcr.microsoft.com/dotnet/sdk:10.0.405 cat /proc/sys/kernel/random/uuid)
export BANCO_CHAVE
export BANCO_ALVO=vitrine
lab() { docker compose -f compose.rede.yaml "$@"; }
```

**Em `scripts/rede.sh`, substitua**

```bash
formato '. == [range(1;6) as $i | {codigo:$i,centavos:(1000+$i),revisao:([1,4,1,7,1][$i-1])}]'
medir 0
id=$(lab ps -q api)
lab stop api
```

**Por**

```bash
formato '. == [range(1;6) as $i | {codigo:$i,centavos:(1000+$i),revisao:([1,4,1,7,1][$i-1])}]'
medir 0
resumo() {
    lab exec -T db psql -X -v ON_ERROR_STOP=1 -U aluno -d "$1" \
        -c 'COPY (SELECT * FROM produto ORDER BY loja,codigo) TO STDOUT' |
        lab exec -T db sha256sum
}
verificar() { lab exec -T api dotnet Api.dll conferir; }
verificar
antes=$(resumo vitrine)
lab exec -T db pg_dump -U aluno -d vitrine -Fc -f /tmp/seguro.dump
sql -c 'UPDATE produto SET centavos=99999 WHERE loja=2 AND codigo=3'
danificado=$(resumo vitrine)
test "$danificado" != "$antes"
rc=0
verificar || rc=$?
test "$rc" = 3
lab exec -T db createdb -U aluno recuperada
lab exec -T db pg_restore -U aluno --exit-on-error --single-transaction \
    -d recuperada /tmp/seguro.dump
restaurado=$(resumo recuperada)
test "$restaurado" = "$antes"
export BANCO_ALVO=recuperada
implantar true true
verificar
medir 0
echo "Dados restaurados e preços conferidos."
id=$(lab ps -q api)
lab stop api
```

A restauração usa outra base e uma única transação. Comparamos a tabela completa antes de mudar o alvo. Em seguida, recriamos a API com cache desligado, verificamos o conteúdo e repetimos a carga. O arquivo de backup mora no próprio contêiner durante este ensaio. Ele serve para praticar a recuperação de um erro lógico. Não sobreviveria à perda do ambiente.

```bash
# Máquina
./m wire
```

Procure quatro linhas `VITRINE`. A primeira reproduz a candidata lenta. As demais representam o recuo, a candidata corrigida e o banco restaurado. Espere `UPDATE 1`, “Dados restaurados e preços conferidos.” e “Ensaio concluído.”. A rotina limpa o projeto de ensaio, inclusive em caso de falha.

## A ficha do incidente

Na execução de referência, usamos Linux amd64, Intel Core i5-1235U, Docker com 12 CPUs lógicas disponíveis e cerca de 7,5 GiB de memória. A API Release tinha uma CPU e 384 MiB. O PostgreSQL, a sonda e o k6 dividiam a máquina. Cada rodada teve 50 buscas medidas, cinco por segundo, com o cache desligado. Antes de iniciar o k6, `implantar` aquece os dois caminhos com uma busca em cada loja. Nas três primeiras rodadas, `formato` ainda consulta a loja 1. Na última, `verificar` confere as duas lojas depois da restauração. São três, três, três e quatro buscas prévias. Nenhuma entra nas 50 amostras de sua rodada.

| Estado | Média | p95 | Boas | Corretas |
| --- | ---: | ---: | ---: | ---: |
| Candidata lenta | 124,42 ms | 1.207,55 ms | 45 | 50 |
| Após o recuo | 16,08 ms | 124,55 ms | 50 | 50 |
| Candidata corrigida | 15,54 ms | 122,55 ms | 50 | 50 |
| Após restaurar | 15,90 ms | 124,55 ms | 50 | 50 |

Os números descrevem uma rodada com espera simulada e sem iterações perdidas. A evidência mais útil para explicar a melhora é a combinação de menos chamadas ao estoque, preços preservados e a mesma demanda. Tempos absolutos de outra máquina podem variar.

## Procedimento de plantão

1. **Delimite o incidente.** Registre hora, revisão, volume, loja, taxa de recusas, respostas incorretas e percentis. Separe queda de prontidão, saturação e preço divergente. Não exponha credenciais ou dados pessoais nos registros.
2. **Reproduza em isolamento.** Com a pasta final, use `./m up`, `./m test` e `./m wire`. Confira os quatro resultados e o código final. Não execute a atualização de dano no banco de estudo ou em produção.
3. **Localize a demora.** Compare `banco.abrir`, `banco.ler` e `estoque.consultar`. Se reaparecerem dez viagens, compare a configuração `Lote` com a última estável. Se houver recusas, investigue o limite de requisições antes de aumentar o pool.
4. **Contenha o risco.** Suspenda a promoção se faltar amostra, houver erro de conteúdo ou a candidata exceder o limite. Reative a configuração conhecida e preserve o esquema compatível. Se o preço estiver errado na própria origem, interrompa o caminho afetado e preserve o estado para investigação.
5. **Verifique antes de reabrir.** Em incidente de dados, restaure em outro destino. Compare as linhas com uma referência confiável e reconcilie escritas posteriores. Confira a revisão, os preços, a prontidão, as perdas do gerador e a latência com o mesmo perfil. Se algo divergir, mantenha a promoção suspensa.
6. **Registre a decisão.** Guarde horários, ambiente, resultados, hipótese descartada e responsável por acompanhar a recuperação. Pare a bancada de estudo com `./m down`.

**Decisão final.** Um backup feito às 9h é íntegro. O incidente começou às 9h20. Houve 300 alterações legítimas nesse intervalo. Em quatro linhas, decida se redirecionaria a aplicação agora. Que evidência faltou e o que faria você mudar de ideia?

**Resposta comentada.** Eu manteria a base recuperada isolada. O hash comprova o conteúdo das nove, anterior às 300 alterações. Precisaria medir a perda tolerável de dados e o tempo de recuperação acordado, recuperar ou reconciliar as alterações e repetir a conferência. Só então autorizaria a troca. O plantão termina quando a equipe sabe que informação está servindo e tem evidência para sustentar a decisão.

## Uma restauração que parece ter dado certo

A consulta já estava guardada antes da troca de banco. Depois da troca, a API devolveu exatamente o preço esperado. Você tem evidência de que ela leu a base recuperada?

**Resposta comentada.** A mesma resposta caberia em dois cenários. A consulta chegou ao banco correto ou a cópia antiga respondeu sozinha. Localize no roteiro a comparação direta das linhas e a chamada com cache desligado. Confira ainda o alvo do processo. Acertar um preço, por si só, não identifica a fonte.

[Voltar ao sumário](Sum%C3%A1rio.md)
