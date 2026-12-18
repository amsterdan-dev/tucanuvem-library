# 2. A porta certa no lugar errado

O colega de plantão mostra um indicador verde. Ele acabou de consultar o servidor e viu `dev`. Do caixa da oficina, a requisição expira. Os dois estão dizendo a verdade?

Desenhe duas caixas. Dentro de uma escreva **api** e, dentro da outra, **dev**. Anote `127.0.0.1` nas duas. Essa duplicação vai explicar como uma equipe consegue aprovar uma versão que ninguém alcança.

## Uma pergunta que atravessa a rede

Até agora a pergunta sobre a versão era feita ao próprio executável. Vamos manter essa função e acrescentar outra. Um cliente vai pedir a identificação a um servidor em execução. O argumento `origem` deve ser um endereço HTTP completo da nossa bancada, sem barra final. Use somente os destinos locais deste exercício.

**Arquivo `Virada/Sonda.cs`**

```csharp
static class Sonda
{
    public static async Task<int> Conferir(string origem, string esperada)
    {
        using var http = new HttpClient { Timeout = TimeSpan.FromSeconds(3) };
        try
        {
            var versao = await http.GetStringAsync($"{origem}/versao");
            Console.WriteLine($"esperada={esperada} recebida={versao}");
            return versao == esperada ? 0 : 13;
        }
        catch (Exception e) when (e is HttpRequestException or TaskCanceledException)
        {
            Console.Error.WriteLine($"Falha em /versao: {e.GetType().Name}");
            return 12;
        }
    }
}
```

**Em `Virada/Program.cs`, substitua**

```csharp
Console.Error.WriteLine("Uso: versao valor | servir");
```

**Por**

```csharp
if (args is ["conferir", var origem, var alvo])
    return await Sonda.Conferir(origem, alvo);

Console.Error.WriteLine("Uso: versao valor | servir | conferir origem alvo");
```

Observe as três saídas. O cliente devolve zero quando leu o valor esperado, 13 quando leu outro valor e 12 quando não conseguiu concluir a consulta com sucesso. `GetStringAsync` também lança `HttpRequestException` diante de um status de erro. Por isso o retorno 12, sozinho, não prova falha de DNS nem conexão recusada. Para separar as causas, olhe o destino e compare uma requisição de controle.

Por que três segundos? Queremos limitar o tempo gasto em um ensaio de bancada. Em produção mediríamos a distribuição das latências e reservaríamos tempo para detectar e tratar a falha. Repetir uma operação de três segundos cinco vezes em sequência pode esgotar o prazo do caixa. Neste primeiro cliente a operação ocorre uma vez e o processo termina. Em uma aplicação que solicita a cada pedido, a gestão das conexões teria outro ciclo de vida.

## Da compilação à pasta de execução

```bash
# Máquina A
docker compose run --rm -T dev dotnet publish Virada -c Release -o /work/saida
```

O SDK reúne o executável gerenciado, referências e arquivos de configuração em `/work/saida`. O diretório montado transforma essa saída em `./saida` na máquina. A publicação aqui prepara arquivos. Eles ainda não receberam tráfego. A seguir vamos montar a pasta para leitura na imagem que só precisa do runtime do ASP.NET Core.

**Em `compose.yaml`, substitua**

```yaml
      DOTNET_USE_POLLING_FILE_WATCHER: "1"
```

**Por**

```yaml
      DOTNET_USE_POLLING_FILE_WATCHER: "1"
  api:
    image: mcr.microsoft.com/dotnet/aspnet:10.0.16
    user: "1654:1654"
    working_dir: /app
    volumes:
      - ./saida:/app:ro
    command: ["dotnet", "Virada.dll", "servir"]
    healthcheck:
      test: ["CMD", "dotnet", "Virada.dll", "conferir", "http://127.0.0.1:8080", "dev"]
      interval: 4s
      timeout: 5s
      retries: 5
```

Leia a indentação. Os serviços `dev` e `api` são vizinhos dentro de `services`. Ambos veem os mesmos arquivos em caminhos diferentes. O segundo inicia como usuário sem privilégios e usa `/app` como diretório corrente. O servidor ouve em `0.0.0.0:8080`, que inclui o loopback e a interface da rede privada no contêiner. `0.0.0.0` é um endereço para configurar a escuta. Escolha um destino concreto ao se conectar.

```bash
# Máquina A
docker compose config -q
docker compose up -d --force-recreate --wait --wait-timeout 45 api
docker compose ps
```

`config -q` valida a configuração sem despejá-la no terminal. `--force-recreate` faz o processo reler arquivos que podem ter mudado no diretório montado. `--wait` espera o estado saudável definido pela própria verificação. O limite externo de 45 segundos evita uma espera indefinida. Em `ps` procure `healthy`. Nenhuma porta precisa ser publicada na máquina. A coluna de portas pode listar uma porta interna sem um encaminhamento para o computador.

## Quem fez a pergunta?

O Docker executou a verificação **dentro de api**. Aposte no código de saída ao repetir a mesma pergunta em **dev**. Faça as três tentativas, inclusive as duas que vão falhar. Rode cada linha no terminal interativo e leia `$?` imediatamente.

```bash
# Máquina A
docker compose run --rm -T dev dotnet /work/saida/Virada.dll conferir http://127.0.0.1:8080 dev
echo "$?"
docker compose run --rm -T dev dotnet /work/saida/Virada.dll conferir http://api:8080 rc1
echo "$?"
docker compose run --rm -T dev dotnet /work/saida/Virada.dll conferir http://api:8080 dev
echo "$?"
```

```text
Falha em /versao: HttpRequestException
12
esperada=rc1 recebida=dev
13
esperada=dev recebida=dev
0
```

O primeiro pedido deu a volta dentro da caixa errada. O segundo usou o nome que o DNS do Compose conhece, alcançou o servidor e recusou a revisão. O último acertou os dois. Seu terminal dispara um cliente em um novo contêiner a cada tentativa. Abrir `http://api:8080` no navegador do computador introduziria uma terceira origem, fora da rede do Compose.

| Ponto de observação | Destino | O que um sucesso comprova |
| --- | --- | --- |
| Verificação de api | 127.0.0.1 | O próprio serviço responde à rota de versão |
| Cliente em dev | api | Há resolução e comunicação entre serviços naquele instante |
| Caixa da oficina | Nome público | Ainda precisamos de uma entrada para essa rede |

Se aparecer 12 em todas, confira `docker compose ps` e rode `docker compose logs --tail 20 api`. Procure a linha de escuta. Depois confira se o cliente usa o mesmo projeto Compose. Dois projetos com o mesmo arquivo podem ter redes separadas. Se encontrar 13 quando esperava sucesso, compare o valor recebido com a compilação publicada e recrie o servidor. Evite a tentação de simplesmente mudar a expectativa.

## Encurte depois de observar

**Em `m`, substitua**

```bash
  help) echo "versao | servir | dotnet | shell | down" ;;
```

**Por**

```bash
  help) echo "versao | servir | publicar | subir | conferir | dotnet | shell | down" ;;
  publicar) dev dotnet publish Virada -c Release -o /work/saida ;;
  subir) exec docker compose up -d --force-recreate --wait --wait-timeout 45 api ;;
  conferir) dev dotnet /work/saida/Virada.dll conferir "$@" ;;
```

```bash
# Máquina A
docker compose stop api
./m publicar
./m subir
./m conferir http://127.0.0.1:8080 dev
echo "$?"
./m conferir http://api:8080 rc1
echo "$?"
./m conferir http://api:8080 dev
echo "$?"
./m down
```

Pare o servidor antes de substituir os arquivos. A montagem somente para leitura limita o que o processo da API pode fazer. O SDK ainda pode escrever do outro lado. Atualizar uma pasta em uso permite que o processo enxergue uma mistura de revisões. No capítulo 5 vamos empacotar o conjunto inteiro, para que a troca aconteça entre imagens.

## Sua vez

Um colega limita a escuta a `127.0.0.1:8080` para proteger a aplicação. Que indicador pode continuar verde? Que comando detectaria o problema? Pense também no que mudaria se publicássemos uma porta na máquina.

### Depois da tentativa

A verificação de `api` continuaria alcançando o loopback. `./m conferir http://api:8080 dev` falharia pela interface da rede. Encaminhar uma porta até essa interface não amplia a escuta do servidor. Se o requisito é limitar o acesso, separe quem pode entrar na rede de quais interfaces o processo atende. Ainda resta outra armadilha. Uma resposta de versão correta consegue garantir que Bia gravará sua reserva?

Leia os [endereços de escuta do Kestrel](https://learn.microsoft.com/en-us/aspnet/core/fundamentals/servers/kestrel/endpoints?view=aspnetcore-10.0) junto da [rede do Compose](https://docs.docker.com/compose/how-tos/networking/) e das [condições de saúde dos serviços](https://docs.docker.com/reference/compose-file/services/). Em cada documento, identifique de qual das duas caixas ele trata.

[Voltar ao sumário](Sum%C3%A1rio.md)
