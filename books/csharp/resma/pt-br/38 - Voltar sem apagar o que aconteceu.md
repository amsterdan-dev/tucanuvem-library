# 38. Voltar sem apagar o que aconteceu

Às 11h40 você faz uma cópia. Às 11h55 Clara aprova um orçamento. Ao meio-dia uma versão ruim da tela precisa sair. Se você restaurar a base das 11h40 por cima da atual, o que acontece com o recibo? Antes de executar qualquer coisa, separe três operações. Voltar o programa, desligar a sugestão e recuperar dados perdidos têm consequências diferentes.

## Uma execução de integração contínua

Comece com um banco vazio, sem a pasta de perfil ou segredos do computador. Monte apenas fontes, propriedades e solução, em leitura. O comando copia esses materiais para uma pasta temporária no contêiner, exclui saídas de compilação e exige os locks. Os três `test -s` repetem a verificação do capítulo 36. Com `bash -e`, a ausência de qualquer lock interrompe a tarefa antes da restauração. Guarde o código de saída de cada fase. O serviço falha se o caminho de integração não rodar, se o placar gravado mudar ou se a compilação falhar.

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
      RESMA_ENSAIO: "sim"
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
        test -s src/Resma.Web/packages.lock.json
        test -s tests/Resma.Tests/packages.lock.json
        test -s tests/Resma.Avaliacao/packages.lock.json
        dotnet restore --locked-mode
        dotnet build --no-restore
        dotnet run --no-build --project tests/Resma.Tests -- --output Detailed | tee teste
        grep -Eq 'skipped: +0' teste
        grep '^passed Fluxo.Turno ' teste
        dotnet run --no-build --project tests/Resma.Avaliacao -- gravado | tee placar
        grep -Fx 'regra 22/40 singular=22 erros=16,3,1' placar
        grep -Fx 'dicionário 31/40 singular=31 erros=7,2,1' placar
        grep -Fx 'direto 24/40 singular=25 erros=6,7,5' placar
        grep -Fx 'exemplos 22/40 singular=22 erros=12,6,2' placar
```

Na máquina, defina `CI_RESMA="resma-ci-$RANDOM-$RANDOM"`. Rode `docker compose -p "$CI_RESMA" -f compose.editorial.yaml run --rm -T livro` e confira o nome antes de `docker compose -p "$CI_RESMA" -f compose.editorial.yaml down -v`. A saída detalhada deve comprovar que `Fluxo.Turno` passou, com zero testes pulados. Excluir esse teste também deve quebrar a verificação. Troque um erro de unidade por um de quantidade no placar esperado para testar a sensibilidade do comparador, observe a falha e reponha a linha. A prova de navegador é outra execução. Uma falha de acesso à rede durante o restore não equivale a um teste reprovado.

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

## Uma venda que precisa sobreviver

Na entrega local use o turno real, sem depender do modelo. A rotina seguinte também permite fazer a experiência sem instalar o certificado no navegador. Ela usa duas contas de ensaio, nunca mostra senhas ou cookies, cria um número novo, lê a revisão, aprova, exige 201 na criação, 200 na repetição e o mesmo identificador de recibo nas duas respostas e no histórico. Os dados de sessão morrem com o contêiner. Execute somente no destino fictício do livro.

**Arquivo `entrega/plantao.sh`**

```bash
#!/bin/bash
set -euo pipefail
umask 077
url=https://localhost:8443
destino=proxy
ficha=$((RANDOM * 10000 + RANDOM + 100))
if (($#)); then
  [[ $# == 2 && $1 =~ ^[1-9][0-9]*$ && $2 =~ ^[a-f0-9-]{36}$ ]] || exit 1
  ficha=$1
  destino=app
fi
rota=/orcamentos/$ficha
http() {
  curl -sS --cacert /run/secrets/certificado --connect-to "localhost:8443:$destino:8443" \
    -b "$jar" -c "$jar" "$@"
}
entrar() {
  jar="/tmp/$1"
  touch "$jar"
  local oculto
  oculto=$(http -f "$url/entrar" | sed -n 's/.*__RequestVerificationToken" type="hidden" value="\([^"]*\)".*/\1/p')
  test -n "$oculto"
  local senha
  senha=$(cat "/run/secrets/$1")
  test -n "$senha"
  printf %s "$senha" | http -f -o /dev/null \
    --data-urlencode senha@- --data-urlencode "__RequestVerificationToken=$oculto" \
    -d "nome=$1" "$url/entrar"
  token=$(http -f "$url/sessao" | sed -n 's/.*"token":"\([^"]*\)".*/\1/p')
  test -n "$token"
}
post() {
  http -f -H "X-CSRF: $token" -H 'Content-Type: application/json' \
    -d "$2" "$url$1"
}
comprovar() {
  http -f "$url$rota/historico" > /tmp/historia
  grep -Fq "\"recibo\":{\"id\":\"$1\"" /tmp/historia
  local centavos valor
  centavos=$(sed -n 's/.*"total":\([0-9]*\).*/\1/p' /tmp/historia)
  [[ $centavos == 13800 || $centavos == 14100 ]] || exit 1
  printf -v valor 'R$ %d,%02d' "$((centavos / 100))" "$((centavos % 100))"
  http -f "$url/mesa?id=$ficha" > /tmp/mesa
  grep -Fq "<small>$1</small>" /tmp/mesa
  grep -Fq "id=\"total\">$valor</strong>" /tmp/mesa
}
entrar Clara
if (($#)); then
  comprovar "$2"
  echo "Ficha $ficha · recibo lido na aplicação"
  exit 0
fi
post "/orcamentos?numero=$ficha" '{"comprador":"Ipê","mensagens":["Três resmas e duas caixas de canetas","Centro"],"itens":[{"numero":1,"codigo":"P75-R","quantidade":3},{"numero":2,"codigo":"AZ-C","quantidade":2}],"bairro":"Centro","completo":true}'
foto=$(post "$rota/revisoes?revisao=1" '{}')
id=$(sed -n 's/^{"id":"\([^"]*\)".*/\1/p' <<< "$foto")
chave=$(sed -n 's/.*"chave":"\([^"]*\)".*/\1/p' <<< "$foto")
test -n "$id"
test -n "$chave"
corpo="{\"documento\":\"$id\",\"chave\":\"$chave\"}"
for codigo in 201 200; do
  recebido=$(http -f -H "X-CSRF: $token" -H 'Content-Type: application/json' \
    -d "$corpo" -o "/tmp/$codigo" -w '%{http_code}' "$url$rota/aprovacoes")
  test "$recebido" = "$codigo"
  grep -Fq "\"documento\":\"$id\"" "/tmp/$codigo"
done
recibo=$(sed -n 's/^{"id":"\([^"]*\)".*/\1/p' /tmp/201)
test -n "$recibo"
grep -Fq "\"id\":\"$recibo\"" /tmp/200
comprovar "$recibo"
entrar Bia
test "$(http -o /dev/null -w '%{http_code}' "$url$rota")" = 404
echo "Ficha $ficha · recibo $recibo · 201, 200 e acesso isolado"
```

Usamos a forma exata de JSON desta edição no leitor de terminal para que a prova caiba no SDK. Um cliente que sobreviva a versões diferentes deve desserializar os objetos como fizemos na integração. O serviço não precisa das senhas do banco ou de Davi e Nara.

**Em `compose.entrega.yaml`, substitua**

```yaml
  modelo:
```

**Por**

```yaml
  plantao:
    image: mcr.microsoft.com/dotnet/sdk:10.0.405
    profiles: [prova]
    secrets: [certificado, Clara, Bia]
    volumes: ["./entrega/plantao.sh:/prova.sh:ro"]
    entrypoint: ["bash","/prova.sh"]
  modelo:
```

Use `chmod +x entrega/plantao.sh`. Sem argumentos, o script escreve pelo proxy. Com número e recibo, ele lê pela aplicação no mesmo projeto de Compose, sem criar outra venda ou exigir outra porta no computador.

## Copiar e verificar

Use `./m validar` e `./m navegador`. Retome a entrega com `./m entregar`. Rode `./m destino run --rm -T --no-deps plantao`. Guarde o número e o recibo. Pare as edições de treino durante a comparação. Uma contagem de zero dos dois lados seria uma prova vazia. A cópia inclui dados de autenticação. Mantenha-a privada. Escolha um nome ainda livre. O bloco usa redirecionamento binário sem terminal interativo. Execute em Bash a partir da raiz do projeto.

```bash
read -rp 'Número da ficha do plantão: ' FICHA
read -rp 'Identificador do recibo impresso: ' RECIBO
(
set -euo pipefail
[[ $FICHA =~ ^[1-9][0-9]*$ && $RECIBO =~ ^[a-f0-9-]{36}$ ]]
RESMA_IMAGEM=$(cat .entrega/imagem)
export RESMA_IMAGEM
COPIA=".entrega/turno-$RANDOM-$RANDOM.dump"
RECUPERAR="resma-recuperar-$RANDOM-$RANDOM"
printf 'Recuperação %s, cópia %s\n' "$RECUPERAR" "$COPIA"
outra() { docker compose -p "$RECUPERAR" -f compose.entrega.yaml "$@"; }
consulta='SELECT r."Ficha",r."Id",r."Total",r."Documento",
 (SELECT count(*) FROM "AspNetUsers"),(SELECT count(*) FROM "Recibo"),d."Corpo"::text
 FROM "Recibo" r JOIN "Fichas" f ON f."Empresa"=r."Empresa" AND f."Id"=r."Ficha"
 JOIN "Documento" d ON d."Id"=r."Documento" AND d."Empresa"=r."Empresa"
 AND d."Ficha"=r."Ficha" AND d."Revisao"=r."Revisao"
 WHERE f."Aprovada" AND r."Empresa"=$$Aurora$$ AND r."Ficha"='$FICHA
antes=$(./m destino exec -T db psql -At -U postgres -d resma -c "$consulta")
[[ $antes == "$FICHA|$RECIBO|"* ]]
(umask 077; set -C; ./m destino exec -T db pg_dump -Fc -U postgres resma > "$COPIA")
./m destino exec -T db pg_restore -l < "$COPIA" | sed -n '1,12p'
outra up -d --wait db
outra exec -T db pg_restore -U postgres --exit-on-error --single-transaction -d resma < "$COPIA"
depois=$(outra exec -T db psql -At -U postgres -d resma -c "$consulta")
[[ $antes == "$depois" ]]
printf '%s\n' "$depois" | cut -d '|' -f1-6
outra up -d --wait app
outra run --rm -T --no-deps plantao "$FICHA" "$RECIBO"
outra down
)
```

O segundo projeto inicializa papéis e extensão antes de receber tabelas. Confira quatro contas e a mesma quantidade de recibos que havia no instante da cópia. Confira também a mesma ficha, o recibo, o total e o documento da revisão. A consulta compara os vínculos e o corpo inteiro do documento antes de iniciar a aplicação restaurada. Só os seis primeiros campos vão para o terminal. O plantão abre ainda a página da ficha e exige o identificador e o total do recibo. Esta prova é específica da cesta do plantão com valores de 13.800 ou 14.100 centavos. Um histórico correto não basta se o retrato restaurado estiver ilegível. O comando `outra` usa os mesmos arquivos locais de ensaio, inclusive as senhas, e um volume de dados independente. A restauração por si só não copia as chaves das sessões. Entre novamente. Depois o login e a leitura provam que Clara consegue consultar a venda. Um cabeçalho legível não comprova a restauração. Guarde o nome impresso no início. Em caso de falha, o bloco para e deixa a cópia para diagnóstico. Para pará-la, reponha `RECUPERAR` com aquele nome, exporte `RESMA_IMAGEM` como no bloco e rode `docker compose -p "$RECUPERAR" -f compose.entrega.yaml down`. O encerramento preserva os volumes. A recuperação nunca abriu outra porta 8443.

## Recuar sem apagar o turno

Guarde o identificador da r2. Faça a mudança em uma cópia dos fontes para gerar a nova imagem. Deixe `.nome`, `.perfil`, `.entrega` e os volumes na bancada original. Na raiz da cópia sem `bin` e `obj`, use `./m preparar`, `./m dotnet restore --locked-mode` e `./m dotnet tool restore`. Acrescente uma propriedade anulável `public string? Referencia { get; set; }` à classe `Ficha`, gere `./m dotnet ef migrations add Referencia --project src/Resma.Web`, confira o SQL e construa `./m imagem r3`. Volte à pasta original da entrega, onde estão os arquivos privados e a identificação da composição. Selecione `./m escolher r3` e faça `./m entregar`. O atalho já espera a prontidão e recria o proxy para resolver o endereço atualizado. Crie outra ficha com o plantão e guarde o novo recibo. Volte com `./m escolher r2` e `./m entregar`. A coluna opcional pode permanecer. A versão anterior deve ler tanto a primeira quanto a segunda ficha. Confirme com `./m destino run --rm -T --no-deps plantao "$FICHA" "$RECIBO"` para cada par. Confira o identificador local de r2 com `docker image inspect resma:r2 --format '{{.Id}}'` e compare com `cat .entrega/id-r2`. Desfaça o desvio voltando à árvore original do exercício. Não remova uma migração já aplicada de uma implantação compartilhada.

**Se a troca fosse destrutiva**, uma versão antiga talvez nem pudesse consultar a base. Planeje primeiro uma versão compatível com os dois formatos e só retire a coluna antiga quando encerrar a janela de retorno. Restaurar a cópia histórica em paralelo permite comparar as operações posteriores e decidir como reconciliá-las. Os pesos podem ser baixados novamente pelo identificador. A conversa da escola não pode.

[Sumário](Sum%C3%A1rio.md) · [O plantão da distribuidora](39%20-%20O%20plant%C3%A3o%20da%20distribuidora.md)
