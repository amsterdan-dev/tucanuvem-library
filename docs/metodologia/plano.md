# Metodologia da Tucanuvem · plano de trabalho

**Objetivo.** Um agente que acabou de abrir os repositórios deve conseguir encontrar o próximo trabalho, justificar as escolhas da Tucanuvem, retomar um livro com segurança e demonstrar a qualidade do resultado. A prova final será feita sem acesso às conversas anteriores.

**Início em 18/12/2026.** O primeiro pedido cobria o plano e a auditoria. O autor ampliou o trabalho para as nove etapas e confirmou Cofre em regime local.

## Onde retomar

**Fluxo de engenharia · Etapas 2, 3 e segunda amostra (Balcão 14–15) concluídas em 25/12/2026.** O protótipo local (Balcão 01–03 com Compose), a prova hospedada em [amsterdan-dev/tucanuvem-lab-balcao](https://github.com/amsterdan-dev/tucanuvem-lab-balcao) (ruleset `30492491`, perfil estudo individual, 5 ensaios no servidor) e a segunda amostra em PostgreSQL 18.7 (capítulos 14 e 15: PRs com testes unitários 11/11 verdes mas defeitos reais no banco, disputa `[200, 409]`, rollback parcial e idempotência/conflito) estão concluídos e registrados em [fluxo-de-engenharia.md](fluxo-de-engenharia.md). A skill [tucanuvem-engineering](../../.agents/skills/tucanuvem-engineering/SKILL.md), os 5 modelos e o validador em `.github/editorial.mjs` estão ativos na `main` do acervo sem alterar `books/`. Próximas decisões do autor (Etapa 5 · adoção gradual): aplicar em novos livros de código, decidir se vale atualizar a edição publicada do Balcão (com reconstrução 2×3) e, se desejado, ensaiar o perfil equipe com uma segunda conta revisora. Consulte o [plano completo](plano-fluxo-de-engenharia.md).

**9/9 · Metodologia concluída.** O [Cofre](../../books/csharp/cofre/pt-br/Sum%C3%A1rio.md) foi publicado e verificado em produção. Consulte as [provas de independência e da prévia](ensaios.md) e o [mapa das dez etapas executáveis](../../books/csharp/cofre/project/README.md).

**Depois das nove etapas.** O [guia de escrita](escrita.md) consolida as oito escolhas de estilo e a apresentação da obra. Consulte a [memória de retomada](memoria.md) para a sequência dos estudos de caso e a [fila](../colecao-dotnet.md) para as propostas futuras.

## Entregas e critérios de conclusão

### Fundação editorial

- [x] **1. Auditoria completa da Margem.** Mapear documentos, livros, projetos e interface. Confrontar as orientações com os arquivos e testes. Registrar lacunas, decisões que ainda dependem da conversa e exemplos de qualidade. Entregar um diagnóstico datado com evidências, limites e prioridades.
- [x] **2. Manual editorial.** Criar `EDITORIAL.md` na raiz do acervo. Definir público, voz, profundidade, fontes, progressão didática, projeto, identidade e critérios de publicação. Indicar o guia oficial de cada assunto. Testar se alguém encontra a regra e a justificativa sem precisar resolver contradições entre guias.
- [x] **3. Biblioteca de exemplos comentados.** Selecionar trechos identificáveis de capítulos, exercícios, projetos, capas e decisões de arquitetura. Comparar uma abordagem superficial com uma aprofundada e explicar o que o estudante consegue demonstrar em cada uma. Incluir um contraexemplo e um critério de avaliação por tipo.

### Especialização dos agentes

- [x] **4. Skills editoriais no acervo.** Preparar `tucanuvem-book`, `tucanuvem-plan`, `tucanuvem-research`, `tucanuvem-writing`, `tucanuvem-naming`, `tucanuvem-project`, `tucanuvem-cover`, `tucanuvem-review` e `tucanuvem-publish`. Exercitar um pedido realista para cada procedimento, inclusive o caso de manter o trabalho local. Conferir os filtros de publicação antes de enviar qualquer skill.
- [x] **5. Skills do site.** No leitor, preparar `tucanuvem-design`, `tucanuvem-motion` e `tucanuvem-deploy`. Usar as referências do Impeccable e os guias de produto e design. Demonstrar como integrar uma capa e sua animação, testar celular, teclado, temas claro e escuro, pausa e redução de movimento e ensaiar a entrega sem publicar.

### Continuidade e qualidade

- [x] **6. Memória permanente.** Registrar decisões, razões, alternativas e consequências. Unificar a consulta à fila, ao andamento e às evidências por livro. Atualizar os dois `AGENTS.md`. Testar a retomada por outra ferramenta a partir dos arquivos, incluindo restrições do pedido, alterações locais e próxima ação.
- [x] **7. Validações automatizadas.** Ampliar as provas de catálogo, capítulos, projetos em Docker, títulos, animais, cores, documentação e skills. Integrar ao GitHub Actions o que for determinístico. Para cada regra nova, demonstrar uma falha controlada e a recuperação em cópia descartável. Delimitar o que exige revisão humana.

### Validação da metodologia

- [x] **8. Teste sem histórico.** Preparar tarefas e critérios de aceite antes do teste. Em sessões novas, avaliar planejamento, escrita, retomada, revisão, capa e animação. Registrar entradas, erros e correções. Repetir os cenários que falharam sem passar a resposta ao agente.
- [x] **9. Primeiro livro com a metodologia.** Propor o próximo volume conforme a [fila editorial](../colecao-dotnet.md) e aguardar o aceite do autor. Aplicar o [ciclo do livro](../../AGENTS.md#ciclo-de-cada-livro), respeitar restrições de entrega e avaliar o resultado. Registrar os ajustes decorrentes dessa experiência.

## Como manter o acompanhamento

1. Comece pelo pedido mais recente, pelo [guia do acervo](../../AGENTS.md) e por este arquivo. Confira a árvore de trabalho e a revisão de cada repositório envolvido. Verifique o que está apenas em disco antes de trocar de máquina.
2. Em **Onde retomar**, registre a etapa em curso, o último resultado e a próxima ação concreta. Se houver pausa, registre também o bloqueio, os arquivos pendentes e o limite de autorização. Um item na fila não inicia a produção de um livro.
3. Ao terminar uma etapa, marque a caixa, atualize o total e acrescente uma linha ao histórico com data, entrega verificável e limitações. Se o resultado mudar, registre a nova evidência e reabra a etapa quando necessário. Preserve diagnósticos datados como retratos da revisão que examinaram.
4. Mantenha aqui o avanço da metodologia. O estado dos volumes fica na fila editorial e, quando houver, no registro de cada livro. Não armazene credenciais, logs privados ou cópias de obras de terceiros.

## Histórico

| Data | Etapa | Resultado e evidência |
| --- | --- | --- |
| 18/12/2026 | 1 | Plano registrado. Auditoria iniciada com o acervo, o leitor e o arquivo privado. |
| 18/12/2026 | 1 | [Auditoria concluída](auditoria-2026-12-18.md). Duas revisões do leitor, 20 capas e [provas dos 20 projetos](livros-2026-12-18.md). Execução funcional integral por capítulos apenas no Radar. Demais correções e testes de independência ficam nas etapas seguintes. |
| 18/12/2026 | 2 | [Manual editorial](../../EDITORIAL.md) e cadastro coerente nos dois clones. Assinatura Margem para novos originais, créditos preservados. |
| 18/12/2026 | 3 | [Sete exemplos comentados](exemplos.md), com prova de transferência e critérios por tipo. |
| 18/12/2026 | 4 | [Nove skills do acervo](../../.agents/skills/) validadas e exercitadas nos [cenários](ensaios.md). |
| 18/12/2026 | 5 | Três procedimentos no leitor em `.agents/skills/`. Integração do tatu-bola, dois temas, celular e ensaio do filtro local. |
| 18/12/2026 | 6 | [Memória e limites](memoria.md), fila e os dois guias de agentes. Retomada independente reconheceu os dois clones, a restrição e a etapa sem projeto completo. |
| 18/12/2026 | 8 | [Sessões independentes](ensaios.md). Retomada, aula, proposta, revisão, prévia e gesto. Sem envio ou participante humano. |
| 18/12/2026 | 7 | [Validações e contraprovas](ensaios.md#falhas-controladas-e-recuperação) em cópias locais. Os fluxos foram preparados para a próxima execução autorizada. Nenhum Actions disparado. |
| 18/12/2026 | 9 | [Cofre em rascunho local](../../books/csharp/cofre/book.json). Dez capítulos, dez falhas intencionais e recuperações, nove extensões compiladas, anexo, tatu-bola e gesto. [Duas prévias e revisão](ensaios.md#prévia-do-cofre). Sem produção. |
| 18/12/2026 | Entrega | [Deploy do leitor](https://github.com/caranguejo-mg/tucanuvem/actions/runs/50426086225) e [publicação do acervo](https://github.com/caranguejo-mg/tucanuvem-library/actions/runs/50426455950) confirmados. Busca por tatu-bola, 11 páginas, download e hashes de capa e anexo verificados na [Margem](https://tucanuvem.up.railway.app/livros/seguranca-de-apis-com-asp-net-core-1-edicao-2026-12-18/pt-br/sumario). |
| 19/12/2026 | Escrita e revisão | [Oito escolhas e orientação para apresentações](escrita.md). Atualização local do manual e das skills de planejamento, escrita e revisão. Abertura do [sumário de Reembolsos](../../books/csharp/reembolsos/pt-br/Sum%C3%A1rio.md) revisada. Avaliação da coleção ainda pendente. |
| 19/12/2026 | Estudo de caso · Balcão | [Parecer técnico e pedagógico](balcao.md). Referência testada antes do livro, 25 capítulos reconstruídos e 17 pacotes conferidos. Pendências de Docker, validação da vitrine, retomada e didática. Somente análise local. |
| 25/12/2026 | Engenharia · Etapas 2 e 3 | Protótipo local Balcão 01–03 com Compose, [guia de fluxo de engenharia](fluxo-de-engenharia.md), skill [tucanuvem-engineering](../../.agents/skills/tucanuvem-engineering/SKILL.md), 5 modelos próprios, integração nas skills, `editorial.mjs` e prova hospedada em [amsterdan-dev/tucanuvem-lab-balcao](https://github.com/amsterdan-dev/tucanuvem-lab-balcao) (ruleset `30492491`, 5 ensaios aprovados no perfil estudo individual). Enviado na `main` em `68cd4a5` sem tocar em `books/`. |
| 25/12/2026 | Engenharia · Amostra 14–15 | Segunda amostra do Balcão (caps. 14 e 15) provada em Docker com PostgreSQL 18.7 fora de `books/`: dois defeitos em `CatalogStock.cs` com 11/11 testes unitários verdes detectados pela disputa no banco, correção `[200, 409]` + rollback parcial e idempotência/conflito do cap. 15. |
