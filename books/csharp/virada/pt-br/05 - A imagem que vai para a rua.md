# 5. A imagem que vai para a rua

O plantonista copia a pasta de publicação para o servidor. Antes de terminar, alguém reinicia a API. As bibliotecas que já chegaram pertencem à candidata de hoje. As que faltam ainda são de ontem. Que versão o pedido de Bia vai encontrar?

Uma estratégia possível é publicar em diretórios separados, verificar o novo diretório e só então mudar a referência que o servidor usa. É uma boa opção quando controlamos uma máquina e o runtime instalado atende às duas versões. Para o Virada vamos transportar também o runtime e sua base de execução em uma imagem. Pagaremos em armazenamento, distribuição e manutenção dessa base. Em troca, poderemos iniciar a mesma unidade em ambientes diferentes.

## O que pode entrar na construção

Parta do capítulo 4. Veja mentalmente o que existe ao redor de `Virada.csproj`. Há uma pasta `saida`, caches locais, arquivos de compilação e um script que controla a bancada. O ponto final de `docker build` vai indicar a raiz inteira como contexto. Antes de permitir a cópia, reduza esse conjunto.

**Arquivo `.dockerignore`**

```text
**
!Dockerfile
!Virada/
Virada/**
!Virada/Virada.csproj
!Virada/packages.lock.json
!Virada/*.cs
```

A primeira regra exclui tudo. As exceções permitem o arquivo de construção, o diretório de fontes e, dentro dele, o projeto, o lock e as unidades C# daquele nível. A ordem das regras importa. Se criar uma subpasta de código no futuro, ajuste aqui e na instrução de cópia. Um build que omite um arquivo de configuração opcional pode terminar sem erros e ainda executar com uma opção inesperada.

Arquivos de credenciais devem permanecer fora do contexto. Copiar um segredo para uma camada e apagá-lo na seguinte deixa uma cópia nas camadas anteriores. A chave da oficina continua entrando somente em tempo de execução pelo volume. A identificação da revisão, ao contrário, é informação pública no nosso laboratório.

## Dois sistemas de arquivos

**Arquivo `Dockerfile`**

```dockerfile
FROM mcr.microsoft.com/dotnet/sdk:10.0.405 AS compilar
WORKDIR /src
COPY Virada/Virada.csproj Virada/packages.lock.json Virada/
RUN dotnet restore Virada --locked-mode -p:NuGetAudit=true -p:NuGetAuditMode=all -warnaserror
COPY Virada/*.cs Virada/
ARG REVISAO
RUN test -n "$REVISAO" && dotnet publish Virada -c Release --no-restore \
    -warnaserror -p:InformationalVersion="$REVISAO" -o /app

FROM mcr.microsoft.com/dotnet/aspnet:10.0.16
WORKDIR /app
ARG REVISAO
LABEL org.opencontainers.image.revision=$REVISAO
COPY --from=compilar /app .
USER $APP_UID
ENTRYPOINT ["dotnet", "Virada.dll"]
CMD ["servir"]
```

Percorra o arquivo com dois lápis. Com o primeiro, marque as instruções até o segundo `FROM`. O SDK recebe o projeto e o lock antes das fontes. Quando muda apenas um arquivo C#, o Docker pode reutilizar a etapa que restaurou pacotes. A publicação encontra os pacotes preparados e incorpora a revisão passada ao MSBuild. Exigimos valor não vazio. Use identificadores de revisão simples e confiáveis como `rc1`.

Com o segundo lápis, marque as instruções restantes. O novo estágio parte da imagem com o runtime do ASP.NET Core. A passagem entre os dois acontece em `COPY --from=compilar`. O SDK e o diretório de trabalho anterior ficam para trás. A declaração de `ARG` se repete porque queremos usar a mesma entrada também nesse estágio, para gravar um rótulo.

`USER` escolhe a conta disponibilizada pela imagem. `ENTRYPOINT` fixa o executável e a DLL. `CMD` fornece o argumento padrão `servir`. Se passarmos `versao rc1` no fim de `docker run`, trocaremos os argumentos e manteremos a DLL. É assim que faremos uma primeira verificação sem rede, sem banco e sem iniciar um segundo servidor.

Compare os [estágios de construção do Docker](https://docs.docker.com/build/building/multi-stage/) com o [empacotamento de aplicações .NET](https://learn.microsoft.com/en-us/dotnet/core/docker/build-container). Desenhe uma seta para cada caminho copiado. O que exatamente atravessou a fronteira?

## A etiqueta e o conteúdo

```bash
# Máquina A
imagem="virada-${COMPOSE_PROJECT_NAME:-virada}:rc1"
docker build --build-arg REVISAO=rc1 -t "$imagem" .
docker image inspect --format '{{.Id}} usuário={{.Config.User}} revisão={{index .Config.Labels "org.opencontainers.image.revision"}}' "$imagem"
```

A variável inclui o nome do projeto Compose para separar bancadas. Mantenha este terminal aberto. O ponto no fim do build oferece o contexto filtrado. `-t` associa uma etiqueta local ao resultado. `inspect` consulta metadados no mecanismo do Docker sem iniciar um contêiner. Guarde o identificador completo que começa em `sha256` e observe os campos `usuário=1654 revisão=rc1`.

| Dado | Pergunta respondida | Limite |
| --- | --- | --- |
| Etiqueta rc1 | Qual referência humana pedi? | Pode apontar para outro resultado amanhã |
| ID local | Qual objeto o meu Docker resolveu? | O endereço de distribuição no registro precisa de verificação própria |
| Rótulo | Que revisão o build afirma ter empacotado? | Pode conter uma afirmação errada |
| Resposta da DLL | Que versão o processo leu? | Depende de como a versão foi incorporada |

O rótulo e a DLL recebem a mesma entrada. Concordarem ajuda a detectar erro de empacotamento. Não são testemunhas independentes da origem do código. Se alguém fornecer `rc1` para o diretório errado, os dois podem concordar e a revisão real ser outra. Ao integrar com um repositório, derive o identificador do código efetivamente obtido e registre a relação com o artefato.

```bash
# Máquina A
docker run --rm --network none "$imagem" versao rc2
echo "$?"
docker run --rm --network none "$imagem" versao rc1
echo "$?"
```

```text
versão=rc1 linux=True raiz=False
10
versão=rc1 linux=True raiz=False
0
```

O primeiro teste falha pela comparação da revisão. Se receber 11, verifique a conta selecionada no estágio final antes de investigar a versão. Se a execução falhar procurando a chave da oficina, confirme que substituiu o argumento padrão e que a leitura da chave só ocorre ao criar o servidor. `--network none` nos ajuda a descobrir dependências desnecessárias nesse caminho curto.

## O que a segunda construção deixou de fazer

**Em `m`, substitua**

```bash
  help) echo "versao | servir | publicar | subir | conferir | pronta | provar | sql | restaurar | auditar | dotnet | shell | down" ;;
```

**Por**

```bash
  help) echo "versao | servir | publicar | subir | conferir | pronta | provar | sql | restaurar | auditar | imagem | inspecionar | conferir-imagem | dotnet | shell | down" ;;
  imagem|inspecionar|conferir-imagem)
    [[ ${1:-} =~ ^[a-z0-9][a-z0-9.-]{0,39}$ ]] || exit 2
    imagem="virada-${COMPOSE_PROJECT_NAME:-virada}:$1"
    case "$acao" in
      imagem) exec docker build --build-arg REVISAO="$1" -t "$imagem" . ;;
      inspecionar) exec docker image inspect --format '{{.Id}} usuário={{.Config.User}} revisão={{index .Config.Labels "org.opencontainers.image.revision"}}' "$imagem" ;;
      conferir-imagem) exec docker run --rm --network none "$imagem" versao "${2:-$1}" ;;
    esac ;;
```

```bash
# Máquina A
./m imagem rc1
./m inspecionar rc1
./m conferir-imagem rc1 rc2
echo "$?"
./m conferir-imagem rc1
./m imagem "rc 1"
echo "$?"
```

A última tentativa deve sair com 2 por conter espaço. A expressão regular restringe a identificação a até quarenta caracteres simples. O script aceita uma revisão esperada diferente da etiqueta para que o teste negativo continue acessível.

Procure `CACHED` na segunda construção. Se a restauração vier do cache, qual é a idade da última consulta de alertas? Um boletim de segurança publicado hoje não altera o conteúdo do arquivo de projeto. As [regras de invalidação do Docker](https://docs.docker.com/build/cache/invalidation/) explicam a diferença entre repetir o comando e executar novamente cada instrução. Compare também os IDs. Metadados de construção podem variar mesmo com camadas reaproveitadas. Registre o resultado observado sem exigir igualdade entre duas construções independentes.

## Sua vez

Bia precisa da correção agora. A equipe propõe construir uma imagem para testar e construir de novo na máquina de destino com a mesma etiqueta. Qual informação pode mudar sem nenhuma alteração no código? Como reduziria esse risco?

### Depois da tentativa

A base pode ter sido atualizada sob a mesma etiqueta. O ambiente e os metadados de construção também podem variar. Eu testaria a imagem produzida uma vez e promoveria aquela unidade identificada, com uma política explícita de atualização das bases. Fixar a base por digest ajuda a controlar quando ela muda e traz a responsabilidade de acompanhar correções.

Por enquanto, sabemos iniciar um processo e ler sua revisão. Falta fazer essa imagem abrir a agenda e devolver recibos HTTP em uma rede limpa, sem tocar no banco de estudo.

[Voltar ao sumário](Sum%C3%A1rio.md)
