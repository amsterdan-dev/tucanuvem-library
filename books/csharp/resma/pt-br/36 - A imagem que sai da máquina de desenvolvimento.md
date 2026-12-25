# 36. A imagem que sai da máquina de desenvolvimento

Coloque numa lista o que só existe para construir o Resma. SDK, compilador, testes, fontes e cache de pacotes. Faça outra com o que a página precisa para abrir. Código publicado, runtime ASP.NET, políticas incorporadas e arquivos estáticos. Onde ficariam o banco, os pesos e as senhas? Fora das duas listas de arquivos que acompanham a imagem.

## Reduza o contexto antes da cópia

O Docker lê o contexto antes de executar `COPY`. Se houver uma cópia do banco na pasta, excluí-la apenas do estágio final seria tarde para enviá-la a um construtor remoto. Permita só as entradas necessárias.

**Arquivo `.dockerignore`**

```text
**
!Directory.Build.props
!Resma.slnx
!src/
!src/**
!tests/
!tests/**
**/bin/
**/obj/
**/*.dump
**/*.pfx
**/*.env
```

**Arquivo `Dockerfile`**

```text
FROM mcr.microsoft.com/dotnet/sdk:10.0.405 AS oficina
WORKDIR /work
COPY . .
RUN test -s src/Resma.Web/packages.lock.json && \
    test -s tests/Resma.Tests/packages.lock.json && \
    test -s tests/Resma.Avaliacao/packages.lock.json && \
    dotnet restore Resma.slnx --locked-mode
RUN dotnet build Resma.slnx -c Release --no-restore
RUN dotnet run -c Release --no-build --project tests/Resma.Tests
RUN dotnet publish src/Resma.Web -c Release --no-build -o /saida

FROM mcr.microsoft.com/dotnet/aspnet:10.0.16 AS final
ARG REVISAO=local
LABEL org.opencontainers.image.revision=$REVISAO
ENV ASPNETCORE_ENVIRONMENT=Production
WORKDIR /app
COPY --from=oficina /saida/ ./
RUN mkdir /chaves && chown app:app /chaves
USER app
ENTRYPOINT ["dotnet","Resma.Web.dll"]
```

A restauração anterior gerou um `packages.lock.json` em cada projeto. Guarde os três com o código. O primeiro teste de cada arquivo, `test -s`, exige que exista e tenha conteúdo. Para que essa etapa se `--locked-mode` já recusa uma divergência? No SDK desta edição, com a geração de locks habilitada, a restauração pode criar um lock ausente. Aí perdemos justamente a lista de versões que queríamos conferir. Confira as mudanças dos locks antes de aceitar uma atualização. A etapa de testes dentro do build não tem banco. Execute a integração separada. A imagem final recebe só `/saida`. O usuário de execução pode escrever no diretório reservado às chaves da sessão.

**Em `m`, substitua**

```bash
  preparar) dc build dev ;;
```

**Por**

```bash
  preparar) dc build dev ;;
  imagem) docker build --build-arg REVISAO="$1" -t "resma:$1" . ;;
```

Antes de construir, confira as etiquetas locais com `docker image ls resma`. Reserve três nomes livres para esta sequência. Se `r1`, `r2` ou `r3` já estiver em uso, escolha outro nome e faça a mesma troca nos próximos capítulos.

```bash
./m testar
./m integrar
docker build --build-arg REVISAO=r1 -t resma:r1 .
docker image inspect resma:r1 --format '{{.Id}} {{.Config.User}}'
docker run --rm --network none --entrypoint sh resma:r1 -ec \
  'id; dotnet --list-runtimes; test -z "$(dotnet --list-sdks)"; test -f wwwroot/mesa.js; test -f wwwroot/leitura.js; test -f wwwroot/mesa.css; test ! -d /work; test ! -d /app/src'
```

O módulo `mesa.js` importa `leitura.js`. Se faltar o segundo, o navegador pode exibir o pedido e deixar os botões sem resposta. Por isso conferimos os dois arquivos e a folha de estilo na imagem final. Agora `./m imagem r2` repetiria a construção com outra revisão. A etiqueta pode ser movida. Guarde o identificador da imagem que efetivamente passou.

**Faça o build recusar uma inconsistência.** Em uma cópia de estudo, renomeie `src/Resma.Web/packages.lock.json` e repita a construção. Ela deve parar antes de restaurar. Devolva o nome original e reconstrua. Em seguida, retire uma referência de pacote do projeto web sem mudar o lock e reconstrua. A restauração travada deve parar antes dos testes. Restaure o arquivo. Se o build só falhar no deploy porque a aplicação procura `/work`, confira a inclusão dos documentos e o diretório dos arquivos estáticos. No próximo capítulo vamos acrescentar as operações de inicialização e construir a revisão que vai à bancada de entrega.

[Sumário](Sum%C3%A1rio.md) · [Primeiro o banco, depois o atendimento](37%20-%20Primeiro%20o%20banco%2C%20depois%20o%20atendimento.md)
