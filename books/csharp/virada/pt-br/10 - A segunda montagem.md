# 10. A segunda montagem

O computador de homologação parou. Quem o configurou está de férias e ninguém lembra a sequência dos cliques. Você tem o projeto, a aprovação da imagem e uma hora antes da abertura da oficina. O que é possível reconstruir? O que estará perdido se o disco não voltar?

## O ambiente como uma decisão revisável

Já praticamos uma forma de **infraestrutura como código**. O Compose descreve serviços, dependências, endereços, volumes e verificações. Agora vamos usar essa descrição para detectar diferenças e convergir para um estado escolhido. Convergir significa chegar ao resultado pretendido a partir de estados iniciais diferentes. Testaremos um ambiente correto e outro em que um processo foi interrompido.

Separe quatro categorias antes de escrever o próximo comando.

| Elemento | Fonte para reconstrução | Limite |
| --- | --- | --- |
| Topologia | Arquivos de infraestrutura revisados | A rede precisa estar disponível |
| Aplicação | Artefato aprovado e sua referência | O registro precisa reter o conteúdo |
| Certificado e chave | Processo de emissão e guarda | Uma autoridade nova muda a confiança |
| Reservas | Dados persistidos e cópias recuperáveis | Recriar a tabela resulta em uma agenda vazia |

Em uma única máquina, o Compose pode criar a rede e os contêineres. Ele não compra um domínio, cria um computador novo nem garante redundância física. Em uma nuvem, usaria também uma ferramenta declarativa para a rede, os serviços gerenciados e as permissões, protegendo o estado dessa ferramenta. A escolha deve considerar a equipe de plantão, o custo de manter ambientes ociosos e a capacidade de recuperar dados. Duas cópias no mesmo host continuam sujeitas à perda do mesmo disco.

## Selecione a revisão antes de aplicar

Continue no palco do capítulo 9. Guarde o endereço original em outra variável. Usaremos o digest obtido de uma publicação local para orientar o Compose. Em uma entrega real essa referência viria do registro de aprovação da CI. Confira o retorno antes de exportar. Separar a atribuição de `export` evita esconder a falha de uma substituição de comando.

```bash
# Máquina A
etiqueta=$AZUL
fixa=$(./m registrar "$etiqueta")
echo "$?"
echo "$fixa"
export AZUL="$fixa"
```

Prossiga somente se a referência apontar para o registro de loopback e incluir o digest da revisão escolhida. A política `never` exigirá que ela já esteja presente localmente. O script fez o download na etapa anterior.

```bash
# Máquina A
docker compose -p "${COMPOSE_PROJECT_NAME:-virada}-palco" -f compose.palco.yaml config -q
docker compose -p "${COMPOSE_PROJECT_NAME:-virada}-palco" -f compose.palco.yaml --dry-run up -d azul porta registro
docker compose -p "${COMPOSE_PROJECT_NAME:-virada}-palco" -f compose.palco.yaml run --rm -T --entrypoint sh emissor -ec 'openssl verify -CAfile /publica/raiz.crt -verify_hostname oficina.test /certificados/porta.crt'
docker compose -p "${COMPOSE_PROJECT_NAME:-virada}-palco" -f compose.palco.yaml up -d --wait --wait-timeout 75 azul porta registro
docker compose -p "${COMPOSE_PROJECT_NAME:-virada}-palco" -f compose.palco.yaml exec -T porta nginx -t
docker compose -p "${COMPOSE_PROJECT_NAME:-virada}-palco" -f compose.palco.yaml run --rm --no-deps -T cliente curl -fsS --cacert /publica/raiz.crt https://oficina.test:8443/pronta
```

A primeira operação examina a configuração resolvida. A [simulação do Compose](https://docs.docker.com/reference/cli/docker/compose/) informa como espera executar as mudanças. Pode prever a recriação de azul porque trocamos a referência usada na declaração. A simulação não bloqueia o ambiente durante a análise nem executa o verificador de certificados. Outra pessoa pode mudar o estado depois dela.

A verificação do certificado ocorre em um contêiner efêmero. Com `--entrypoint sh` executamos a consulta no lugar da emissão. Depois, [up com espera](https://docs.docker.com/reference/cli/docker/compose/up/) aplica o modelo. O último pedido atravessa o DNS, valida o nome, passa pela porta e exige uma leitura no banco. O corpo pode vir vazio. Observe o retorno zero do curl.

## A primeira instalação também precisa funcionar

**Arquivo `ambiente`**

```bash
#!/usr/bin/env bash
set -euo pipefail
cd "$(dirname "$0")"
p() { docker compose -p "${COMPOSE_PROJECT_NAME:-virada}-palco" -f compose.palco.yaml "$@"; }
p config -q
case "${1:-}" in
  plano) p --dry-run up -d azul porta registro ;;
  aplicar)
    p run --rm -T --entrypoint sh emissor -ec '
      if [ ! -s /certificados/porta.crt ]; then sh /emitir.sh; fi
      test -s /certificados/porta.key
      openssl verify -CAfile /publica/raiz.crt -verify_hostname oficina.test /certificados/porta.crt'
    p up -d --wait --wait-timeout 75 azul porta registro
    p exec -T porta nginx -t
    p run --rm --no-deps -T cliente curl -fsS --retry 4 --retry-connrefused \
      --retry-delay 1 --max-time 5 --cacert /publica/raiz.crt https://oficina.test:8443/pronta
    echo "entrada pronta" ;;
  *) exit 2 ;;
esac
```

Existem duas escolhas discretas aqui. A primeira é emitir só quando falta o certificado do serviço. Um certificado presente, mas inválido, interrompe o processo para investigação. Uma chave ausente também deve bloquear a entrega. Emitir uma nova autoridade em toda execução invalidaria a confiança dos clientes sem necessidade.

A segunda é separar o plano da aplicação. O plano mostra apenas o que o Compose propõe para os serviços. A emissão inicial, a verificação do material criptográfico e a chamada HTTP ficam explícitas na segunda ação. A repetição da leitura é limitada para absorver uma atualização do DNS. Não aplicamos esse mecanismo indiscriminadamente a gravações.

```bash
# Máquina A
bash ambiente plano
bash ambiente aplicar
```

Procure `entrada pronta` e zero. Se a porta estiver de pé, mas o destino antigo ainda estiver no cache, uma tentativa pode receber um erro transitório. Uma falha persistente exige examinar o nome resolvido, a revisão selecionada e a prontidão da API antes de prosseguir.

**Em `m`, substitua**

```bash
  help) echo "versao | servir | publicar | subir | conferir | pronta | provar | sql | restaurar | auditar | imagem | inspecionar | conferir-imagem | ci | palco | https | registrar | dotnet | shell | down" ;;
```

**Por**

```bash
  help) echo "versao | servir | publicar | subir | conferir | pronta | provar | sql | restaurar | auditar | imagem | inspecionar | conferir-imagem | ci | palco | https | registrar | ambiente | dotnet | shell | down" ;;
  ambiente) exec bash ambiente "$@" ;;
```

## Aplique de novo e provoque uma diferença

```bash
# Máquina A
(
  set -e
  antes=$(./m palco ps -q azul)
  test -n "$antes"
  ./m ambiente aplicar
  depois=$(./m palco ps -q azul)
  test "$antes" = "$depois"
)
echo "$?"
```

Somente com retorno zero, continue na mesma máquina. Os parênteses limitam o efeito de `set -e` à prova. Sem a primeira verificação, duas respostas vazias poderiam parecer o mesmo contêiner. Se falhar, inspecione o estado com `./m palco ps` e recupere a azul antes de repetir.

```bash
./m palco stop azul
./m ambiente plano
./m ambiente aplicar
./m https https://oficina.test:8443/versao
```

O teste de igualdade compara o ID antes e depois da segunda aplicação sem mudança de entradas. Esperamos zero. Os contêineres temporários de verificação nascem de novo. O importante aqui é a estabilidade do serviço de longa duração. Depois de `stop`, o plano deve apontar trabalho pendente e a aplicação volta a iniciar a API. Na última consulta vimos `azul`.

Se a comparação falhar, imprima os dois IDs e confira se `AZUL` ou o arquivo de configuração mudou entre chamadas. Idempotência descreve o efeito desejado de repetir a mesma operação com as mesmas entradas. Ela não proíbe a ferramenta de substituir um recurso quando mudamos deliberadamente sua referência.

## Sua vez

O operador criou uma coluna manualmente no banco e alterou um arquivo montado do NGINX. Uma execução sem mudanças do Compose prova que o ambiente inteiro coincide com a intenção da equipe? Indique como descobriria cada diferença.

### Depois da tentativa

O banco guarda o esquema no volume. Eu compararia as migrações aplicadas e consultaria as colunas e restrições reais. Um arquivo montado pode ter mudado sem o processo ter recarregado a configuração. Eu verificaria a versão do arquivo, validaria a sintaxe e testaria o comportamento pela entrada. Um plano vazio é evidência sobre os recursos que a ferramenta acompanha. No capítulo seguinte vamos controlar explicitamente a diferença mais perigosa, aquela que sobrevive à troca de imagem.

[Voltar ao sumário](Sum%C3%A1rio.md)
