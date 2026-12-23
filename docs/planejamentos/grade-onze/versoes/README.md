# Histórico do planejamento do marketplace

**Versão de trabalho** · [v023](v023.md) · [Abrir o planejamento atual](../arquitetura-marketplace-2026-2027.md)

Cada linha guarda uma cópia integral em Markdown. As versões v001 a v008 foram recuperadas dos textos distintos disponíveis em 22/12/2026. Algumas são etapas intermediárias. O histórico anterior pode ser incompleto. A partir de v009, cada alteração lógica do plano ganha um número próprio, inclusive quando há várias na mesma avaliação. A ordem é da mais recente para a mais antiga.

## Como recuperar uma versão

1. Abra a versão desejada e confira a regra que pretende recuperar. Para comparar duas cópias, use por exemplo `git diff --no-index v007.md v008.md` nesta pasta. O comando só lê os arquivos e retorna 1 quando há diferenças.
2. Antes de editar ou restaurar, confira se o texto de trabalho coincide com a última versão. Se houver alteração externa ainda sem registro, guarde primeiro essa cópia sob o próximo número.
3. Copie o conteúdo escolhido para um novo número e para o arquivo de trabalho. Acrescente a linha mais recente a esta tabela, com o motivo, a versão de origem e o SHA-256 do texto recuperado. Preserve todas as cópias anteriores. Uma restauração pode repetir a impressão digital da sua origem.

As cópias são locais. O registro é feito a cada gravação pelo fluxo de revisão. Não há monitoramento de edições externas. Os relatórios são documentos separados. As linhas das avaliações [segunda](../segunda-avaliacao-marketplace.md) e [terceira](../terceira-avaliacao-marketplace.md) referem-se a [v006](v006.md) e [v007](v007.md), respectivamente.

## Versões disponíveis

| Abrir | Alteração | SHA-256 do Markdown |
| --- | --- | --- |
| [v023](v023.md) | A partir da v022 · Aprovação de [f3c154e](https://github.com/caranguejo-mg/grade-onze/commit/f3c154eccfc90185f6447f68099c81029f7f4c8e) após as [correções](../auditoria-grade-onze-v022/correcoes.md) e início do planejamento editorial. | `46a0cf9f68674d7664137f73590449ec3c91f42d78d401cd2173b6d8235306f2` |
| [v022](v022.md) | A partir da v021 · Auditoria prévia ao livro em três rodadas com nove pareceres e [72 verificações](../auditoria-grade-onze-v022/checklist.md). | `c4b1cb6b47b088d63445b2204125e6802d8b7aa8ea8d54bf00e6e8fb494f2811` |
| [v021](v021.md) | A partir da v020 · 08 · Substituir o piloto com pessoas pela simulação automatizada de compra, campanha e operação. Manter o aceite humano do projeto e distinguir a validação comercial. | `f4e680f9fa339daee462638e8d33a75beae9c4b335b7a64c87c726f2b3e50d7c` |
| [v020](v020.md) | A partir da v019 · 01.6 · Minimizar os PRs por etapa para acelerar a entrega. Registrar riscos de revisão, exceções e validação conjunta. | `389c88d6d9f05dbf6f78e6e1fb5ab435e122502e01a3e1fe1b4792743bd82a86` |
| [v019](v019.md) | A partir da v018 · 01.6 · Agrupar jornadas, coordenar agentes, paralelizar a CI e medir a economia preservando os critérios. | `ea91283d78459efc18dbc097b8383461d34a91b2d848536e62c47a47e3ae96e9` |
| [v018](v018.md) | A partir da v017 · 01.6 · Economizar minutos no GitHub Actions com classificação do diff, validação documental e entrega exclusiva do escopo completo. | `68d7a9ba91f61a287f13cc84580b7a7b9f882bdd0264c09dc8fc33e85391c6b3` |
| [v017](v017.md) | Ciclo 4 · Apresentação · Identificar a revisão consolidada e explicar a recuperação por versão. | `6a13517342d61cacc2da5194bb287236b4785a06919adfaad0f659f3ad30333d` |
| [v016](v016.md) | Ciclo 4 · D8 · Separar reabertura parcial, recuperação verificada e normalização da operação. | `1c312e96a4b17609d9fd31bbb7e46b72fba3e68333b475e85f4a26f17beb0ee5` |
| [v015](v015.md) | Ciclo 4 · T8 · Tornar a prova de revisão especializada executável também em dupla. | `07e4cb058c34a8c0b6f3d0f3acc0b62c5a9eba8c9da9d47c8a5d67cf95756fd9` |
| [v014](v014.md) | Ciclo 4 · F5 · Fixar a peça apresentada no diálogo mesmo quando a fila mudar de posição. | `d120c1e171eb3f792c951a8006cd8403e74d00d9489451b5c8a43266f9419541` |
| [v013](v013.md) | Ciclo 4 · D4 · Exibir no extrato a tentativa falha e a devolução ainda devida. | `486fed8b3cb93d19ee4f53a96facf577779604ad11b55146abead69f4e91d130` |
| [v012](v012.md) | Ciclo 4 · Campanhas · Encaminhar uma ordem liberada à compensação quando o conjunto for cancelado antes do corte. | `2fae50bb4291385a6134a662341a11052eeb3af6c842aeb8d5cdcc261095daf6` |
| [v011](v011.md) | Ciclo 4 · D3 · Permitir um único início de corte por peça na ordem original. | `010254e562449d52caf1afa1faeec5af51058840f149ce977fb91a40bb12f1c4` |
| [v010](v010.md) | Ciclo 4 · B4 · Distinguir pedidos de mesmo número em duas lojas no atendimento central. | `333131555ea8d876a9be81408e09cd518cc66abdeedc267939be6370a88a9a4c` |
| [v009](v009.md) | Ciclo 4 · D1 · Preservar o valor devido mesmo depois de uma tentativa de estorno recusada. | `42995251b8ba847ca76fb9437d7a2abb00a7dac6ca182e2816a135232b367e03` |
| [v008](v008.md) | Terceira avaliação integrada com oito decisões e onze testes. Última versão anterior ao versionamento explícito. | `8c39b1a833034f91d8b63499ccb3189db2f25139ce37099c8753a44697ad870c` |
| [v007](v007.md) | Segunda avaliação incorporada com os 20 critérios. Base da terceira avaliação. | `a9845b9801b952c896d0ade1e7176081ec2dc124fcb50d4da1335221cfe742d2` |
| [v006](v006.md) | Primeira avaliação integrada, incluindo infraestrutura. Base da segunda avaliação. | `e8560dae7de3d7cfdad909e238da4004b3cd29bda470fe6c3eaa2aad556bb44a` |
| [v005](v005.md) | Rascunho intermediário da primeira avaliação, após a leitura do frontend. | `e3c9885279b0c98145026bc55e17f5f7c98b660ea98d01dd74677e9e65fc5d86` |
| [v004](v004.md) | Rascunho intermediário da primeira avaliação, após a leitura do backend. | `bcba7243a564a510fa9b34141b77bdfed3527d4e6cea8b966cce352a7189560d` |
| [v003](v003.md) | Módulos da API, funcionalidades do frontend e direção visual do produto. | `8549bbd90a4815935e193ff5a5dc7b434b1d818e6e6f2a3affcc4b79465aae70` |
| [v002](v002.md) | Docker, trabalho em equipe, OpenAPI e entrega contínua. | `1417591a605ce731f855e1f4fb3c816dd5fc730b8fd7c9c08cfbed2952bbaa45` |
| [v001](v001.md) | Primeira cópia recuperada da proposta de produto e engenharia. | `265d08844bf0fa4b5f17cb6bf424fad2fedad2fc0204d731320863b9593818b9` |
