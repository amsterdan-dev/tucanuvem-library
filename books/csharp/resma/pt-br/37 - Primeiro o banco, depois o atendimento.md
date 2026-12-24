# 37. Primeiro o banco, depois o atendimento

No estudo, a conta de Clara entrou sem senha. O que aconteceria se copiássemos o mesmo ambiente para uma máquina acessível a outras pessoas? Vamos construir uma entrega de ensaio independente. Ela usa senhas locais geradas, sessão persistida, TLS e uma imagem sem fontes. O endereço continua restrito à sua máquina.

## Quatro consumidores, quatro necessidades

O banco precisa inicializar papéis. O migrador usa só a credencial de esquema. O provisionador cria as contas. O web lê a credencial da aplicação, o par TLS e o volume de chaves. Neste exercício, usamos um certificado local autossinado, sem confiança pública. Os arquivos de segredo ficam em uma pasta privada da máquina. O Compose local monta arquivos e não oferece um cofre de produção. Em outro ambiente substitua o emissor e o armazenamento. Não envie a pasta ao Git nem cole senhas em relatórios.

**Arquivo `entrega/gerar.sh`**

```bash
#!/bin/sh
set -eu
cd /dados
umask 077
for nome in banco migrador mesa Clara Davi Nara Bia; do
  if [ ! -e "$nome" ]; then
    printf 'Aa9!%s\n' "$(openssl rand -hex 24)" > "$nome"
  fi
done
if [ ! -e local.crt ] && [ ! -e local.key ]; then
  openssl req -x509 -newkey rsa:3072 -nodes -days 30 \
    -subj /CN=localhost -addext subjectAltName=DNS:localhost \
    -keyout local.key -out local.crt 2>/dev/null
fi
chmod 444 banco migrador mesa Clara Davi Nara Bia local.crt local.key
```

O diretório pai terá permissão 700 e apenas os arquivos necessários serão montados em cada serviço. A leitura dentro do contêiner funciona mesmo se o usuário da imagem tiver outro número. A preparação não gira senhas de um banco existente. Nunca substitua o par TLS pela metade.

**Arquivo `entrega/iniciar.sh`**

```bash
#!/bin/sh
set -eu
export SENHA_MESA="$(cat /run/secrets/mesa)"
export SENHA_MIGRADOR="$(cat /run/secrets/migrador)"
psql -U postgres -d resma -v ON_ERROR_STOP=1 <<'SQL'
\getenv web SENHA_MESA
\getenv migracao SENHA_MIGRADOR
CREATE ROLE mesa LOGIN PASSWORD :'web';
CREATE ROLE migrador LOGIN PASSWORD :'migracao';
CREATE EXTENSION IF NOT EXISTS vector;
GRANT CREATE, USAGE ON SCHEMA public TO migrador;
ALTER DEFAULT PRIVILEGES FOR ROLE migrador IN SCHEMA public
  GRANT SELECT, INSERT, UPDATE, DELETE ON TABLES TO mesa;
ALTER DEFAULT PRIVILEGES FOR ROLE migrador IN SCHEMA public
  GRANT USAGE, SELECT ON SEQUENCES TO mesa;
SQL
```

## A imagem precisa reconhecer onde está

Marque a imagem final. Mesmo que alguém lhe passe Development por acidente, a inicialização deverá falhar. O comando de saúde roda dentro da imagem, sem curl no runtime. Vida prova que o processo está respondendo. Prontidão toca uma coluna da última migração. Se o modelo estiver fora, o caminho manual ainda está pronto.

**Em `Dockerfile`, substitua**

```text
RUN mkdir /chaves && chown app:app /chaves
```

**Por**

```text
RUN touch /app/entrega && mkdir /chaves && chown app:app /chaves
```

**Arquivo `src/Resma.Web/Operacao/Entrega.cs`**

```csharp
using Microsoft.AspNetCore.DataProtection;
using Npgsql;

public static class Entrega
{
    public static bool Final => File.Exists("/app/entrega");
    public static string Conexao(WebApplicationBuilder b, string[] argumentos)
    {
        if (!Final) return b.Configuration.GetConnectionString("Banco") ??
            "Host=db;Database=resma;Username=mesa;Password=estudo-mesa";
        if (!b.Environment.IsProduction()) throw new InvalidOperationException("Ambiente inválido.");
        b.Services.AddDataProtection().PersistKeysToFileSystem(new DirectoryInfo("/chaves"))
            .SetApplicationName("Resma");
        b.Services.ConfigureApplicationCookie(o => o.Cookie.SecurePolicy = CookieSecurePolicy.Always);
        var papel = argumentos.Contains("migrar") ? "migrador" : "mesa";
        return new NpgsqlConnectionStringBuilder {
            Host = "db", Database = "resma", Username = papel,
            Password = File.ReadAllText("/run/secrets/" + papel).Trim()
        }.ConnectionString;
    }

    public static void Saude(WebApplication app)
    {
        app.MapGet("/saude/vida", () => Results.Ok("vivo"));
        app.MapGet("/saude/pronta", async (ResmaDb db, CancellationToken ct) =>
        {
            try
            {
                await db.Fichas.Select(f => f.Aprovada).Take(1).ToListAsync(ct);
                await db.Set<Recibo>().AnyAsync(ct);
                return Results.Ok("pronta");
            }
            catch (NpgsqlException) { return Results.StatusCode(503); }
        });
    }
}
```

**Em `src/Resma.Web/Program.cs`, substitua**

```csharp
var builder = WebApplication.CreateBuilder(args);
```

**Por**

```csharp
if (args.Contains("verificar"))
{
    using var http = new HttpClient { Timeout = TimeSpan.FromSeconds(4) };
    using var r = await http.GetAsync("http://127.0.0.1:8080/saude/pronta");
    r.EnsureSuccessStatusCode();
    return;
}
var builder = WebApplication.CreateBuilder(args);
```

**Em `src/Resma.Web/Program.cs`, substitua**

```csharp
var conexao = builder.Configuration.GetConnectionString("Banco") ??
    "Host=db;Database=resma;Username=mesa;Password=estudo-mesa";
```

**Por**

```csharp
var conexao = Entrega.Conexao(builder, args);
```

**Em `src/Resma.Web/Program.cs`, substitua**

```csharp
var app = builder.Build();
```

**Por**

```csharp
var app = builder.Build();
if (args.Contains("migrar"))
{
    using var escopo = app.Services.CreateScope();
    await escopo.ServiceProvider.GetRequiredService<ResmaDb>().Database.MigrateAsync();
    return;
}
if (Entrega.Final)
{
    app.Use(async (c, next) =>
    {
        if (!c.Request.IsHttps && !c.Request.Path.StartsWithSegments("/saude"))
        { c.Response.StatusCode = 400; return; }
        c.Response.Headers.CacheControl = "no-store";
        await next();
    });
}
Entrega.Saude(app);
```

O proxy abaixo encaminha TCP. O TLS termina no Kestrel. Assim o aplicativo recebe HTTPS diretamente e dispensa confiar em cabeçalhos de protocolo enviados pelo cliente. No volume `chaves` há material sensível que permite ler sessões. Restrinja o acesso e proteja o armazenamento. O volume por si só não fornece criptografia de chaves em repouso.

**Arquivo `entrega/haproxy.cfg`**

```text
global
    maxconn 100
defaults
    mode tcp
    timeout connect 5s
    timeout client 60s
    timeout server 60s
frontend entrada
    bind :8443
    default_backend resma
backend resma
    server aplicacao app:8443 check
```

## A ordem de partida

Leia os verbos em `depends_on`. O banco fica saudável, o migrador termina, as contas terminam e o processo web passa pela prontidão. Só depois o proxy recebe tráfego. A tarefa de verificação usa o certificado público do laboratório. A porta 8443 no navegador é independente do 5080 de estudo.

**Arquivo `compose.entrega.yaml`**

```yaml
services:
  db:
    image: pgvector/pgvector:1.0.0-pg18
    environment:
      POSTGRES_DB: resma
      POSTGRES_PASSWORD_FILE: /run/secrets/banco
    secrets: [banco, mesa, migrador]
    volumes:
      - dados:/var/lib/postgresql
      - ./entrega/iniciar.sh:/docker-entrypoint-initdb.d/01.sh:ro
    healthcheck:
      test: ["CMD", "pg_isready", "-h", "127.0.0.1", "-U", "postgres", "-d", "resma"]
      interval: 2s
      retries: 40
  migrar:
    image: ${RESMA_IMAGEM:?selecione uma imagem}
    pull_policy: never
    secrets: [migrador]
    command: ["migrar"]
    depends_on:
      db: {condition: service_healthy}
  contas:
    image: ${RESMA_IMAGEM}
    pull_policy: never
    secrets: [mesa, Clara, Davi, Nara, Bia]
    command: ["contas"]
    depends_on:
      migrar: {condition: service_completed_successfully}
  app:
    image: ${RESMA_IMAGEM}
    pull_policy: never
    secrets: [mesa, certificado, chave]
    environment:
      ASPNETCORE_URLS: "http://+:8080;https://+:8443"
      ASPNETCORE_Kestrel__Certificates__Default__Path: /run/secrets/certificado
      ASPNETCORE_Kestrel__Certificates__Default__KeyPath: /run/secrets/chave
      RESMA_MODO: ${RESMA_MODO:-manual}
    volumes: [chaves:/chaves]
    depends_on:
      contas: {condition: service_completed_successfully}
    healthcheck:
      test: ["CMD", "dotnet", "Resma.Web.dll", "verificar"]
      interval: 8s
      timeout: 6s
      retries: 12
  proxy:
    image: haproxy:3.2-alpine
    ports: ["127.0.0.1:8443:8443"]
    volumes: ["./entrega/haproxy.cfg:/usr/local/etc/haproxy/haproxy.cfg:ro"]
    depends_on:
      app: {condition: service_healthy}
  verificar:
    image: mcr.microsoft.com/dotnet/sdk:10.0.405
    secrets: [certificado]
    depends_on:
      proxy: {condition: service_started}
    entrypoint: ["curl","--retry","8","--retry-connrefused","--retry-delay","1","-fsS","--cacert","/run/secrets/certificado","--connect-to","localhost:8443:proxy:8443"]
    command: ["https://localhost:8443/saude/pronta"]
  modelo:
    image: ollama/ollama:0.40.22
    profiles: [ia]
    environment:
      OLLAMA_NO_CLOUD: "1"
      OLLAMA_MAX_LOADED_MODELS: "1"
    volumes: [pesos:/root/.ollama]
    healthcheck:
      test: ["CMD","ollama","list"]
      interval: 3s
      retries: 30
volumes:
  dados:
  chaves:
  pesos:
secrets:
  banco: {file: .entrega/banco}
  mesa: {file: .entrega/mesa}
  migrador: {file: .entrega/migrador}
  Clara: {file: .entrega/Clara}
  Davi: {file: .entrega/Davi}
  Nara: {file: .entrega/Nara}
  Bia: {file: .entrega/Bia}
  certificado: {file: .entrega/local.crt}
  chave: {file: .entrega/local.key}
```

```bash
chmod +x entrega/gerar.sh entrega/iniciar.sh
./m imagem r2
mkdir -p .entrega
chmod 700 .entrega
docker run --rm --network none -u "$(id -u):$(id -g)" \
  -v "$PWD/.entrega:/dados" -v "$PWD/entrega:/receita:ro" \
  mcr.microsoft.com/dotnet/sdk:10.0.405 sh /receita/gerar.sh
export RESMA_IMAGEM=resma:r2
ENTREGA="resma-entrega-$(cat .nome)"
docker compose -p "$ENTREGA" -f compose.entrega.yaml config --quiet
docker compose -p "$ENTREGA" -f compose.entrega.yaml up -d proxy
docker compose -p "$ENTREGA" -f compose.entrega.yaml run --rm -T --no-deps verificar
```

Para as repetições, selecione a imagem e confira a identidade antes de subir os serviços. O comando `config --quiet` valida a composição sem despejar a configuração. Nunca imprima os arquivos de segredos. A senha de treinamento da conta fica no arquivo de mesmo nome dentro da pasta privada. Use só a conta que lhe cabe.

**Em `m`, substitua**

```bash
  preparar) dc build dev ;;
```

**Por**

```bash
  preparar) dc build dev ;;
  segredos)
    mkdir -p .entrega
    chmod 700 .entrega
    docker run --rm --network none -u "$DONO" -v "$PWD/.entrega:/dados" \
      -v "$PWD/entrega:/receita:ro" mcr.microsoft.com/dotnet/sdk:10.0.405 sh /receita/gerar.sh ;;
  escolher)
    docker image inspect "resma:$1" --format '{{.Id}}' > .entrega/id
    printf 'resma:%s\n' "$1" > .entrega/imagem ;;
  entregar|conferir-entrega|destino)
    export RESMA_IMAGEM="$(cat .entrega/imagem)"
    [[ "$(docker image inspect "$RESMA_IMAGEM" --format '{{.Id}}')" == "$(cat .entrega/id)" ]]
    alvo() { dc -p "resma-entrega-$COMPOSE_PROJECT_NAME" -f compose.entrega.yaml "$@"; }
    alvo config --quiet
    if [[ "$acao" == entregar ]]; then
      alvo up -d proxy
      alvo run --rm -T --no-deps verificar
    elif [[ "$acao" == destino ]]; then alvo "$@"; fi ;;
```

**Em `m`, substitua**

```bash
  help) grep -E '^  [a-z-]+\)' "$0" | cut -d ')' -f1 ;;
```

**Por**

```bash
  help) grep -E '^  [a-z|-]+\)' "$0" | cut -d ')' -f1 ;;
```

Use `./m escolher r2`, `./m conferir-entrega` e `./m entregar`. Procure “pronta”. Em `./m destino ps -a`, os dois serviços finitos devem terminar com zero. Em `./m destino run --rm -T --no-deps verificar https://localhost:8443/entrar` confira o formulário sem compartilhar o token. O navegador em `https://localhost:8443` só reconhece o certificado após configurar confiança local no certificado público de ensaio. A verificação pelo contêiner já restringe a confiança a esse arquivo. Não desative a validação TLS.

**Teste de degradação.** Na entrega isolada pare só o banco com `./m destino stop db`. Consulte `/saude/vida` e `/saude/pronta` trocando o caminho no verificador. A primeira continua respondendo. A segunda falha. Recupere com `./m destino up -d --wait db` e repita. Para habilitar IA, inicie `./m destino --profile ia up -d --wait modelo`, use `./m destino exec modelo ollama pull qwen3:0.6b` e repita para o modelo de vetores. Prove a disponibilidade com `./m destino run --rm --no-deps app saldo` e `./m destino run --rm --no-deps app medir`. Confira uma chamada válida e a dimensão. Só então tente `RESMA_MODO=assistido ./m entregar`. A próxima entrega sem a variável volta a manual. O índice precisa de carga no próprio destino.

Pare com `./m destino --profile '*' down`, preservando volumes. Ao mudar de máquina leve a imagem verificada e os arquivos operacionais revisados. Provisione segredos e certificados próprios no destino. Um banco com dados precisa também de plano de migração e recuperação. Vamos ensaiá-lo agora.

[Sumário](Sum%C3%A1rio.md) · [Voltar sem apagar o que aconteceu](38%20-%20Voltar%20sem%20apagar%20o%20que%20aconteceu.md)
