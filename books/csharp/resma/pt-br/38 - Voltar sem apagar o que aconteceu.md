# 38. Voltar sem apagar o que aconteceu

Às 11h40 você faz uma cópia. Às 11h55 Clara aprova um orçamento. Ao meio-dia uma versão ruim da tela precisa sair. Se você restaurar a base das 11h40 por cima da atual, o que acontece com o recibo? Antes de executar qualquer coisa, separe três operações. Voltar o programa, desligar a sugestão e recuperar dados perdidos têm consequências diferentes.

## Uma execução de integração contínua

Comece com um banco vazio, sem a pasta de perfil ou segredos do computador. Monte apenas fontes, propriedades e solução, em leitura. O comando copia esses materiais para uma pasta temporária no contêiner, exclui saídas de compilação e exige os locks. Guarde o código de saída de cada fase. O serviço falha se o caminho de integração não rodar, se o placar gravado mudar ou se a compilação falhar.

**Arquivo `compose.editorial.yaml`**

```yaml
services:
  db:
    image: pgvector/pgvector:1.0.0-pg18
    environment:
      POSTGRES_DB: provas
      POSTGRES_PASSWORD: prova-local
    healthcheck:
      test: ["CMD", "pg_isready", "-h", "127.0.0.1", "-U", "postgres", "-d", "provas"]
      interval: 2s
      retries: 40
  livro:
    image: mcr.microsoft.com/dotnet/sdk:10.0.405
    working_dir: /tmp/ensaio
    environment:
      DOTNET_NOLOGO: "1"
      DOTNET_CLI_TELEMETRY_OPTOUT: "1"
      ASPNETCORE_ENVIRONMENT: Development
      ConnectionStrings__Banco: Host=db;Database=provas;Username=postgres;Password=prova-local
    depends_on:
      db: {condition: service_healthy}
    volumes:
      - ./src:/origem/src:ro
      - ./tests:/origem/tests:ro
      - ./Resma.slnx:/origem/Resma.slnx:ro
      - ./Directory.Build.props:/origem/Directory.Build.props:ro
    entrypoint: ["bash","-euc"]
    command:
      - |
        set -o pipefail
        tar -C /origem --exclude=bin --exclude=obj -cf - . | tar xf -
        dotnet restore --locked-mode
        dotnet build --no-restore
        dotnet run --no-build --project tests/Resma.Tests | tee teste
        grep -Eq 'skipped: +0' teste
        dotnet run --no-build --project tests/Resma.Avaliacao -- gravado | tee placar
        grep '^regra 22/40 ' placar
        grep '^dicionário 31/40 ' placar
        grep '^direto 24/40 ' placar
        grep '^exemplos 22/40 ' placar
```

Na máquina, defina `CI_RESMA="resma-ci-$RANDOM-$RANDOM"`. Rode `docker compose -p "$CI_RESMA" -f compose.editorial.yaml run --rm -T livro` e confira o nome antes de `docker compose -p "$CI_RESMA" -f compose.editorial.yaml down -v`. A prova de navegador é outra execução. Uma falha de acesso à rede durante o restore não equivale a um teste reprovado.

**Em `m`, substitua**

```bash
  preparar) dc build dev ;;
```

**Por**

```bash
  preparar) dc build dev ;;
  validar)
    CI_RESMA="resma-ci-$RANDOM-$RANDOM"
    ci_resma() { dc -p "$CI_RESMA" -f compose.editorial.yaml "$@"; }
    echo "Prova descartável $CI_RESMA"
    trap 'ci_resma down -v' EXIT
    ci_resma run --rm -T livro ;;
```

## Copiar e verificar

Use `./m validar` e `./m navegador`. Retome a entrega com `./m entregar`. Crie uma ficha de treino pela tela, se possível, ou use as contas provisionadas como primeiro conjunto de conferência. A cópia inclui dados de autenticação. Mantenha-a privada. Escolha um nome ainda livre. O bloco usa redirecionamento binário sem terminal interativo. Execute em Bash a partir da raiz do projeto.

```bash
export RESMA_IMAGEM="$(cat .entrega/imagem)"
COPIA=".entrega/turno-$RANDOM-$RANDOM.dump"
(umask 077; set -C; ./m destino exec -T db pg_dump -Fc -U postgres resma > "$COPIA")
./m destino exec -T db pg_restore -l < "$COPIA" | head -n 12
./m destino exec -T db psql -U postgres -d resma -c 'SELECT count(*) FROM "AspNetUsers"; SELECT count(*) FROM "Recibo";'
RECUPERAR="resma-recuperar-$RANDOM-$RANDOM"
docker compose -p "$RECUPERAR" -f compose.entrega.yaml up -d --wait db
docker compose -p "$RECUPERAR" -f compose.entrega.yaml exec -T db \
  pg_restore -U postgres --exit-on-error --single-transaction -d resma < "$COPIA"
docker compose -p "$RECUPERAR" -f compose.entrega.yaml exec -T db \
  psql -U postgres -d resma -c 'SELECT count(*) FROM "AspNetUsers"; SELECT count(*) FROM "Recibo";'
```

O segundo projeto inicializa papéis e extensão antes de receber tabelas. Confira quatro contas e a mesma quantidade de recibos que havia no instante da cópia. Para uma base ocupada, compare também identificadores, totais e chaves estrangeiras. Um cabeçalho legível não comprova a restauração. Pare só a recuperação com `docker compose -p "$RECUPERAR" -f compose.entrega.yaml down`. Guarde seu nome. A recuperação nunca abriu outra porta 8443.

## Recuar sem apagar o turno

Guarde o identificador da r2. Faça a mudança em uma cópia dos fontes para gerar a nova imagem. Deixe `.nome`, `.perfil`, `.entrega` e os volumes na bancada original. Na raiz da cópia sem `bin` e `obj`, use `./m preparar`, `./m dotnet restore --locked-mode` e `./m dotnet tool restore`. Acrescente uma propriedade anulável `public string? Referencia { get; set; }` à classe `Ficha`, gere `./m dotnet ef migrations add Referencia --project src/Resma.Web`, confira o SQL e construa `./m imagem r3`. Volte à pasta original da entrega, onde estão os arquivos privados e a identificação da composição. Selecione `./m escolher r3` e faça `./m entregar`. Para garantir que o proxy resolva o endereço atualizado, recrie-o com `./m destino up -d --no-deps --force-recreate proxy` caso a rede tenha mudado. Crie outra ficha. Volte com `./m escolher r2` e `./m entregar`. A coluna opcional pode permanecer. A versão anterior deve ler tanto a primeira quanto a segunda ficha. Desfaça o desvio voltando à árvore original do exercício. Não remova uma migração já aplicada de uma implantação compartilhada.

**Se a troca fosse destrutiva**, uma versão antiga talvez nem pudesse consultar a base. Planeje primeiro uma versão compatível com os dois formatos e só retire a coluna antiga quando encerrar a janela de retorno. Restaurar a cópia histórica em paralelo permite comparar as operações posteriores e decidir como reconciliá-las. Os pesos podem ser baixados novamente pelo identificador. A conversa da escola não pode.

[Sumário](Sum%C3%A1rio.md) · [O plantão da distribuidora](39%20-%20O%20plant%C3%A3o%20da%20distribuidora.md)
