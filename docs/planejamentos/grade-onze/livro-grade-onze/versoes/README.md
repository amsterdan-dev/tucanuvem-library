# Histórico do planejamento editorial do Grade Onze

**Versão atual** · [v004](v004/planejamento.md) · [Plano em uso](../planejamento.md) · [Engenharia v023](../../versoes/v023.md)

| Revisão | Data e motivo | Cópias integrais | Integridade |
| --- | --- | --- | --- |
| v004 | 23/12/2026 · Rodada 2 · Corrigir dependências entre oficinas, preservar estados após squash e distinguir testes locais e remotos. | [planejamento](v004/planejamento.md) · [roteiro](v004/roteiro.md) · [rastreabilidade](v004/rastreabilidade.md) · [montagem](v004/montagem.md) · [inventario](v004/inventario.md) | [SHA-256](v004/SHA256SUMS) |
| v003 | 23/12/2026 · Rodada 1 · Integrar as oficinas, ordenar as migrações, corrigir os casos e inventariar arquivos e operações. | [planejamento](v003/planejamento.md) · [roteiro](v003/roteiro.md) · [rastreabilidade](v003/rastreabilidade.md) · [montagem](v003/montagem.md) · [inventario](v003/inventario.md) | [SHA-256](v003/SHA256SUMS) |
| v002 | 23/12/2026 · A pedido do autor, aplicar a ADR 034 desde a parte 1, conservar provas locais por capítulo e agrupar envios compatíveis. | [planejamento](v002/planejamento.md) · [roteiro](v002/roteiro.md) · [rastreabilidade](v002/rastreabilidade.md) | [SHA-256](v002/SHA256SUMS) |
| v001 | 23/12/2026 · Primeira proposta após a aprovação do software `f3c154e`. Título e percurso em revisão. | [Planejamento](v001/planejamento.md) · [Roteiro](v001/roteiro.md) · [Rastreabilidade](v001/rastreabilidade.md) | [SHA-256 dos três documentos](v001/SHA256SUMS) |

O histórico do livro é independente das versões do plano de engenharia. A cada mudança lógica, conferir primeiro os arquivos atuais contra a última cópia. Guardar divergências externas antes de seguir. Gravar o conjunto completo em uma pasta com o próximo número, calcular as impressões digitais de cada arquivo e registrar o motivo. Nenhuma cópia anterior deve ser alterada.

Para conferir a primeira versão em Linux, entre em `versoes/v001` e execute `sha256sum -c SHA256SUMS`. Para recuperar uma versão, leia o diff, copie todos os documentos escolhidos para uma nova revisão e para os arquivos de trabalho e anote a origem aqui. A restauração também ganha uma versão. O registro é local e acompanha cada revisão, sem monitoramento externo.
