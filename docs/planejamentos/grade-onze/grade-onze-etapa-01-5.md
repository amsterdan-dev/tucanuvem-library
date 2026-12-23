# Grade Onze · etapa 01.5

22 de dezembro de 2026 · [Planejamento aprovado v017](versoes/v017.md) · [Roteiro de reprodução](https://github.com/caranguejo-mg/grade-onze/blob/68aef82b2a5afe530d851cd0a608a09976dfc161/docs/entrega.md)

## Fundação

O [PR #2](https://github.com/caranguejo-mg/grade-onze/pull/2) passou de rascunho para revisão depois da ativação dos checks. A revisão [3b0b354](https://github.com/caranguejo-mg/grade-onze/commit/3b0b354d2e3a3487f6719115e65af8d1b040d891) foi integrada por [squash](https://github.com/caranguejo-mg/grade-onze/commit/27fac4e55fd2d736f943dd8b19e5b10f4ec2d2f6) às 12h23 UTC. A árvore de arquivos do commit incorporado coincide com a do PR. A [issue #1](https://github.com/caranguejo-mg/grade-onze/issues/1) foi fechada pelo squash.

A [regra de main](https://github.com/caranguejo-mg/grade-onze/rules/30211375) proíbe atualização direta, exclusão e reescrita de histórico. Exige atualização com a base, squash e conversas resolvidas. Não há exceções de bypass. Na conferência final havia um único colaborador com escrita, zero aprovações humanas independentes e nenhuma conversa aberta. Revisão técnica dos workflows, scripts, CODEOWNERS e regras feita pelo Codex no modo individual previsto.

| Etapa | Evidência |
| --- | --- |
| I1 e I2 | [Ensaio descartável](https://github.com/caranguejo-mg/grade-onze-ensaio-015/pull/1) iniciado no mesmo commit vazio. Push direto recusado com GH013. [Validação interna pulada](https://github.com/caranguejo-mg/grade-onze-ensaio-015/actions/runs/51051561863) resultou em falha de PR title. A [reposição](https://github.com/caranguejo-mg/grade-onze-ensaio-015/actions/runs/51051657949) passou |
| I1 e T9, falha isolada | Em `9ac7595`, [título inválido](https://github.com/caranguejo-mg/grade-onze-ensaio-015/actions/runs/51054523049) e [correção](https://github.com/caranguejo-mg/grade-onze-ensaio-015/actions/runs/51054590647) durante a [mesma CI](https://github.com/caranguejo-mg/grade-onze-ensaio-015/actions/runs/51054458294). E2E e CI required falharam. Os outros seis jobs passaram. O merge permaneceu bloqueado |
| T9, sucesso | Em `1739563`, o [título inválido](https://github.com/caranguejo-mg/grade-onze-ensaio-015/actions/runs/51055630818) bloqueou o PR. A [correção](https://github.com/caranguejo-mg/grade-onze-ensaio-015/actions/runs/51055699100) preservou a [execução de E2E](https://github.com/caranguejo-mg/grade-onze-ensaio-015/actions/runs/51055567634). O GitHub liberou o [squash de ensaio](https://github.com/caranguejo-mg/grade-onze-ensaio-015/commit/63379c059fff76828ff0e04787c9ea51c8a92e91) após o sucesso dos nove checks |
| PR oficial | [PR title](https://github.com/caranguejo-mg/grade-onze/actions/runs/51056380627) e [CI do código](https://github.com/caranguejo-mg/grade-onze/actions/runs/51055814602) com Quality, Unit, Contract, Integration, UI, E2E, Build and smoke e CI required. Todos os nove checks vieram do GitHub Actions, aplicação 15368 |
| SHA incorporado | [CI e primeira tentativa de entrega](https://github.com/caranguejo-mg/grade-onze/actions/runs/51056513324) e [mutação](https://github.com/caranguejo-mg/grade-onze/actions/runs/51056622530) |

## Falhas reproduzidas e correções

- O primeiro build não tinha estágio final web. As novas imagens são executadas sem root e sem montar o código. O runner também recusou `COPY --exclude`. A cópia dos módulos passou a usar um estágio intermediário.
- O cliente Node do Playwright falhou na resolução de `aurora.localhost`. Os dois hosts agora estão explícitos na rede dos testes. O teste de logout exige resposta 200 antes de atrasar a entrega.
- Um ensaio de restauração parou depois da inicialização do auxiliar. O [PostgreSQL pode aceitar leituras antes do fim da recuperação](https://www.postgresql.org/docs/current/hot-standby.html). Após incluir a espera limitada, duas restaurações independentes conferiram três lojas, três recibos, WAL e revogação das sessões.
- A migração deliberadamente interrompida não deixou tabelas nem consumidores. O caminho válido executou a migração inicial, comparou os dois hosts, recusou a consulta anônima de dados privados e removeu só as sessões expiradas das lojas ativas. A API concluiu o encerramento antes de sair com 143 pelo TERM. Trabalhador, SSR e banco saíram com zero.
- Os testes recusaram outra exportação da mesma imagem de API, uma revisão obsoleta e uma identidade de manifesto divergente. A revisão de origem e o manifesto também são validados no destino antes da migração.
- A análise das bases iniciais identificou pacotes críticos. A versão final usa Alpine, pacotes corrigidos e o SSR sem npm. A análise local detectou seis ocorrências médias, duas baixas e uma desprezível na imagem da API, nenhuma alta ou crítica e nenhuma na web. O mantenedor de plataforma deve revisar as pendências até 5 de janeiro de 2027, antes de qualquer exposição.

Os testes incluíram 19 casos rápidos de API, quatro de frontend, sete com PostgreSQL real, cinco jornadas de navegador e duas mutações detectadas. O relatório de ramos dos testes rápidos registrou 56% no conjunto Python e 100% em `domain/store.py`. Os testes de integração não entram nessa porcentagem.

## Correção no próprio marco 01.5

No primeiro SHA integrado, os sete checks da CI e o agregador passaram. O job [publicador](https://github.com/caranguejo-mg/grade-onze/actions/runs/51056513324/job/157643260943) recarregou o transporte, publicou os dois digests e falhou ao iniciar a primeira atestação. A sessão Docker já havia sido encerrada. A verificação foi pulada e esses artefatos não foram homologados.

O [PR #3](https://github.com/caranguejo-mg/grade-onze/pull/3) transferiu o logout para depois das duas assinaturas, inclusive em caso de falha. O verificador continuou com seu próprio acesso de leitura. [CI da correção](https://github.com/caranguejo-mg/grade-onze/actions/runs/51057400532) na revisão `dabaa8c721c45d0241bad0f9b22927994e5a2ca4`, sem alterações nas permissões ou no contrato. A cópia pública de ensaio foi arquivada após o [sucesso da CI após squash](https://github.com/caranguejo-mg/grade-onze-ensaio-015/actions/runs/51056169372) e não teve publicação de imagens.

## I5 · Ensaio isolado concluído

O [PR #3](https://github.com/caranguejo-mg/grade-onze/pull/3) corrigiu o encerramento antecipado da sessão do registro após o [PR de fundação](https://github.com/caranguejo-mg/grade-onze/pull/2). O [squash de correção](https://github.com/caranguejo-mg/grade-onze/commit/68aef82b2a5afe530d851cd0a608a09976dfc161) passou na [CI da main](https://github.com/caranguejo-mg/grade-onze/actions/runs/51057962660). A [publicação](https://github.com/caranguejo-mg/grade-onze/actions/runs/51057962660/job/157649910391) e a [verificação em outro runner](https://github.com/caranguejo-mg/grade-onze/actions/runs/51057962660/job/157650510838) foram concluídas na terceira tentativa. Os dois primeiros envios ao GHCR pararam com `unknown blob`, primeiro na API e depois na web. Reexecutamos apenas os jobs pendentes de entrega com `gh run rerun 51057962660 --failed`, sem reconstruir. Antes de repetir, conferir se a main continua nesse SHA e se o transporte da primeira tentativa está íntegro e disponível.

| Evidência | Identidade |
| --- | --- |
| SHA da main | `68aef82b2a5afe530d851cd0a608a09976dfc161` |
| Transporte e manifesto no Actions | `17547056114` da primeira tentativa e `17547206241` da terceira |
| SHA-256 do manifesto | `c17b965d0eb33aab968fdc84ceceb6c3ad548f340611cf7386e1afd2b9cbdc16` |
| API, trabalhador e migração | `ghcr.io/caranguejo-mg/grade-onze-api@sha256:d2d71acf99fd13eb930be22cc3a7adf4793989c08334243adc96bc2f07990a0a` |
| Web | `ghcr.io/caranguejo-mg/grade-onze-web@sha256:9213dae2f0082c59b84f37f23b4d42d3cb3c7d729e0adeffe9ed33cb3c9715e4` |
| OpenAPI e Alembic | `0.1.0` e `0001_platform` em `linux/amd64` |

Os quatro IDs de configuração em execução corresponderam aos das imagens ensaiadas. As atestações dos dois digests apontam para o mesmo commit em `refs/heads/main`. O verificador exigiu o workflow assinante `cd.yml` e runners hospedados pelo GitHub. As duas lojas responderam com 200 na vitrine e 401 na consulta de dados privados sem sessão. Nenhuma promoção para produção.

## Conferência do conjunto

O arquivo de transporte, o ID de configuração local e o digest do manifesto no registro identificam objetos diferentes. A conferência comparou os valores do relatório da publicação com os logs de execução. As duas atestações SLSA v1 foram consultadas também pela API do GitHub.

| Imagem | SHA-256 do arquivo exportado | ID de configuração observado |
| --- | --- | --- |
| API, migração e trabalhador | `5785d52f7f8e9ddb4a30a68dede7c7985f26e83d1948c1824653f8b05c03cf60` | `sha256:c8a0f48ea71d6cbe59e4eebc6fe7454e2d0053873bd62d36b0f9065408539417` |
| SSR | `54abb73c2f0935211497b1906170b746dd43906a9250a826ac9e2c56b2643dd1` | `sha256:31a33c80c367e51fe74d1711309757c29e88bb9c393b4c4d89e11039a01f204b` |

- SHA-256 do OpenAPI conferido com o clone em `d89d6098207629167f68cc5c1e7ecca4d7b88f6dcca774cab6e766ff29d8f436`.
- SHA-256 da lista de somas em `c28b1e978014fe3b4c450a0a7c58e806e4adb9f49f7acf9b683cf265a3025b29`.
- No clone descartável, a consulta remota foi substituída pela referência local de main. O script recusou o candidato `27fac4e` diante de `68aef82` antes de chamar Docker. Outra prova trocou a referência da web numa cópia do manifesto baixado. Com autenticação simulada e sem credenciais, o verificador recusou o arquivo antes do download das imagens. O percurso positivo rodou no Actions com as imagens do GHCR.
- No relatório do SHA final, a web ficou sem achados e a API manteve os mesmos nove registros da varredura local. O transporte tem retenção de um dia e o relatório de sete dias.

## Limites do aceite

Apenas um conjunto concluiu a homologação. O primeiro par que chegou ao registro sem atestações não é uma segunda versão válida. A prova cruzada de API e web de versões homologadas distintas depende da próxima versão válida. A prova de revisão independente T8 depende de outro mantenedor elegível. O ensaio de compra depende da jornada de venda.

O ensaio não abre tráfego. A etapa 01.6, a escrita do livro e a promoção para produção ficam fora desta entrega. Não houve modificação no planejamento v017, no leitor Tucanuvem ou no acervo.
