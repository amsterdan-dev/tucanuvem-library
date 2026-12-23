# Parte 1 · A primeira loja

[Percurso da v004](percurso-v004.md) · [Montagem](montagem.md) · [Critérios da parte](planejamento.md)

Ensaio em Linux x86-64, 23/12/2026. Um conjunto local, capítulos 01 a 09, sem remoto. A prova reproduz a história de uma aluna em uma pasta com espaço. Os identificadores abaixo pertencem a essa tentativa. Não são commits do acervo nem do produto.

| Evidência | Resultado |
| --- | --- |
| Base | `livro-base`, árvore vazia, antes da ficha e das ferramentas |
| Revisão | `620a021f5d7ae0310229b3b57f0c878a92e7691a` em `codex/parte-01` |
| Integração | `8d6e7b0e7ca631a3f6b189eea0a1fe45f87e76c1` em `integracao` |
| Árvore das duas revisões | `28d1db40165dde0d84de5d4d09988328d28daa4f` e diff vazio. O arquivo bundle restaurou as onze marcas em outra pasta |
| Imagens da revisão, API e web | `1dfa67702c51` e `b7e8188e7b41`, com rótulo da revisão |
| Imagens da integração, API e web | `32075b3e4487` e `c8fc4be85cb2`, com rótulo da integração |
| Contrato e dados | Seis operações, objeto Git `baafba3b31dcad69678bcf4178a6a7804daa9a0e`, esquema 0001. Aurora Orla 3 com dois recibos, Maré 1 sem recibos, cópia de 05 em Aurora FC 2 |
| Verificação local | `CONTRACT_BASE=livro-base ./dev check` nas duas pontas. Na revisão, Git e jq ausentes do PATH fornecido à sessão. Na integração, a máquina também tinha Git. O lançador fornece as duas ferramentas internamente |
| Produto | 32 testes Python comuns, 9 com banco, 7 contratos de importação, 6 testes Vitest, 4 jornadas de HTML e foco, conflito em duas abas e um teste visual com duas referências. API e web das imagens responderam à prova de identidade |
| Editorial | `./m validar --livro grade-onze` no leitor df115da com a seleção de Arquitetura em cópia descartável e o acervo 563bf8e com o rascunho. 46 testes, laboratório concluído. Prévia privada com 13 páginas, 332 blocos de código intactos e 60 vínculos internos |

## Parecer de revisão local

Revisão técnica automatizada. Um único agrupamento preservou as etapas em etiquetas. Não houve discussão humana nem medição real de fila no GitHub. A escolha de agrupar aumenta o volume a revisar de uma vez. O planejamento a adotou para reduzir as esperas por integração. A prova de economia por diff e histórico vai continuar no capítulo 12.

No ensaio de falhas apareceram F821, nome incorreto, edição sem a exigência de cabeçalho, tentativa de editar na loja de leitura, captura trocada, perda de rascunho e identidade de loja errada na imagem. A prova de título e a classificação de documentação usaram cenários locais. Durante a primeira tentativa do conjunto o próprio lançador mudou, invalidando a execução. O primeiro PATH reduzido também omitiu utilitários de sistema. Repetimos em estado estável com esses programas básicos disponíveis. A correção de legibilidade em 320 px, o transporte parcial e a bancada por fases estão entre as diferenças da edição. O ensaio visual não cobre uso com pessoas. Windows nativo, regras reais no GitHub, credenciais, publicação e atestações externas permanecem fora do resultado.

Para retomar, abrir a ficha e comparar a árvore. Restaurar o histórico e o volume separadamente. A confirmação da aluna exige ainda que ela consiga explicar a divergência entre as duas etiquetas, reproduzir a recusa da segunda aba e defender uma variação sem se apoiar no resultado automático.

## Inventário do estado integrado

Na marca `parte-01` há 130 arquivos. igual (39), parcial ou adaptado (60), próprio da oficina (31). A conferência usa modo e objeto do Git de `f3c154e`. O confronto cobre apenas os caminhos presentes nesta parte.

| Caminho | Oficinas de escrita | Modo | Comparação |
| --- | --- | --- | --- |
| `.dockerignore` | 07, 09 | `100644` | parcial ou adaptado |
| `.editorconfig` | 09 | `100644` | igual |
| `.gitattributes` | 09 | `100644` | igual |
| `.github/CODEOWNERS` | 09 | `100644` | parcial ou adaptado |
| `.github/pull_request_template.md` | 09 | `100644` | parcial ou adaptado |
| `.github/ruleset-main.json` | 09 | `100644` | igual |
| `.github/workflows/ci.yml` | 09 | `100644` | parcial ou adaptado |
| `.github/workflows/pr-title.yml` | 09 | `100644` | igual |
| `.gitignore` | 02, 07 | `100644` | parcial ou adaptado |
| `README.md` | 08 | `100644` | parcial ou adaptado |
| `THIRD_PARTY.md` | 08 | `100644` | igual |
| `api/.dockerignore` | 02, 05 | `100644` | próprio da oficina |
| `api/Dockerfile` | 02, 09 | `100644` | parcial ou adaptado |
| `api/alembic.ini` | 05 | `100644` | igual |
| `api/bancada.Dockerfile` | 09 | `100644` | próprio da oficina |
| `api/migrations/env.py` | 05 | `100644` | igual |
| `api/migrations/versions/0001_platform.py` | 05 | `100644` | igual |
| `api/pyproject.toml` | 05 | `100644` | parcial ou adaptado |
| `api/scripts/openapi.py` | 06 | `100644` | parcial ou adaptado |
| `api/scripts/prova_05.py` | 05, 09 | `100644` | próprio da oficina |
| `api/scripts/prova_06.py` | 06, 09 | `100644` | próprio da oficina |
| `api/scripts/prova_08.py` | 08, 09 | `100644` | próprio da oficina |
| `api/scripts/provision.py` | 05 | `100644` | parcial ou adaptado |
| `api/src/marketplace/__init__.py` | 09 | `100644` | igual |
| `api/src/marketplace/bootstrap/__init__.py` | 09 | `100644` | igual |
| `api/src/marketplace/bootstrap/api.py` | 06 | `100644` | parcial ou adaptado |
| `api/src/marketplace/bootstrap/database.py` | 05 | `100644` | igual |
| `api/src/marketplace/bootstrap/openapi.py` | 06 | `100644` | parcial ou adaptado |
| `api/src/marketplace/integrations/__init__.py` | 09 | `100644` | igual |
| `api/src/marketplace/modules/__init__.py` | 09 | `100644` | igual |
| `api/src/marketplace/modules/platform/__init__.py` | 09 | `100644` | igual |
| `api/src/marketplace/modules/platform/application/__init__.py` | 09 | `100644` | igual |
| `api/src/marketplace/modules/platform/application/stores.py` | 04, 05 | `100644` | igual |
| `api/src/marketplace/modules/platform/domain/__init__.py` | 09 | `100644` | igual |
| `api/src/marketplace/modules/platform/domain/store.py` | 02, 03, 04 | `100644` | igual |
| `api/src/marketplace/modules/platform/infrastructure/__init__.py` | 09 | `100644` | igual |
| `api/src/marketplace/modules/platform/infrastructure/memory.py` | 04 | `100644` | próprio da oficina |
| `api/src/marketplace/modules/platform/infrastructure/postgres.py` | 05 | `100644` | parcial ou adaptado |
| `api/src/marketplace/modules/platform/presentation/__init__.py` | 09 | `100644` | igual |
| `api/src/marketplace/modules/platform/presentation/http.py` | 06 | `100644` | parcial ou adaptado |
| `api/src/marketplace/modules/platform/tests/test_edit_store.py` | 04 | `100644` | igual |
| `api/src/marketplace/modules/platform/tests/test_stores_http.py` | 06 | `100644` | parcial ou adaptado |
| `api/src/marketplace/modules/platform/tests/test_transaction.py` | 04, 09 | `100644` | próprio da oficina |
| `api/testes.txt` | 02 | `100644` | próprio da oficina |
| `api/tests/test_contract.py` | 06 | `100644` | parcial ou adaptado |
| `api/tests/test_domain_imports.py` | 04 | `100644` | próprio da oficina |
| `api/tests/test_store_name.py` | 02 | `100644` | próprio da oficina |
| `api/tests/test_store_revision.py` | 03 | `100644` | próprio da oficina |
| `api/uv.lock` | 05 | `100644` | parcial ou adaptado |
| `compose.yaml` | 02, 09 | `100644` | parcial ou adaptado |
| `contracts/openapi.json` | gerado | `100644` | parcial ou adaptado |
| `decisoes/01.md` | 01 | `100644` | próprio da oficina |
| `decisoes/011.md` | 04 | `100644` | próprio da oficina |
| `dev` | 09 | `100755` | parcial ou adaptado |
| `dev.cmd` | 09 | `100644` | parcial ou adaptado |
| `docs/interface.md` | 08 | `100644` | parcial ou adaptado |
| `m` | 01, 02, 04, 05, 06, 07 | `100755` | próprio da oficina |
| `oficina/ambiente.py` | 05 | `100644` | próprio da oficina |
| `oficina/aurora.txt` | 08 | `100644` | próprio da oficina |
| `oficina/banco.yaml` | 05 | `100644` | próprio da oficina |
| `oficina/python.Dockerfile` | 05 | `100644` | próprio da oficina |
| `oficina/recusar.bash` | 09 | `100644` | próprio da oficina |
| `oficina/rodar` | 02 | `100644` | próprio da oficina |
| `oficina/runtime.yaml` | 09 | `100644` | próprio da oficina |
| `oficina/web.yaml` | 07, 08 | `100644` | próprio da oficina |
| `scripts/check_docs.py` | 09 | `100644` | parcial ou adaptado |
| `scripts/ci-required.jq` | 09 | `100644` | igual |
| `scripts/ci-scope.bash` | 09 | `100644` | igual |
| `scripts/ci-timing.jq` | 09 | `100644` | parcial ou adaptado |
| `scripts/compatibility.sh` | 06 | `100644` | igual |
| `scripts/guard.sh` | 09 | `100644` | parcial ou adaptado |
| `scripts/route_coverage.py` | 08 | `100644` | parcial ou adaptado |
| `scripts/test-ci-timing.bash` | 09 | `100644` | parcial ou adaptado |
| `scripts/test-ci.bash` | 09 | `100644` | igual |
| `scripts/test-review.bash` | 09 | `100644` | próprio da oficina |
| `scripts/verificar.bash` | 09 | `100644` | próprio da oficina |
| `web/.dependency-cruiser.mjs` | 09 | `100644` | igual |
| `web/Dockerfile` | 07, 09 | `100644` | parcial ou adaptado |
| `web/e2e/conflito.spec.ts` | 08 | `100644` | próprio da oficina |
| `web/e2e/primeiro-html.spec.ts` | 07, 08 | `100644` | próprio da oficina |
| `web/e2e/visual.spec.ts` | 08 | `100644` | parcial ou adaptado |
| `web/e2e/visual.spec.ts-snapshots/aurora-linux.png` | gerado | `100644` | parcial ou adaptado |
| `web/e2e/visual.spec.ts-snapshots/entrar-linux.png` | gerado | `100644` | parcial ou adaptado |
| `web/orval.config.ts` | 07 | `100644` | igual |
| `web/package-lock.json` | 07 | `100644` | igual |
| `web/package.json` | 07 | `100644` | igual |
| `web/playwright.config.ts` | 07 | `100644` | parcial ou adaptado |
| `web/public/images/aurora-1122.webp` | gerado | `100644` | igual |
| `web/public/images/aurora-360.webp` | gerado | `100644` | igual |
| `web/public/images/aurora-720.webp` | gerado | `100644` | igual |
| `web/scripts/check-contract.sh` | 07 | `100644` | parcial ou adaptado |
| `web/scripts/review.mjs` | 08 | `100644` | parcial ou adaptado |
| `web/scripts/smoke.mjs` | 09 | `100644` | próprio da oficina |
| `web/scripts/tecido.mjs` | 08 | `100644` | próprio da oficina |
| `web/src/api/generated/models/credentials.ts` | gerado | `100644` | parcial ou adaptado |
| `web/src/api/generated/models/editStoreNameHeaders.ts` | gerado | `100644` | parcial ou adaptado |
| `web/src/api/generated/models/endSessionHeaders.ts` | gerado | `100644` | parcial ou adaptado |
| `web/src/api/generated/models/index.ts` | gerado | `100644` | parcial ou adaptado |
| `web/src/api/generated/models/name.ts` | gerado | `100644` | parcial ou adaptado |
| `web/src/api/generated/models/problem.ts` | gerado | `100644` | parcial ou adaptado |
| `web/src/api/generated/models/sessionContext.ts` | gerado | `100644` | parcial ou adaptado |
| `web/src/api/generated/models/sessionContextRole.ts` | gerado | `100644` | parcial ou adaptado |
| `web/src/api/generated/models/sessionInfo.ts` | gerado | `100644` | parcial ou adaptado |
| `web/src/api/generated/models/settings.ts` | gerado | `100644` | parcial ou adaptado |
| `web/src/api/generated/platform.ts` | gerado | `100644` | parcial ou adaptado |
| `web/src/api/public.server.ts` | 07 | `100644` | parcial ou adaptado |
| `web/src/api/scope.ts` | 07 | `100644` | parcial ou adaptado |
| `web/src/api/transport.ts` | 07 | `100644` | parcial ou adaptado |
| `web/src/features/edit-store-name/api/settings.ts` | 08 | `100644` | parcial ou adaptado |
| `web/src/features/edit-store-name/index.ts` | 08 | `100644` | igual |
| `web/src/features/edit-store-name/ui/edit-store-name.tsx` | 08 | `100644` | parcial ou adaptado |
| `web/src/features/storefront/api/storefront.ts` | 07 | `100644` | parcial ou adaptado |
| `web/src/features/storefront/index.ts` | 07 | `100644` | parcial ou adaptado |
| `web/src/features/storefront/ui/storefront.tsx` | 07, 08 | `100644` | parcial ou adaptado |
| `web/src/routeTree.gen.ts` | gerado | `100644` | parcial ou adaptado |
| `web/src/router.tsx` | 07 | `100644` | igual |
| `web/src/routes/__root.tsx` | 07, 08 | `100644` | parcial ou adaptado |
| `web/src/routes/index.tsx` | 07 | `100644` | parcial ou adaptado |
| `web/src/routes/painel.tsx` | 08 | `100644` | parcial ou adaptado |
| `web/src/shared/design/app.css` | 08 | `100644` | parcial ou adaptado |
| `web/src/shared/design/legibilidade.css` | 08 | `100644` | próprio da oficina |
| `web/src/shared/design/motion.ts` | 08 | `100644` | igual |
| `web/src/shared/design/tokens.css` | 08 | `100644` | parcial ou adaptado |
| `web/src/shared/ui/button.tsx` | 08 | `100644` | igual |
| `web/tests/architecture.test.ts` | 09 | `100644` | igual |
| `web/tests/cache.test.ts` | 07 | `100644` | próprio da oficina |
| `web/tests/contract.test.ts` | 07 | `100644` | parcial ou adaptado |
| `web/tests/revision.test.ts` | 07 | `100644` | próprio da oficina |
| `web/tsconfig.json` | 07 | `100644` | igual |
| `web/vite.config.ts` | 07 | `100644` | igual |
