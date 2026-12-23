# Grade Onze · aprovação do software como base do livro

**Decisão registrada em 23 de dezembro de 2026. Entrega 08 de 08 concluída.** O responsável pelo produto aprovou a revisão [aa5aee8](https://github.com/caranguejo-mg/grade-onze/commit/aa5aee8697093a558381a2ec7251829b62564dec) após a simulação automatizada da [v021](versoes/v021.md). A decisão encerra a etapa de criação do software.

> Aprovo o software como base do livro

Esta aprovação vale para a referência técnica e didática do projeto. A escrita do livro não foi iniciada. O piloto com pessoas foi cancelado. A operação comercial permanece bloqueada. Não houve autorização para cobrar, publicar a aplicação ou envolver participantes.

## Revisão aprovada

| Referência | Identificação |
| --- | --- |
| Repositório | [caranguejo-mg/grade-onze](https://github.com/caranguejo-mg/grade-onze) |
| Commit aprovado | `aa5aee8697093a558381a2ec7251829b62564dec` |
| Árvore Git conferida | `5f740fe143dc56a60ce35cc09157f840499dc43d` |
| Código e imagens verificados | [9ff512a](https://github.com/caranguejo-mg/grade-onze/commit/9ff512a842744a0bcca88b24c60aeb8f6cf5d7b8) · OpenAPI 0.20.0 · banco `0040_art_authors` |
| Registro da entrega | [PR #36 e conferência do squash](https://github.com/caranguejo-mg/grade-onze/pull/36#issuecomment-7984477375) · [CI da main](https://github.com/caranguejo-mg/grade-onze/actions/runs/51279933079) |
| Responsáveis | Decisão do responsável pelo produto nesta conversa. Verificação técnica por Codex e três agentes. |

## O que foi demonstrado

As cinco compras em base vazia somaram R$ 769,50 em pagamentos fictícios, com uma captura e uma reserva por pedido. As duas campanhas passaram juntas. As duas recuperações da expedição preservaram a relação entre a peça original e a substituta. A restauração incluiu dois testes de aceite e 183 integrações. A operação isolada até o reparo seletivo durou 137 segundos.

O [relatório submetido à decisão](grade-onze-etapa-08-simulacao.md) foi preservado como estava antes da aprovação. Esta ficha substitui a indicação de decisão pendente naquele relatório. As tentativas que excederam o tempo, as repetições, os limites de validação humana e as exigências comerciais continuam documentados.

## Como recuperar a referência

Em um novo diretório, use Git e Docker. Os comandos abaixo selecionam o commit aprovado mesmo que a main mude.

```sh
git clone https://github.com/caranguejo-mg/grade-onze.git grade-onze-referencia
cd grade-onze-referencia
git switch --detach aa5aee8697093a558381a2ec7251829b62564dec
git rev-parse HEAD
git rev-parse 'HEAD^{tree}'
```

Compare os dois identificadores com a tabela acima. O [anexo da simulação](grade-onze-etapa-08-reproducao.md) parte de `9ff512a` porque esse foi o código executado antes da inclusão dos cinco documentos do PR #36. A [análise do extrato](grade-onze-etapa-08-extrato.md) explicita o tamanho da amostra e a diferença entre o indicador do navegador e a chegada dos dados.

## Integridade dos arquivos avaliados

Na pasta deste documento, o bloco abaixo usa o formato de `sha256sum`.

```text
f4e680f9fa339daee462638e8d33a75beae9c4b335b7a64c87c726f2b3e50d7c  versoes/v021.md
cdb861804f13c3beac4c54cd36eddcc51fbeb8cbdf85b162101aeb32038c0173  grade-onze-etapa-08-simulacao.md
cd309abdf7871b219e7bbe05bdac20f85401fb4a89cc221620cfc753629c0988  grade-onze-etapa-08-reproducao.md
294170650e7bc3eaa029127e92e8b40afe171459b86823c1f7aa7af37d6177d1  grade-onze-etapa-08-extrato.md
```
