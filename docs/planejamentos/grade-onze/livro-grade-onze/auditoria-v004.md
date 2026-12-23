# Grade Onze · auditoria do planejamento do livro

**23 de dezembro de 2026 · 2 rodadas de 3 agentes independentes · Referência [f3c154e](https://github.com/caranguejo-mg/grade-onze/commit/f3c154eccfc90185f6447f68099c81029f7f4c8e)**

[Plano resultante](versoes/v004/planejamento.md) · [Montagem do zero](versoes/v004/montagem.md) · [Roteiro](versoes/v004/roteiro.md) · [Índice de provas](versoes/v004/rastreabilidade.md) · [Inventário](versoes/v004/inventario.md) · [Versões](versoes/README.md)

## Parecer

**Recomendo a v004 como plano de redação. A possibilidade de reconstruir o Grade Onze apenas com o livro ainda precisa ser demonstrada.** A v001 descrevia bem os problemas. Em pontos decisivos, exigia um estado do projeto que a leitora ainda não teria construído. A revisão antecipou preparações, identificou dependências temporárias, corrigiu uma previsão de negócio e marcou onde as provas parciais devem ser repetidas.

A pergunta para liberar cada aula passa a ser “Em uma pasta que contém apenas o que as páginas anteriores mandaram criar, consigo observar esse resultado e explicar o que o mudaria?”. Um link para a solução, uma imagem já construída e um banco já populado podem mascarar uma omissão. Se a aluna tiver de adivinhar um passo essencial, a aula precisa de revisão.

## O que cada agente examinou

Cada agente recebeu um contexto novo, sem histórico de conversa herdado. Em cada rodada, uma pessoa revisora automatizada leu somente os documentos candidatos. As outras duas puderam conferir a versão aprovada do software. A segunda equipe trabalhou sem os pareceres da primeira. Esta é a síntese dos seis pareceres. As duas leituras independentes do roteiro são simulações de leitura. Nenhum agente recebeu capítulos prontos para executar.

| Rodada | Agente e perspectiva | Principal conclusão | Tratamento |
| --- | --- | --- | --- |
| 1 · [v001](versoes/v001/planejamento.md) | Bancada e pré-requisitos | A leitora precisava de asserções, permissões e duas lojas antes das oficinas que as criariam | Antecipar diagnóstico, histórico e preparação de dados. Provar a transição para o cadastro real |
| 1 | Paridade com a aplicação | Oferta, grade, oficina de arte e expedição chamavam funcionalidades de revisões futuras. A previsão sobre contestação estava invertida | Ordenar os estados do banco e separar as provas de dinheiro, repasse e reposição |
| 1 | Fluxo de equipe e operação | A ADR 034 chegava tarde. Ensaios pressupunham o histórico do repositório original | [v002](versoes/v002/planejamento.md#integracao) para a estratégia de PRs. [v003](versoes/v003/montagem.md) para os marcos próprios e a sequência |
| 2 · [v003](versoes/v003/planejamento.md) | Autonomia, só com o plano | A caixa de correio e o navegador entravam tarde. O lote bloqueado no encerramento da campanha poderia impedir a aula de arte | Antecipar ferramentas e separar a campanha elegível daquela que ficou abaixo do mínimo |
| 2 | Conferência de transições e dados | Confirmou inventário, operações e migrações. Detectou dependências específicas em 0001 e a confusão entre escolher a cor e criar a linha de venda | Ajustar os adaptadores, os testes de contrato e a ordem das leituras. Distinguir escolhas de itens pagos |
| 2 | Execução local, CI e recuperação | Identificou colisões de ambiente, marcas Git fora do histórico integrado e ferramentas presumidas no host | Isolar laboratório, definir como reabrir as próprias revisões e separar controles de servidor. Mudanças reunidas na [v004](versoes/v004/montagem.md) |

## Lista de verificação para a redação

Cada linha abaixo corresponde a uma exigência incorporada ao plano. A caixa ficará aberta até haver uma tentativa editorial com o texto correspondente. A numeração acompanha os capítulos. As observações são critérios de revisão, não resultados de uma execução.

### Parte 1 · da pasta vazia à edição concorrente

- [ ] **01 e 02.** Montar a bancada em caminho com espaços. Em outra tentativa, usar uma pasta de mesmo nome e projeto Compose distinto. Verificar permissões, volumes, portas e retomada. Repetir sem Git, jq, Python, Node ou PostgreSQL no host.
- [ ] **02 a 04.** Gerar ou repor as travas pelas páginas. Ver a primeira asserção falhar por regra e o teste de arquitetura denunciar a importação certa. Distinguir os dois de uma falha de ambiente.
- [ ] **05 e 06.** Em banco 0001, criar lojas, vínculo, sessão e recibo com leitura de `active_hosts` e `members`. Em 10 trocar pelas funções de 0003 e 0004. Não exigir o [adaptador final](https://github.com/caranguejo-mg/grade-onze/blob/f3c154eccfc90185f6447f68099c81029f7f4c8e/api/src/marketplace/modules/platform/infrastructure/postgres.py) na primeira aula.
- [ ] **06 e 07.** Quebrar If-Match no [contrato da API](https://github.com/caranguejo-mg/grade-onze/blob/f3c154eccfc90185f6447f68099c81029f7f4c8e/api/tests/test_contract.py). Remover revision da lista obrigatória em [outro teste](https://github.com/caranguejo-mg/grade-onze/blob/f3c154eccfc90185f6447f68099c81029f7f4c8e/web/tests/contract.test.ts) após existir uma base válida. Gerar cliente e rotas do zero. Testar as lojas dentro do mesmo cache e em duas origens.
- [ ] **07 a 09.** Provar HTML, hidratação, teclado, foco e persistência do rascunho. Concluir o conjunto da parte 1 com os testes disponíveis, sem exigir uma restauração que usa a aplicação final.

### Parte 2 · duas lojas e integração

- [ ] **10.** Guardar a versão 0002 antes da suspensão. Ensinar a exportação interna de perfil. Testar tarefa revogada. Provar que ela difere da exportação financeira.
- [ ] **11 a 14.** Disponibilizar Mailpit e a análise da central antes da confirmação. Abrir a terceira loja sem dar acesso automático à titular. Testar convite, mudança de papel, recuperação e duas lojas homônimas.
- [ ] **15 e 16.** Comprar em 0016 sem usar `sizes` ou `demo_product` antes de [0018](https://github.com/caranguejo-mg/grade-onze/blob/f3c154eccfc90185f6447f68099c81029f7f4c8e/api/migrations/versions/0018_products.py). Aplicar o catálogo e recuperar os dois recibos originais.

### Partes 3 e 4 · venda direta e campanha

- [ ] **17 a 24.** Retomar F4 no carrinho, T1 na confirmação e T6 no abatimento. Simular cor atrasada, cupom vencido antes e depois da compra e perda de 202. Usar movimentos do pedido em 0023. Separar o teste de estoque GG da [corrida pela última M](https://github.com/caranguejo-mg/grade-onze/blob/f3c154eccfc90185f6447f68099c81029f7f4c8e/api/tests/last_stock.py) no capítulo 46.
- [ ] **25 a 29.** Retirar a consulta provisória após compor venda e elenco. Confirmar a normalização de 010 para inteiro 10, rejeição da string na API, disputa com desistência, expiração e caso não exclusivo. Em 0025, conferir as duas escolhas de cor. Só em 0026 exigir as duas linhas comerciais.
- [ ] **30.** Comparar 14/10 e 15/9. Repetir o cancelamento e recuperar o estorno sem duplicar a baixa. Deixar separada a campanha apta com doze kits para a parte 5.

### Partes 5 e 6 · fábrica, expedição e acerto

- [ ] **31 a 35.** Aplicar 0027 antes de 0028. Separar a regra de autoria em memória da gravação de 0040. Preservar os IDs da peça refeita e das 36 entregáveis. Contabilizar o consumo de 37.
- [ ] **36 a 38.** Registrar 33 recebimentos e depois mais três. A compradora comunica o defeito. A loja verifica R$ 190 retidos, recebe a devolução e registra a reposição. Recusar a substituição pela compradora. Reabrir após perda da resposta da equipe e conferir uma só substituição.
- [ ] **39 e 40.** A contestação válida aberta bloqueia. Em 0041, a [reentrega divergente após estorno](https://github.com/caranguejo-mg/grade-onze/blob/f3c154eccfc90185f6447f68099c81029f7f4c8e/api/tests/test_dispute_postgres.py#L28) recebe 409 e mantém movimentos e saldo confirmável positivo. Retomar confirmação UTC e relatório em 0037 e 0038.

### Partes 7 e 8 · recuperação e mudança independente

- [ ] **41 a 44.** Separar a carga da API da prontidão das páginas. Medir a perda com segmento de WAL ausente, arte trocada e transporte interrompido. Na meta de 15 minutos, distinguir 12, 16 e 22. Não reabrir sem um ponto verificável.
- [ ] **45.** Fechar cinco integrações em sequência, com prova positiva e contraprova para cada uma. Confirmar que a restauração final dispõe da estrutura de avaliações e dos dados do marketplace.
- [ ] **46 e 47.** Executar em bases descartáveis separadas a [sequência do aceite](https://github.com/caranguejo-mg/grade-onze/blob/f3c154eccfc90185f6447f68099c81029f7f4c8e/scripts/integration.sh#L60), navegador, restauração e T11. A fila conserva uma linha encerrada. Provar um único movimento de captura. Em outra tentativa, retirar uma peça sem gerar estorno de zero e detectar um movimento positivo ausente.
- [ ] **48.** Resolver em cópia uma nova política de numeração e transferir a decisão para as reservas da escola. Preservar a referência original e os pedidos antigos.

## Redução da frequência de PRs

A [ADR 034](https://github.com/caranguejo-mg/grade-onze/blob/f3c154eccfc90185f6447f68099c81029f7f4c8e/docs/decisoes.md#L223) será usada desde a primeira ficha. Cada parte reúne jornadas compatíveis em uma revisão. Os capítulos continuam produzindo commits pequenos, testes e pontos de retorno. O primeiro PR reúne 01–09. Na trilha com servidor, a meta de oito PRs pressupõe que cada parte possa entrar e ser revertida em conjunto. Dividir quando houver dependência de prova anterior na main, autorização distinta, reversão ou implantação independente ou trabalho alheio. O percurso pessoal usa revisões locais e dispensa abertura de PR.

PRs maiores custam mais para revisar e reverter. Para reduzir a espera, agrupar também os pushes, manter as correções no mesmo PR e verificar o conjunto antes de enviá-lo. O rascunho pode disparar CI. Conservar proteção da main, revisão exigida, testes, verificação pós-squash e evidências do SHA. Medir minutos de executores e tempo de espera em separado. A contagem de PRs não demonstra um percentual de economia. O [histórico do projeto](https://github.com/caranguejo-mg/grade-onze/blob/f3c154eccfc90185f6447f68099c81029f7f4c8e/docs/plano.md) mostra um PR por etapa nas entregas 03 a 07. A entrega 08 precisou de novos ajustes.

## Ensaios realizados nesta auditoria

| Verificação | Resultado e limite |
| --- | --- |
| Classificação e agregador | Na raiz do Grade Onze, `bash scripts/test-ci.bash` retornou `CI scope OK` e `CI required OK`. A mudança mista pede validação completa. Quando só sobra documentação após reverter código, o diff pode resultar em `docs` e a checagem histórica de reutilização em `full` |
| Medição da CI | `bash scripts/test-ci-timing.bash` retornou `CI timing OK` com respostas sintéticas. Não houve medição de consumo da conta |
| Histórico local | Em repositório descartável com espaço no nome, registrar 48 capítulos fictícios e 0002 dentro de 10, consolidar em oito squashes e comparar a árvore integrada à ponta revisada. Confirmar que o commit de trabalho do capítulo 38 não é ancestral da candidata e que a integração 0034 é. A cópia de uma única linha perdeu 0002. Após recuperar as etiquetas e retirar o remoto, as 48 posições, os cinco estados de esquema e a base vazia foram localizados. O teste usou arquivos de marcação, sem banco ou contêiner |
| Conteúdo da v004 | Conferência automática das 48 oficinas em oito partes, referências locais e Git, 48 ADRs, 39 itens técnicos e 17 cenários. Comparação dos 1.058 caminhos e prefixos dos objetos com `git ls-tree -r f3c154e`, da cadeia de 41 migrações com `down_revision` e de 52 caminhos e 69 operações com o contrato OpenAPI. As 581 referências conferidas incluem repetições. As fontes externas ficaram fora dessa contagem |

**Limite da decisão.** A v004 contém as correções da segunda rodada e passou pela conferência da coordenação. A avaliação dos três últimos agentes foi sobre a v003. Não houve terceira rodada de pareceres. A verificação editorial definitiva exigirá duas novas turmas de três estudantes sem solução, histórico ou anexos, cada um montando a obra inteira pelas páginas. Permanecem pendentes a redação, os materiais autorais, as oficinas em Docker, a prévia no leitor, a confirmação humana e a decisão sobre entrega. O Grade Onze e os workflows permaneceram inalterados.
