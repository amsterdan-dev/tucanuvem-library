---
name: tucanuvem-modernidade
description: Revisar atualidade técnica, suporte, alternativas e compatibilidade de projetos e capítulos da Tucanuvem, inclusive mudanças entre controllers e Minimal APIs.
---

# Revisar uma decisão técnica

Use a [matriz de modernidade](../../../docs/metodologia/modernidade/README.md) com a [auditoria independente](../tucanuvem-audit/SKILL.md) e o [roteiro de testes](../../../docs/validacao.md). Trabalhe na raiz do acervo. Não use o resultado de uma auditoria passada para autorizar uma publicação.

1. Fixe o SHA, o escopo, a data e o ambiente. Isole a tentativa do aluno. Escreva o comportamento em termos que ele possa observar antes de consultar a solução.
2. Liste as versões instaladas pela imagem, SDK, runtime, plataforma alvo, banco e dependências relevantes. Consulte fontes primárias de suporte, segurança, migração e incompatibilidades. Identifique prévias, etiquetas flutuantes, travas ausentes e divergências entre capítulo, pacote, CI e projeto. Um scanner offline não consulta avisos recentes.
3. Tome uma decisão por fronteira afetada. Qual problema a versão ou técnica resolve? Qual comportamento, custo operacional ou facilidade didática se perderia? Para novas APIs, experimente primeiro Minimal APIs. Preserve os motivos para MVC e compare respostas nos casos de troca. Não projete mudanças futuras como fatos disponíveis.
4. Confirme em Docker um exemplo correto e uma implementação incorreta plausível. O teste deve falhar pelo motivo previsto, inclusive no código de saída do comando. Restaure e repita com dados limpos. Conforme o assunto, cubra erro, negação, repetição, cancelamento, concorrência, restauração, limite e observabilidade sem dados pessoais.
5. Corrija projeto, testes, texto e recursos nessa ordem. Refaça a tentativa com o material público. Confira links, comandos copiados e os dois temas. Valide a matriz offline, repita a consulta oficial e confira o catálogo. Registre versão, fonte, decisão, contraprova, recuperação e limites por livro. Siga a [entrega](../../../AGENTS.md#7-entrega-e-evidências) somente com autorização vigente.

Se o índice mudar, abra a revisão pelo menor caso afetado e rastreie todas as cópias. Não atualize o número no verificador apenas para fazê-lo passar.
