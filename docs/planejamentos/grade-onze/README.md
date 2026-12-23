# Grade Onze · planejamento para retomada

**Produção do livro cancelada em 23/12/2026.** O autor decidiu abandonar Python na próxima implementação. A nova linguagem e o novo framework estão em aberto. Este arquivo guarda as decisões anteriores para consulta. A instrução de redação contínua que aparece nos registros históricos perdeu a validade.

[Abrir o plano de produto e engenharia v023](arquitetura-marketplace-2026-2027.md) · [Consultar as 23 versões](versoes/README.md) · [Pesquisar fontes](FONTES.md) · [Encontrar um relatório](INDICE.md)

## Por onde recomeçar

Se faltarem três semanas para a estreia e duas atletas tiverem escolhido a camisa 10, quem pode corrigir o pedido? Se a fábrica já cortou uma peça, que parte do pedido ainda pode mudar? Comece pelas respostas que a confecção precisa dar.

1. Leia [o caso das 24 camisas](arquitetura-marketplace-2026-2027.md#vinte-e-quatro-camisas), [o vocabulário do domínio](referencias/grade-onze/docs/dominio.md) e [as oito entregas](referencias/grade-onze/docs/plano.md). O [estudo interativo do time](referencias/pedido-do-time.md) permite variar a numeração, a arte e o tipo de oferta.
2. Escolha a tecnologia de backend com base em um recorte verificável. Use duas lojas com o mesmo nome de produto. Edite a primeira, repita a operação após perder a resposta e tente salvar a versão vencida a partir de outra aba. Confirme uma única alteração na primeira loja e nenhuma na segunda.
3. Compare a proposta com o [contrato OpenAPI 0.20.1](referencias/grade-onze/contracts/openapi.json), as [decisões de arquitetura](referencias/grade-onze/docs/decisoes.md) e as [regras de isolamento](referencias/grade-onze/docs/isolamento.md). Registre as diferenças antes de decidir sobre a migração. O contrato ajuda a conferir a interface pública. Para concorrência e efeitos persistidos, use também as provas de comportamento.
4. Registre a primeira mudança de engenharia como **v024**. Siga o [procedimento de versionamento](versoes/README.md#como-recuperar-uma-versão). Conserve os instantâneos anteriores e crie outro a cada alteração lógica. Se houver uma nova encomenda editorial, comece por uma revisão própria do [planejamento do livro](livro-grade-onze/planejamento.md), com numeração independente a partir da **v005**.

## O que aproveitar na troca de tecnologia

| Área | Base disponível | Decisão para a próxima versão |
| --- | --- | --- |
| Negócio | [Campanhas](referencias/grade-onze/docs/campanhas.md), [estoque](referencias/grade-onze/docs/estoque.md), [fábrica](referencias/grade-onze/docs/fabrica.md) e [pós-venda](referencias/grade-onze/docs/pos-venda.md) | Preservar identidade da loja e da peça, mínimo por grupo, reservas e consequências de cancelar depois do corte |
| Backend | [Fronteiras dos módulos](arquitetura-marketplace-2026-2027.md#módulos-da-api-e-funcionalidades-do-frontend), [dados e concorrência](arquitetura-marketplace-2026-2027.md#dados-e-concorrência) | Rever FastAPI, Pydantic, SQLAlchemy, Alembic, validação, autenticação, fila, transações e migrações na linguagem escolhida |
| Interface | [Produto](referencias/grade-onze/PRODUCT.md), [design](referencias/grade-onze/DESIGN.md), [rotas e provas](referencias/grade-onze/docs/interface.md), [materiais](referencias/grade-onze/docs/materiais.md) e [créditos](referencias/grade-onze/THIRD_PARTY.md) | Conferir o cliente gerado por Orval, TanStack Query, sessões, erros e telas nas larguras estudadas |
| Equipe | [Docker](arquitetura-marketplace-2026-2027.md#docker-do-desenvolvimento-à-produção), [economia de CI](grade-onze-ci-economia-v018.md), [paralelismo](grade-onze-ci-paralelismo-v019.md) e [agrupamento de PRs](versoes/v020.md) | Substituir imagens, gerenciador de dependências, lint, formatação, análise de tipos, testes e comandos de Python. Manter o trabalho em contêineres e a integração por PR. O agrupamento acelerou a entrega e aumentou a carga de revisão |
| Evidências | [Checklist](auditoria-grade-onze-v022/checklist.md), [pareceres](auditoria-grade-onze-v022/relatorio.md) e [correções](auditoria-grade-onze-v022/correcoes.md) | Repetir as verificações na nova implementação. Reavaliar versões, custos e serviços antes de adotar as recomendações datadas |

## Qual aprovação vale para qual material

- A engenharia [v017](versoes/v017.md) orientou o início da execução. A [v023](versoes/v023.md) registra a aprovação de [f3c154e](https://github.com/caranguejo-mg/grade-onze/commit/f3c154eccfc90185f6447f68099c81029f7f4c8e) como base para o livro. A [simulação](grade-onze-etapa-08-simulacao.md) usou dados fictícios. O aceite comercial e um piloto humano continuam fora da evidência obtida.
- A [aprovação editorial](livro-grade-onze/aprovacao-v004.md) abrangeu o planejamento de 48 capítulos. A [última conferência registrada](livro-grade-onze/percurso-v004.md) chegou ao capítulo 12. Os capítulos 01 a 12 e quatro páginas técnicas permanecem no rascunho local em `books/architecture/grade-onze/`. O 13 teve ensaios parciais. A edição ficou incompleta e sem publicação.
- Os relatórios retratam a revisão da época. Ao comparar informações conflitantes, use o [histórico do projeto](versoes/README.md), a revisão de software indicada em cada prova e o [histórico do livro](livro-grade-onze/versoes/README.md).

## Como conferir o arquivo

Na pasta deste documento, rode os comandos abaixo com Bash e `sha256sum`. Eles verificam as cópias arquivadas sem executar o aplicativo nem abrir contas externas.

```bash
sha256sum --check --quiet SHA256SUMS
cmp arquitetura-marketplace-2026-2027.md versoes/v023.md
(cd auditoria-grade-onze-v022 && sha256sum --check --quiet auditoria.sha256 correcoes.sha256)
for versao in livro-grade-onze/versoes/v*/; do
  (cd "$versao" && sha256sum --check --quiet SHA256SUMS) || break
done
```

O [manifesto](SHA256SUMS) cobre os arquivos desta pasta, exceto ele próprio. Se uma verificação falhar, compare a cópia com o histórico antes de renovar o manifesto. As versões congeladas e os pareceres assinados por hash conservam os bytes originais, inclusive o espaçamento.

As cópias de seis relatórios de acompanhamento tiveram caminhos absolutos substituídos por referências portáteis ou pela identificação do rascunho local. A pasta `referencias/grade-onze/` guarda documentação, contrato e recursos visuais da revisão aprovada. Links para código apontam para essa revisão no GitHub. Os endereços `localhost` requerem a aplicação em execução. As páginas externas continuam nos sites dos respectivos autores.
