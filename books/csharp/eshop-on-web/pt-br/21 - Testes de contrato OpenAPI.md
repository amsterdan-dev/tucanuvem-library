# 21. Teste a compatibilidade do contrato OpenAPI

## Mapa do capítulo

- Distinguir o documento OpenAPI atual de uma versão base usada por consumidores.
- Comparar o contrato gerado pela API com o documento salvo no repositório.
- Usar o oasdiff para aceitar uma extensão opcional e detectar uma rota removida.
- Entender o que essa comparação acrescenta aos testes de integração e E2E.

## Trate a API como uma interface que tem usuários

O storefront abre o detalhe do pedido com `GET /api/orders/{id}`. Uma pessoa que mantém outro consumidor desse endpoint pode atualizar o código mais tarde. Se apagarmos essa rota, a nova versão do backend pode compilar e o frontend do mesmo commit até passar nos testes, mas um consumidor antigo ainda chamará o caminho anterior. O OpenAPI registra esse caminho e os parâmetros e respostas que a operação publica. Um teste de contrato compara o que prometemos antes com o que estamos propondo agora.

Baixe o anexo do capítulo e aplique na raiz da loja. Ele acrescenta o comparador e as cópias de exercício. Não é necessário alterar o banco ou regenerar migrations. [Arquivos do capítulo 21](arquivos/eshop-capitulo-21.tar.gz)

```bash
archive="$HOME/Downloads/eshop-capitulo-21.tar.gz"
./m listar "$archive"
./m aplicar "$archive"
```

Há duas verificações com perguntas diferentes. A comparação **ao vivo** comprova que `contracts/openapi.json` representa a API que está rodando. A comparação de **compatibilidade** pergunta se alguém que usa a versão anterior pode chamar a nova da mesma forma. Uma extensão opcional pode gerar um documento diferente sem invalidar os usos antigos. Uma remoção de rota pode tornar inválida uma chamada que já existia.

## Dê um papel a cada teste da fronteira

| Observação | Ferramenta | O que precisa ser verificado |
| --- | --- | --- |
| O artefato salvo parece desatualizado | Exportação do OpenAPI e comparação de JSON | A especificação refletida pela API corresponde ao arquivo que o Orval usa como entrada. |
| Uma funcionalidade pode quebrar um consumidor antigo | oasdiff `breaking` | A versão nova é comparada com a base que o consumidor já recebeu. |
| O campo veio correto numa compra concreta | Integração ou Playwright | O backend devolve o resultado observado no fluxo real. |

O comparador recebe a **base primeiro** e a **revisão depois**. Retirar uma rota é uma quebra nessa direção. Comparar na direção oposta faria a ferramenta ver a rota reaparecer como adição. Em um pull request, um fluxo pode ler `contracts/openapi.json` da revisão base do Git e comparar com o contrato exportado da alteração. A exportação deve acontecer antes da comparação para que ela use a API feita naquele commit. [CLI do oasdiff](https://www.oasdiff.com/docs/getting-started)

Abra o contrato atual em `contracts/openapi.json`. Procure `/api/orders`, siga a referência do corpo de `post` e confira `confirmedItems` entre os campos obrigatórios. A aula 13 introduziu as consultas e a 14 acrescentou esse POST já com o campo obrigatório. Cada atualização substitui o arquivo local, por isso este exemplo pode ser estudado mesmo sem guardar os contratos anteriores. Para quem consumia apenas as consultas do 13, houve uma adição. Agora imagine outra loja que já aceitava esse mesmo POST sem o campo. Torná-lo obrigatório quebraria os clientes que ainda enviam o formato anterior. Em uma API com equipes independentes, combine uma versão ou uma janela de migração antes da mudança.

## Exercícios

### 1. Compare a API em execução com o contrato salvo

Se a loja estiver parada, suba as imagens com `bash scripts/setup-local.sh`. Use `./m node` do capítulo 6. Ajuste `SHOP_API_BASE` se publicou a API em outra porta.

```bash
mkdir -p .local
./m curl -fsS --retry 20 --retry-all-errors --retry-delay 1 \
  "${SHOP_API_BASE:-http://127.0.0.1:5214}/openapi/v1.json" -o .local/openapi-observado.json
./m node tests/contract/compare-live.mjs contracts/openapi.json .local/openapi-observado.json
```

Se você retomou pelo pacote 20 em outra porta, olhe primeiro o campo `servers` nos dois arquivos. A cópia de estudo usa `http://127.0.0.1:5214/`. Mudar a origem altera o documento. Confira que essa é a única diferença antes de gerar a sua cópia local com `./m refresh`.

O script compara os objetos JSON, dispensando diferenças apenas de indentação ou de ordem das propriedades. Se a comparação falhar após uma alteração deliberada, leia as diferenças antes de atualizar o artefato. `./m refresh` exporta o documento, regenera o cliente e compila o storefront. No container do build, o TanStack gera `routeTree.gen.ts` antes de o TypeScript verificar os tipos. Para reproduzir a parte do frontend diretamente no workspace, gere o cliente e a árvore antes do typecheck.

```bash
./m npm run generate:client
./m npm run build
./m npm run check
```

### 2. Faça uma mudança compatível e outra que quebre a API

Considere uma pessoa com a versão antiga da vitrine aberta. Ela ainda chama o endereço do detalhe do pedido. Qual documento representa a promessa que essa página conhece? Coloque-o primeiro. Se inverter a comparação, uma remoção passa a parecer uma adição. O script monta os arquivos como somente leitura no container do oasdiff. Quando o caminho é relativo, o Bash acrescenta a pasta atual antes da montagem. Você pode usar nomes com espaços entre aspas sem instalar `realpath`.

```bash
bash tests/contract/check-breaking-change.sh
```

O script usa o Node no Docker para produzir duas cópias temporárias. A primeira acrescenta `view`, um parâmetro opcional ao `GET /api/orders`. A segunda remove `/api/orders/{id}`. Essas cópias são documentos de teste. Nenhuma delas habilita um parâmetro ou remove uma rota da aplicação que está rodando.

`scripts/check-contract.sh` monta os dois documentos somente para leitura num container com `oasdiff` `v1.45.0`, sem acesso de rede durante a comparação. O documento idêntico e a extensão opcional precisam sair com código zero. A remoção precisa sair com código `1` e mostrar `api-path-removed`. Verificar também o diagnóstico detecta a condição que buscamos, mesmo que outro erro pudesse fazer o comando sair com código diferente de zero.

### 3. Leia a quebra pelo ponto de vista do cliente

Imagine que decidimos trocar `postalCode` de campo opcional para obrigatório numa integração já usada. Quem ainda envia a mensagem antiga consegue chamar o serviço? E se adicionarmos um campo de resposta que os clientes podem ignorar? Explique como ensaiaria a migração e quais partes precisariam de teste de comportamento, como a forma de normalizar endereços. A comparação de schema encontra mudanças no contrato escrito. Ela não substitui observar o que uma operação faz com dados concretos.

## Confira e guarde

Guarde o contrato, o cliente gerado e os scripts. O projeto pode mudar internamente e continuar provando o que cada consumidor espera. Encerre o laboratório com `docker compose down` quando terminar. No próximo capítulo vamos seguir uma compra pelo trace e pelas métricas do serviço.

[Voltar ao capítulo 20](20%20-%20Integracao%20e%20E2E.md) · [Sumário](Sum%C3%A1rio.md) · [Ir ao capítulo 22](22%20-%20Traces%20e%20metricas%20no%20Grafana.md)
