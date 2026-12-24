# 9. A etiqueta que mudou de lugar

Às 17h50 a revisão azul passou. Às 17h55 alguém enviou outra imagem com a etiqueta `atual`. Às 18h dois servidores receberam a ordem de instalar `atual`. Um tinha uma cópia local. O outro acabou de baixar a imagem. Os dois estão executando a revisão aprovada?

## A etiqueta e o recibo de entrega

Uma imagem tem camadas de conteúdo e uma descrição que permite encontrá-las. Um registro armazena esse material sob um nome de repositório. Uma etiqueta é uma referência conveniente que pode mudar, conforme a política do registro. O **digest** identifica o conteúdo do manifesto ou índice referenciado. Para mudar esse conteúdo, a referência por digest também precisa mudar.

Pense numa publicação para mais de uma arquitetura. Um índice pode apontar para manifestos distintos para cada plataforma. Registrar o digest do índice preserva a seleção disponível. Para saber o que uma máquina específica executou, registre também plataforma, manifesto selecionado e identificação observada no processo. Evite presumir que o ID local e o digest do registro são sempre intercambiáveis.

## Um registro na própria máquina

Continuamos no Bash da etapa anterior com `AZUL` e `VERDE` definidos. Este registro não tem autenticação nem TLS. A porta é vinculada exclusivamente ao loopback da máquina de laboratório, com número escolhido pelo Docker. Outros processos locais e serviços na rede compartilhada ainda podem alcançá-lo. Use só imagens fictícias em máquina de confiança e um Docker recente com contexto local.

**Em `compose.palco.yaml`, substitua**

```yaml
  cliente:
    image: mcr.microsoft.com/dotnet/sdk:10.0.405
    user: "1654:1654"
    volumes:
      - publica:/publica:ro
volumes:
```

**Por**

```yaml
  registro:
    image: registry:3.0.0
    ports:
      - "127.0.0.1::5000"
    volumes:
      - camadas:/var/lib/registry
  cliente:
    image: mcr.microsoft.com/dotnet/sdk:10.0.405
    user: "1654:1654"
    volumes:
      - publica:/publica:ro
volumes:
  camadas:
```

O volume preserva as camadas entre reinícios. Se recriar o contêiner, a porta publicada pode mudar. Repita a descoberta do endereço nesse caso. Revise o [escopo das portas publicadas](https://docs.docker.com/engine/network/port-publishing/) e as [opções de implantação do registro](https://distribution.github.io/distribution/about/deploying/) antes de considerar qualquer ambiente compartilhado.

```bash
# Máquina A
docker compose -p "${COMPOSE_PROJECT_NAME:-virada}-palco" -f compose.palco.yaml up -d registro
endereco=$(docker compose -p "${COMPOSE_PROJECT_NAME:-virada}-palco" -f compose.palco.yaml port registro 5000)
echo "$endereco"
```

Pare se o resultado não tiver o formato `127.0.0.1` seguido de dois-pontos e uma porta numérica. Não prossiga com uma variável vazia. É o mecanismo Docker local que vai buscar o destino. O nome `registro` visível aos contêineres não é o endereço escolhido para esse cliente.

```bash
# Máquina A
repo="$endereco/oficina"
docker tag "$AZUL" "${repo}:atual"
docker push "${repo}:atual"
docker image inspect --format '{{range .RepoDigests}}{{println .}}{{end}}' "${repo}:atual"
```

`tag` cria outra referência local para o mesmo objeto. [push](https://docs.docker.com/reference/cli/docker/image/push/) transfere o que falta e atualiza a etiqueta no destino. Guarde a linha terminada em `@sha256:` e 64 dígitos hexadecimais desse repositório. Se a imagem tiver outros destinos, use apenas o que começa exatamente pelo endereço descoberto e `/oficina@`.

Antes de automatizar, copie essa linha inteira quando o comando `read` aguardar sua entrada.

```bash
# Máquina A
read -r original
docker pull "$original"
docker run --rm --network none "$original" versao azul
```

Espere `versão=azul` e zero. Um [pull por digest](https://docs.docker.com/reference/cli/docker/image/pull/) ainda pode reutilizar camadas locais. A mensagem de que tudo já estava atualizado é válida. O experimento verifica a identidade solicitada, sem medir quantos bytes cruzaram a rede.

## Transforme a anotação em uma saída verificável

**Arquivo `registrar`**

```text
#!/usr/bin/env bash
set -euo pipefail
cd "$(dirname "$0")"
origem=${1:?Informe a imagem local}
docker image inspect "$origem" >/dev/null
endereco=$(docker compose -p "${COMPOSE_PROJECT_NAME:-virada}-palco" -f compose.palco.yaml port registro 5000)
[[ $endereco =~ ^127\.0\.0\.1:[0-9]+$ ]] || exit 2
repo="$endereco/oficina"
docker tag "$origem" "$repo:atual"
docker push "$repo:atual" >&2
ref=$(docker image inspect --format '{{range .RepoDigests}}{{println .}}{{end}}' "$repo:atual" |
  while read -r linha; do
    if [[ $linha == "$repo@sha256:"* ]]; then echo "$linha"; fi
  done)
[[ $ref =~ ^127\.0\.0\.1:[0-9]+/oficina@sha256:[a-f0-9]{64}$ ]] || exit 3
docker pull "$ref" >&2
obtida=$(docker image inspect --format '{{.Id}}' "$ref")
esperada=$(docker image inspect --format '{{.Id}}' "$origem")
test -n "$obtida"
test "$obtida" = "$esperada"
echo "$ref"
```

O script consulta a porta a cada vez e recusa outro destino. O progresso vai para a saída de erro para que a saída padrão contenha uma única referência. A expressão regular rejeita valores vazios e múltiplas linhas. O script lê em comandos separados o ID da imagem recuperada e o ID da imagem oferecida ao registro. Se uma consulta falhar, o Bash interrompe a execução antes da comparação. Comparar duas saídas vazias poderia sugerir igualdade sem identificar imagem alguma. O ensaio pressupõe um único escritor local. Em uma equipe, use uma referência exclusiva por execução, confira o digest devolvido pela publicação e aplique uma política de imutabilidade.

**Em `m`, substitua**

```bash
  help) echo "versao | servir | publicar | subir | conferir | pronta | provar | sql | restaurar | auditar | imagem | inspecionar | conferir-imagem | ci | palco | https | dotnet | shell | down" ;;
```

**Por**

```bash
  help) echo "versao | servir | publicar | subir | conferir | pronta | provar | sql | restaurar | auditar | imagem | inspecionar | conferir-imagem | ci | palco | https | registrar | dotnet | shell | down" ;;
  registrar) exec bash registrar "$@" ;;
```

## Mude a etiqueta de propósito

O código das duas imagens ainda é o mesmo. Vamos variar a identificação embutida para isolar o efeito de trocar a etiqueta. Na primeira linha guardamos a referência azul novamente. Depois publicamos a verde no mesmo endereço.

```bash
# Máquina A
original=$(bash registrar "$AZUL")
docker build --build-arg REVISAO=verde -t "$VERDE" .
segunda=$(./m registrar "$VERDE")
docker pull "${repo}:atual"
docker run --rm --network none "${repo}:atual" versao azul
echo "$?"
docker pull "$original"
docker run --rm --network none "$original" versao azul
docker run --rm --network none "$segunda" versao verde
```

A tentativa intermediária deve mostrar `versão=verde` e retorno 10. As duas execuções pelos digests salvos devem retornar zero para as respectivas identidades. A API que já estava em execução não foi substituída. Confira com `./m https https://oficina.test:8443/versao`. Ela continua azul.

Se a tentativa intermediária retornar zero, veja se a segunda publicação terminou e se `repo` ainda aponta para a porta em uso. Se o segundo download falhar, recupere a disponibilidade do registro antes de tirar conclusões sobre a versão. Não habilite registros inseguros em toda a máquina para contornar uma falha de endereço.

## Sua vez

O registro expurga imagens sem etiqueta depois de vinte e quatro horas. A oficina quer poder recuar durante sete dias. Basta guardar o digest no relatório de aprovação? Escolha duas mudanças na operação.

### Depois da tentativa

O identificador permite reconhecer o conteúdo, mas não o mantém disponível. Eu protegeria os artefatos aprovados durante toda a janela de recuo e ensaiaria sua recuperação em um executor sem cache. Também associaria a aprovação à revisão de origem e a um emissor confiável. Um digest válido de uma imagem não autorizada continua sendo um digest válido.

No próximo capítulo vamos aplicar essa identidade a uma descrição repetível do ambiente. Se fechou o terminal, recupere as variáveis das imagens como no capítulo 7. A referência azul pode ser registrada novamente a partir da imagem local correta.

[Voltar ao sumário](Sum%C3%A1rio.md)
