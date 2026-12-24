# 15. A virada das seis

São 17h59. Bia espera o último horário de sábado. Desta vez você tem uma imagem, uma candidata atrás da porta e um critério de parada. Antes de liberar a mudança, escreva três linhas no seu diário de plantão. Em que condição você aumenta a exposição? O que aciona o recuo? Como vai demonstrar que nenhuma reserva aceita desapareceu?

## Duas fontes de evidência

A prova final usa uma oficina nova por execução. Ela tem dois fluxos em paralelo.

| Fluxo | Pedidos | Função |
| --- | --- | --- |
| Carga contínua | Ivo e Ana, em pares sucessivos | Atravessar preparação, exposição e decisão |
| Amostra | Bia e Caio, dez pares com horários distintos | Comparar controle e piloto durante a exposição |

Os fluxos ocupam dias diferentes para evitar conflitos entre os próprios instrumentos. O capítulo 3 já estabeleceu o comportamento da última vaga. Agora a pergunta é se a troca consegue preservar os pedidos que pode aceitar. No fim, volte a executar a disputa original pelo endereço HTTPS.

A prova simula um incidente conhecido. Uma flag faz a candidata devolver 503 **antes** de gravar. É diferente da resposta 502 do capítulo 14. Naquele caso o banco já tinha confirmado a reserva. Não use o código de status como regra universal para decidir se houve gravação.

## A regra cabe em um teste pequeno

**Em `Virada/Amostra.cs`, substitua**

```csharp
        req.Headers.Add("X-Grupo", grupo);
        using var r = await http.SendAsync(req);
        string cor = r.Headers.GetValues("X-Balcao").Single();
        if (r.IsSuccessStatusCode && await r.Content.ReadFromJsonAsync<Pedido>() != p)
            throw new InvalidOperationException("Recibo divergente");
        Console.WriteLine($"PEDIDO {p.Id} {p.Cliente} {p.Horario:O} {cor} {(int)r.StatusCode}");
        return (cor, (int)r.StatusCode);
    }

    public static async Task<int> Medir(int n, Guid oficina)
    {
        if (n is < 10 or > 100) return 22;
        using var http = new HttpClient { Timeout = TimeSpan.FromSeconds(6) };
        int controle = 0, piloto = 0;
        var inicio = new DateTimeOffset(2030, 1, 5, 12, 0, 0, TimeSpan.Zero);
        Console.WriteLine($"oficina={oficina}");
        for (int i = 0; i < n; i++)
        {
            var a = new Pedido(oficina, Guid.NewGuid(), "Bia", inicio.AddMinutes(2 * i));
            var b = new Pedido(oficina, Guid.NewGuid(), "Caio", a.Horario.AddMinutes(1));
            var par = await Task.WhenAll(Enviar(http, a, "controle"), Enviar(http, b, "piloto"));
            if (par[0].Cor != "azul" || par[1].Cor != "verde") return 22;
            if (par[0].Status != 201) controle++;
            if (par[1].Status != 201) piloto++;
        }
        Console.WriteLine($"controle={controle}/{n} piloto={piloto}/{n}");
        if (controle != 0) return 22;
```

**Por**

```csharp
        req.Headers.ConnectionClose = true;
        req.Headers.Add("X-Grupo", grupo);
        Console.WriteLine($"TENTATIVA {p.Id} {p.Cliente} {p.Horario:O}");
        using var r = await http.SendAsync(req);
        string cor = r.Headers.GetValues("X-Balcao").Single();
        if (r.IsSuccessStatusCode && await r.Content.ReadFromJsonAsync<Pedido>() != p)
            throw new InvalidOperationException("Recibo divergente");
        Console.WriteLine($"PEDIDO {p.Id} {p.Cliente} {p.Horario:O} {cor} {(int)r.StatusCode}");
        return (cor, (int)r.StatusCode);
    }

    public static async Task<int> Medir(int n, Guid oficina)
    {
        if (n is < 10 or > 100) return 22;
        using var http = new HttpClient { Timeout = TimeSpan.FromSeconds(6) };
        int controle = 0, piloto = 0;
        var inicio = new DateTimeOffset(2030, 1, 5, 12, 0, 0, TimeSpan.Zero);
        Console.WriteLine($"oficina={oficina}");
        for (int i = 0; i < n; i++)
        {
            var a = new Pedido(oficina, Guid.NewGuid(), "Bia", inicio.AddMinutes(2 * i));
            var b = new Pedido(oficina, Guid.NewGuid(), "Caio", a.Horario.AddMinutes(1));
            var par = await Task.WhenAll(Enviar(http, a, "controle"), Enviar(http, b, "piloto"));
            if (par[0].Cor != "azul" || par[1].Cor != "verde") return 22;
            if (par[0].Status != 201) controle++;
            if (par[1].Status != 201) piloto++;
        }
        Console.WriteLine($"controle={controle}/{n} piloto={piloto}/{n}");
        return Decidir(n, controle, piloto);
    }

    public static int Decidir(int n, int controle, int piloto)
    {
        if (n is < 10 or > 100 || controle != 0 || piloto < 0 || piloto > n) return 22;
```

Uma conexão por pedido facilita observar quem recebe o próximo acesso depois da recarga. Isso altera o custo de conexão. Nosso gerador é uma prova funcional sob tráfego contínuo de baixa intensidade. Não use seus resultados para dimensionar capacidade ou calcular o custo de TLS em uma frota.

A decisão fica disponível em uma função sem rede nem banco. Zero significa que a amostra permitiu avançar. Uma falha no piloto com controle limpo produz 23. Se o controle também falhar ou os números forem inválidos, o resultado é inconclusivo e a política bloqueia a entrega.

## A história contada pelo cliente e pelo banco

O banco conhece as reservas que conseguiu gravar. O cliente também viu os pedidos recusados. Antes de cruzar os dois registros, vamos descobrir se recebemos a lista inteira.

### A recusa que sumiu

Imagine uma rodada com dez reservas aceitas e três recusas. A agenda tem dez linhas. Se alguém perder a anotação de uma recusa, as dez reservas ainda batem. O que poderia denunciar o buraco?

A carga envia dois pedidos por volta. Quando termina, anota `CARGA` e o total calculado pelo número de voltas concluídas. A amostra envia mais dez pares. Esse segundo caminho para obter o total permite procurar perdas inclusive entre os pedidos que **não** chegaram à agenda. Se mudar a quantidade de pares em `comparar`, mude também a expectativa do auditor.

![O total de tentativas da carga mais vinte pedidos da amostra deve coincidir com os registros únicos. Só os aceitos são comparados com a agenda.](imagens/trilha.png)

**Arquivo `Virada/Plantao.cs`**

```csharp
using Npgsql;
using System.Globalization;

static class Plantao
{
    public static async Task<int> Carga(Guid oficina)
    {
        using var http = new HttpClient { Timeout = TimeSpan.FromSeconds(6) };
        var inicio = new DateTimeOffset(2030, 1, 6, 0, 0, 0, TimeSpan.Zero);
        int finais = 0;
        for (int i = 0; i < 600; i++)
        {
            bool terminar = File.Exists("/sinais/fim");
            var a = new Pedido(oficina, Guid.NewGuid(), "Ivo", inicio.AddMinutes(2 * i));
            var b = new Pedido(oficina, Guid.NewGuid(), "Ana", a.Horario.AddMinutes(1));
            var par = await Task.WhenAll(Amostra.Enviar(http, a, "controle"),
                Amostra.Enviar(http, b, "piloto"));
            if (par[0].Status != 201 || par[1].Status is not (201 or 503)) return 26;
            if (i == 2)
            {
                Console.WriteLine("EM CURSO");
                Console.Out.Flush();
            }
            if (terminar)
            {
                var alvo = File.ReadAllText("/sinais/fim").Trim();
                if (par.Any(x => x != (alvo, 201))) return 26;
                if (++finais == 3)
                {
                    Console.WriteLine($"CARGA {2 * (i + 1)}");
                    return 0;
                }
            }
            await Task.Delay(200);
        }
        return 26;
    }

    public static async Task<int> Auditar(Guid oficina, string final)
    {
        var aceitos = new Dictionary<Guid, (string Nome, DateTime Hora, string Canal)>();
        var todos = new HashSet<Guid>();
        var pendentes = new Dictionary<Guid, (string Cliente, string Hora)>();
        const int tentativasDaAmostra = 2 * 10;
        int carga = 0;
        int recusas = 0;
        while (await Console.In.ReadLineAsync() is string linha)
        {
            if (linha.StartsWith("CARGA "))
            {
                if (carga != 0 || !int.TryParse(linha[6..], out carga)
                    || carga is < 6 or > 1200 || carga % 2 != 0) return 27;
                continue;
            }
            if (linha.StartsWith("TENTATIVA "))
            {
                var t = linha.Split(' ');
                if (t.Length != 4 || !Guid.TryParseExact(t[1], "D", out var chave) ||
                    chave == Guid.Empty || todos.Contains(chave) ||
                    !pendentes.TryAdd(chave, (t[2], t[3]))) return 27;
                continue;
            }
            if (!linha.StartsWith("PEDIDO ")) continue;
            var c = linha.Split(' ');
            if (c.Length != 6 || c[4] is not ("azul" or "verde")) return 27;
            if (!Guid.TryParseExact(c[1], "D", out var id) || id == Guid.Empty || !todos.Add(id))
                return 27;
            if (!DateTimeOffset.TryParseExact(c[3], "O", CultureInfo.InvariantCulture,
                DateTimeStyles.None, out var hora)) return 27;
            if (!pendentes.Remove(id, out var enviada) || enviada != (c[2], c[3]))
            {
                Console.WriteLine("Resposta sem tentativa correspondente");
                return 27;
            }
            if (c[5] == "503" && c[4] == "verde") { recusas++; continue; }
            if (c[5] != "201") return 27;
            aceitos.Add(id, (c[2], hora.UtcDateTime, c[4] == "azul" ? "balcao" : "web"));
        }
        if (pendentes.Count != 0 || carga == 0 || todos.Count != carga + tentativasDaAmostra)
        {
            Console.WriteLine("Total de pedidos divergente");
            return 27;
        }
        if (aceitos.Count == 0 || (final == "verde" && recusas > 0) || (final == "azul" && recusas == 0)) return 27;
        var config = new NpgsqlConnectionStringBuilder("GSS Encryption Mode=Disable")
        {
            Host = "db", Database = "oficina", Username = "balcao",
            Password = File.ReadAllText("/chaves/api").Trim(),
            Timeout = 3, CommandTimeout = 5
        };
        await using var db = NpgsqlDataSource.Create(config.ConnectionString);
        await using var consulta = db.CreateCommand("""
            SELECT pedido, cliente, horario, canal FROM agenda WHERE oficina = $1
            """);
        consulta.Parameters.AddWithValue(oficina);
        await using var linhas = await consulta.ExecuteReaderAsync();
        int total = 0;
        while (await linhas.ReadAsync())
        {
            var dados = (linhas.GetString(1), linhas.GetDateTime(2), linhas.GetString(3));
            if (!aceitos.Remove(linhas.GetGuid(0), out var esperado) || esperado != dados)
                return 27;
            total++;
        }
        Console.WriteLine($"aceitos={todos.Count - recusas} recusas={recusas} linhas={total} faltam={aceitos.Count}");
        return aceitos.Count == 0 ? 0 : 27;
    }
}
```

Leia primeiro `Carga`. O laço executa dois pedidos e espera o par antes de iniciar o intervalo seguinte. Se o servidor ficar lento, a taxa de chegada cai. Essa limitação é importante em testes de desempenho. Aqui o que importa é manter pedidos chegando nos dois lados da troca. O marcador `EM CURSO` só aparece após três pares completos. A rotina externa então pode expor a candidata.

O diretório de sinais é montado para leitura. Quando aparece `fim`, seu conteúdo indica a cor que deveria estar ativa. A carga exige três pares adicionais atendidos nesse destino. O limite de seiscentas iterações protege contra um coordenador que nunca sinaliza. Não é uma garantia de duração máxima em segundos.

O usuário que grava o sinal na máquina pode ser diferente do que lê no contêiner. Com `umask 077`, o novo arquivo nasce acessível apenas ao dono. Antes do `mv`, permita a leitura do arquivo `proximo` com `chmod 644`. Ele contém somente a cor. A pasta de relatórios continua privada e o contêiner recebe só a subpasta de sinais. O nome final aparece depois de gravar o conteúdo e ajustar a permissão.

Há uma armadilha na contagem. Troque o identificador de uma recusa por outro válido que ninguém usou. O total continua igual, e a consulta das reservas aceitas não encontra a troca. Quem pode dizer qual pedido saiu do cliente?

Antes de enviar, escrevemos `TENTATIVA` com identificador, cliente e horário. A resposta `PEDIDO` precisa retirar exatamente essa tentativa do conjunto de pendências, inclusive para um `503`. Se alguém retirar só uma resposta, sobra uma pendência. Se inventar uma resposta com outro identificador, ela chega sem tentativa. Usamos nomes fictícios sem espaços, uma limitação deste formato de ensaio.

Agora leia `Auditar` de baixo para cima. A consulta recupera todas as linhas da oficina da execução. Para cada uma, removemos do dicionário o recibo correspondente e conferimos identidade, nome, instante e canal. Uma linha sem recibo é erro. Um recibo que ficou sem linha também é erro. Uma segunda ocorrência da mesma chave na trilha é recusada antes de consultar o banco. Duas tabelas com a mesma contagem podem conter pessoas diferentes. É por isso que fazemos a comparação pedido a pedido.

O auditor usa a credencial limitada do laboratório e executa apenas uma consulta parametrizada. Em operação real eu daria ao auditor um papel separado, somente para leitura. A imagem mínima não inclui Kerberos. Configuramos o cliente deste banco isolado conforme a [orientação do Npgsql sobre GSS](https://www.npgsql.org/doc/security.html). A proteção da entrada HTTPS não protege automaticamente o tráfego até o PostgreSQL. Em uma rede externa configure a validação de identidade e a proteção da conexão do banco separadamente.

**Em `Virada/Program.cs`, substitua**

```csharp
if (args is ["demorar"]) return await Pausa.Testar();
if (args is ["amostra", var tamanho] && int.TryParse(tamanho, out int n))
    return await Amostra.Medir(n, Guid.NewGuid());
if (args is ["ponte", var de, var para]) return await Ponte.Verificar(de, para);

if (args is ["servir"])
{
    await using var app = Agenda.Criar("http://0.0.0.0:8080");
    await app.RunAsync();
    return 0;
}

if (args is ["provar"])
{
    if (!await Origem.Conferir()) return 28;
    await using var app = Agenda.Criar("http://127.0.0.1:0");
    await app.StartAsync();
    try
    {
        var local = app.Urls.Single();
        if (await Ensaio.Pronta(local) != 0) return 14;
        if (await Sonda.Conferir(local, Identidade.Versao) != 0) return 13;
        return await Ensaio.Provar(local);
    }
    finally { await app.StopAsync(); }
}

Console.Error.WriteLine("Uso: versao valor | servir | conferir origem alvo | pronta origem | provar [origem]");
```

**Por**

```csharp
if (args is ["id"]) { Console.WriteLine(Guid.NewGuid()); return 0; }
if (args is ["carga", var lab]) return await Plantao.Carga(Guid.Parse(lab));
if (args is ["auditar", var lote, var cor] && cor is "azul" or "verde")
    return await Plantao.Auditar(Guid.Parse(lote), cor);
if (args is ["comparar", var oficina]) return await Amostra.Medir(10, Guid.Parse(oficina));
if (args is ["criterio", var pares, var a, var b] && int.TryParse(pares, out int total)
    && int.TryParse(a, out int errosA) && int.TryParse(b, out int errosB))
    return Amostra.Decidir(total, errosA, errosB);
if (args is ["demorar"]) return await Pausa.Testar();
if (args is ["amostra", var tamanho] && int.TryParse(tamanho, out int n))
    return await Amostra.Medir(n, Guid.NewGuid());
if (args is ["ponte", var de, var para]) return await Ponte.Verificar(de, para);

if (args is ["servir"])
{
    await using var app = Agenda.Criar("http://0.0.0.0:8080");
    await app.RunAsync();
    return 0;
}

if (args is ["provar"])
{
    if (!await Origem.Conferir()) return 28;
    await using var app = Agenda.Criar("http://127.0.0.1:0");
    await app.StartAsync();
    try
    {
        var local = app.Urls.Single();
        if (await Ensaio.Pronta(local) != 0) return 14;
        if (await Sonda.Conferir(local, Identidade.Versao) != 0) return 13;
        return await Ensaio.Provar(local);
    }
    finally { await app.StopAsync(); }
}

Console.Error.WriteLine("Uso: versao valor | servir | conferir origem alvo | pronta origem | provar [origem]");
Console.Error.WriteLine("ponte de para | demorar | amostra n | criterio n errosA errosB");
Console.Error.WriteLine("id | carga oficina | comparar oficina | auditar oficina cor");
```

**Em `compose.palco.yaml`, substitua**

```yaml
  porta:
```

**Por**

```yaml
  auditor:
    image: ${VERDE:-virada-oficina:verde}
    pull_policy: never
    volumes:
      - chaves:/chaves:ro
  porta:
```

A separação entre `fiscal` e `auditor` permite enviar tráfego sem conceder ao gerador acesso ao volume de chaves. A rota de auditoria é um comando da DLL. Ela não é exposta pela API.

## Prove primeiro a decisão isolada

Mantenha azul ativa e atualize a imagem verde com os novos comandos do laboratório. Como antes, faça a preparação sem clientes de fora. A prova cronometrada começará depois dela.

```bash
# Máquina A
docker build --build-arg REVISAO=verde -t "$VERDE" .
docker compose -p "${COMPOSE_PROJECT_NAME:-virada}-palco" -f compose.palco.yaml up -d --no-deps --force-recreate --wait --wait-timeout 75 verde
docker compose -p "${COMPOSE_PROJECT_NAME:-virada}-palco" -f compose.palco.yaml run --rm --no-deps -T fiscal criterio 10 0 0
docker compose -p "${COMPOSE_PROJECT_NAME:-virada}-palco" -f compose.palco.yaml run --rm --no-deps -T fiscal criterio 10 1 2
echo "$?"
docker compose -p "${COMPOSE_PROJECT_NAME:-virada}-palco" -f compose.palco.yaml run --rm --no-deps -T fiscal criterio 10 0 1
echo "$?"
```

Os argumentos são o tamanho de cada grupo, os erros de controle e os de piloto. Espere retorno zero, 22 e 23, nessa ordem. Execute `echo "$?"` também logo após a primeira comparação se quiser observar o zero. Não prossiga se a candidata ainda responder que o comando é desconhecido. Confira a etiqueta usada para construir a imagem e a configuração do serviço fiscal.

## Um único coordenador

**Arquivo `virar`**

```bash
#!/usr/bin/env bash
set -euo pipefail
cd "$(dirname "$0")"
[[ $# == 1 && $1 =~ ^(canario|defeito)$ ]] || exit 2
./m trocar azul
oficina=$(./m fiscal id)
echo "oficina=$oficina"
pasta=$(mktemp -d)
mkdir "$pasta/sinais"
chmod 755 "$pasta/sinais"
encerrar() {
  codigo=$?
  trap - EXIT
  if (( codigo != 0 )) && [[ ${concluido:-0} != 1 ]]; then
    ./m trocar azul || echo "ATENÇÃO: recuo não confirmado" >&2
  fi
  touch "$pasta/sinais/fim"
  if [[ -n ${pid:-} ]]; then wait "$pid" || true; fi
  echo "evidências=$pasta"
  exit "$codigo"
}
trap encerrar EXIT
./m palco run --rm --no-deps -T -v "$pasta/sinais:/sinais:ro" fiscal carga "$oficina" > "$pasta/carga" &
pid=$!
for i in {1..80}; do
  if grep -qx 'EM CURSO' "$pasta/carga"; then break; fi
  sleep 0.25
done
grep -qx 'EM CURSO' "$pasta/carga"
./m palco exec -T porta sh /rota.sh "$1"
# Confirme a recarga por fora do processo da porta antes de criar a amostra.
./m palco run --rm --no-deps -T cliente sh -ec '
  cor() {
    curl -fsS --max-time 3 --cacert /publica/raiz.crt -H "X-Grupo: $1" \
      https://oficina.test:8443/versao
  }
  for i in 1 2 3 4 5 6 7 8; do
    if controle=$(cor controle) && piloto=$(cor piloto) &&
       [ "$controle" = azul ] && [ "$piloto" = verde ]; then
      echo "rotas confirmadas"
      exit 0
    fi
    sleep 1
  done
  exit 22
'
codigo=0
./m fiscal comparar "$oficina" > "$pasta/amostra" || codigo=$?
tail -1 "$pasta/amostra"
case "$codigo" in
  0) destino=verde ;;
  23) destino=azul ;;
  *) echo "inconclusivo" >&2; exit 22 ;;
esac
./m trocar "$destino"
echo "$destino" > "$pasta/sinais/proximo"
chmod 644 "$pasta/sinais/proximo"
mv "$pasta/sinais/proximo" "$pasta/sinais/fim"
wait "$pid"
pid=
cat "$pasta/carga" "$pasta/amostra" |
  ./m palco run --rm --no-deps -T auditor auditar "$oficina" "$destino"
test "$(./m https https://oficina.test:8443/versao)" = "$destino"
concluido=1
echo "decisão=$destino"
if [[ $destino == azul ]]; then exit 23; fi
```

Antes de rodar, percorra o caminho de falha com um dedo. O coordenador verifica a azul, abre uma oficina, inicia o fluxo contínuo e aguarda o primeiro sinal. O diretório temporário guarda uma trilha para cada fluxo. Uma janela sem pedidos válidos não autoriza promover nada.

Pedir a recarga do NGINX e já iniciar a medição deixava uma corrida. A geração anterior ainda podia atender o primeiro par. Antes de enviar as reservas da amostra, o cliente agora faz dois pedidos de versão em conexões novas, com o certificado do laboratório. Ele precisa observar azul no controle e verde no piloto. Há oito tentativas, cada chamada tem um limite de três segundos. Sem confirmação, o código 22 dispara o recuo. Os pedidos de versão não entram na contagem das reservas. A confirmação vale para os pedidos observados. O fiscal continua verificando o destino de cada envio.

A variável `codigo` guarda o retorno da comparação. Se o resultado for 23, o script volta à azul sem esperar que alguém leia o painel. O sinal de encerramento só é publicado depois da troca observada. O arquivo é renomeado já completo para o cliente não tentar ler um destino vazio. O `wait` confere que o gerador completou os últimos pares.

A auditoria recebe as duas trilhas pela entrada padrão, sem terminal interativo. Ela pode bloquear uma promoção mesmo depois do primeiro sucesso da verde. O tratamento de saída tenta recuperar a azul nessas falhas e sinaliza se não conseguiu confirmá-la. A falha do próprio mecanismo Docker ou a perda da máquina continua exigindo intervenção externa. Um processo no host que caiu não pode recuperar esse host.

## Leve uma imagem aprovada até a porta

Fizemos uma construção rápida para estudar a decisão isolada. Agora encadeie a CI do capítulo 6, o registro do capítulo 9 e a infraestrutura do capítulo 10. A azul continua atendendo. Confirme com `./m trocar azul`. Mantenha o registro local do palco em execução e rode `bash ci verde verde`. A primeira palavra `verde` vai para o artefato. A segunda é a revisão que a verificação HTTP espera.

Antes de prosseguir, confira o retorno zero e a linha `APROVADA` dessa execução. Separe os dois últimos campos. Quando o Bash pedir a seguir, cole primeiro a etiqueta completa aprovada e depois o ID completo começando em `sha256:`. Não use a etiqueta `atual` como fonte de aprovação. Execute uma linha de cada vez e **pare se qualquer comparação falhar**.

```bash
# Máquina A
read -r candidata
read -r aprovado
test "$(docker image inspect --format '{{.Id}}' "$candidata")" = "$aprovado"
referencia=$(./m registrar "$candidata")
test "$(docker image inspect --format '{{.Id}}' "$referencia")" = "$aprovado"
export VERDE="$referencia"
./m palco up -d --no-deps --wait --wait-timeout 75 verde
instancia=$(./m palco ps -q verde)
test "$(docker inspect --format '{{.Image}}' "$instancia")" = "$aprovado"
./m fiscal ponte http://verde:8080 http://azul:8080
```

As três comparações precisam terminar em zero. A última passa pelo contêiner que efetivamente recebeu a imagem. A prova de compatibilidade precisa confirmar 201 e 200. Guarde `VERDE` nesse terminal até o fim das duas rodadas. Daqui em diante não há outra construção. O que vamos variar é a exposição ao tráfego e a flag da mesma candidata.

O identificador de revisão continua curto para a simulação. Em uma esteira real, derive-o da revisão conferida do repositório, associe a aprovação ao digest e limite quem pode alterar essa associação. Uma aprovação de CI garante que a candidata passou nos critérios daquele ambiente. O próximo ensaio pode rejeitá-la mesmo assim.

## Primeiro, entregue a regressão

```bash
# Máquina A
bash virar defeito
echo "$?"
```

Em uma passagem da oficina obtivemos o seguinte recorte.

```text
controle=0/10 piloto=10/10
aceitos=55 recusas=27 linhas=55 faltam=0
decisão=azul
23
```

Por que 27 recusas se a amostra contém dez falhas? A carga contínua também atingiu a candidata. O total de pedidos depende do tempo da máquina. A exigência é a correspondência exata dos aceitos e a ausência de linhas para os pedidos recusados. O retorno continua diferente de zero porque a candidata foi reprovada, mesmo com o recuo funcionando.

**Em `m`, substitua**

```bash
  help) echo "versao | servir | publicar | subir | conferir | pronta | provar | sql | restaurar | auditar | imagem | inspecionar | conferir-imagem | ci | palco | https | registrar | ambiente | fiscal | trocar | medir | drenar | dotnet | shell | down" ;;
```

**Por**

```bash
  help) echo "versao | servir | publicar | subir | conferir | pronta | provar | sql | restaurar | auditar | imagem | inspecionar | conferir-imagem | ci | palco | https | registrar | ambiente | fiscal | trocar | medir | drenar | virar | dotnet | shell | down" ;;
  virar) exec bash virar "$@" ;;
```

## Agora, retire a falha

```bash
# Máquina A
./m virar canario
echo "$?"
./m fiscal provar https://oficina.test:8443
```

Com o mesmo código da candidata, a segunda passagem registrou `controle=0/10 piloto=0/10`, 62 aceitos, 62 linhas e nenhuma recusa. A decisão foi verde e o retorno foi zero. A disputa final de Bia e Caio deve continuar produzindo exatamente um 201, um 409 e uma repetição 200.

Anote a pasta e o identificador dessa rodada verde. Depois, para conferir a leitura do sinal com uma máscara restritiva, rode `(umask 077; ./m virar canario)`. A máscara vale apenas dentro dos parênteses. Espere outra decisão verde com retorno zero. Cada rodada começa pela azul e cria uma oficina separada. Mantenha juntos os dados de uma mesma execução ao fazer a próxima prova.

## Tente enganar a contagem

Use a saída da rodada **verde**. Quando o terminal pedir, cole somente o caminho exibido depois de `evidências=` e depois o UUID exibido na linha `oficina=` da mesma execução. Use apenas os arquivos que acabou de gerar na sua bancada.

```bash
# Máquina A
read -r pasta
read -r id
docker compose -p "${COMPOSE_PROJECT_NAME:-virada}-palco" -f compose.palco.yaml run --rm --no-deps -T auditor auditar "$id" verde < "$pasta/amostra"
echo "$?"
cat "$pasta/carga" "$pasta/amostra" "$pasta/amostra" |
  docker compose -p "${COMPOSE_PROJECT_NAME:-virada}-palco" -f compose.palco.yaml run --rm --no-deps -T auditor auditar "$id" verde
echo "$?"
cat "$pasta/carga" "$pasta/amostra" |
  docker compose -p "${COMPOSE_PROJECT_NAME:-virada}-palco" -f compose.palco.yaml run --rm --no-deps -T auditor auditar "$id" verde
```

A primeira prova esconde recibos da carga. A segunda repete a amostra inteira. Ambas devem devolver 27. Na terceira, com a trilha completa, exija zero e `faltam=0`. A prova detecta inconsistências entre cliente e banco. Não fornece uma trilha inviolável contra alguém que controle as duas fontes.

## Tire só uma recusa

Use os dados da rodada que **recuou para azul**. Leia a pasta e o identificador dessa rodada, como no ensaio anterior. O `awk` abaixo pula apenas a primeira linha de pedido com 503. A alteração ocorre na cópia enviada ao auditor.

```bash
# Máquina A
read -r pasta
read -r id
cat "$pasta/carga" "$pasta/amostra" |
  awk '/^PEDIDO .* 503$/ && !tirou {tirou=1; next} {print}' |
  ./m palco run --rm --no-deps -T auditor auditar "$id" azul
echo "$?"
cat "$pasta/carga" "$pasta/amostra" |
  ./m palco run --rm --no-deps -T auditor auditar "$id" azul
echo "$?"
```

E se o número de linhas continuar igual? Com os mesmos arquivos da rodada que recuou, troque o identificador de uma única resposta 503. O comando `awk` preserva o registro da tentativa e os demais campos.

```bash
# Máquina
cat "$pasta/carga" "$pasta/amostra" |
  awk '/^PEDIDO .* 503$/ && !mudou {$2="11111111-1111-4111-8111-111111111111"; mudou=1} {print}' |
  ./m palco run --rm --no-deps -T auditor auditar "$id" azul
echo "$?"
```

**Resposta comentada.** Na troca, procure `Resposta sem tentativa correspondente` e retorno 27. No ensaio que remove uma linha, espere `Total de pedidos divergente` e retorno 27. A trilha completa deve passar com zero. Esse zero atesta que a auditoria da rodada confere. A decisão da rodada continua sendo recuar. Se a própria fonte mentir sobre quantos pedidos fez e omitir as mesmas linhas, o teste pode ser enganado. Guarde evidências independentes quando essa garantia for necessária.

Ao terminar, se desejar voltar ao início, execute `./m trocar azul`. Para encerrar o palco use `./m palco down`. Se reabriu a bancada de estudo, encerre-a separadamente com `./m down`. Isso preserva os volumes, mas uma nova partida da porta assume azul e a porta publicada do registro pode mudar. Guarde a referência aprovada e os relatórios. Remova apenas os arquivos temporários da sua execução quando terminar a análise.

## Sua decisão de plantão

A análise mostrou zero erros na amostra verde, mas faltou uma reserva aceita na consulta final. A gerência quer manter a versão por mais cinco minutos para coletar uma amostra maior. Escreva sua decisão com risco, alternativa, evidência e condição para reconsiderar.

### Depois da tentativa

Eu conteria a exposição, confirmaria a volta à versão compatível e preservaria as duas trilhas. Primeiro verificaria a oficina consultada, o horário, a base de destino e a completude do registro. Depois localizaria o identificador divergente e reconciliaria a intenção antes de repetir qualquer operação. Ver mais sucessos não explica o desaparecimento de uma gravação confirmada.

O retorno 27 informa que a conferência falhou. Para localizar uma ausência, use o mesmo identificador de oficina das duas trilhas. Separe as linhas `PEDIDO` terminadas em 201 e compare o segundo campo de cada uma com a coluna `pedido` da consulta de `Auditar`. Uma chave só no recibo indica qual gravação investigar. Na função, essas são as chaves ainda em `aceitos.Keys` depois de ler todas as linhas. Se o código sair antes do resumo, confira também as linhas extras e, para cada chave comum, o cliente, o instante em UTC e o canal. Por exemplo, uma resposta azul deve corresponder ao canal `balcao` e uma verde ao canal `web`. Faça a comparação sem alterar a agenda.

Às 18h, Bia precisa saber se pode levar a bicicleta no sábado. A identificação da imagem explica quem atendeu. O recibo permite repetir sem duplicar. A linha na agenda confirma o efeito. Quando as três peças concordam, você consegue responder à pergunta que abriu o plantão e mostrar de onde veio a resposta.

[Voltar ao sumário](Sum%C3%A1rio.md)
