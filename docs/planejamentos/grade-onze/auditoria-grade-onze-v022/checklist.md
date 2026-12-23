# Auditoria do Grade Onze · roteiro v022

Base aprovada [aa5aee8](https://github.com/caranguejo-mg/grade-onze/commit/aa5aee8697093a558381a2ec7251829b62564dec). Três rodadas sequenciais com três revisores independentes em cada uma. A primeira examina a arquitetura, a segunda a qualidade e a operação, a terceira o produto e a didática. O conjunto tem 72 verificações. Os resultados ficam nos pareceres correspondentes e no [relatório](relatorio.md).

## Regra de avaliação

Examinar um fluxo real e sua contraprova por item. Marcar **atendido na amostra**, **achado**, **limite** ou **inaplicável**, citando caminhos, linhas e testes. Registrar o impacto concreto e a menor correção útil. Indicar se a evidência veio da leitura, de uma execução, de um registro anterior ou de uma simulação. Não presumir cobertura integral pela presença de uma ferramenta.

- **Crítico** envolve risco imediato demonstrado de perda de dados, efeitos financeiros indevidos ou quebra de isolamento.
- **Alto** compromete uma jornada essencial ou a integridade de uma decisão, sem recuperação confiável.
- **Médio** afeta uma tarefa ou a compreensão técnica, com alternativa ou recuperação viável.
- **Baixo** tem impacto local e limitado.
- **Sugestão** descreve uma oportunidade sem falha demonstrada.

Revisar os achados com outra pessoa ou agente, testar as hipóteses e deduplicar as causas. Se faltar prova, declarar o limite. Preservar o relatório inicial antes de qualquer correção de software. Mudanças compatíveis passam juntas pelo fluxo protegido e pelas provas afetadas. Encerrar após as três rodadas e a verificação das correções.

## A1 · Backend e domínio

- **A1.1** Dependências entre domínio, aplicação, adaptadores e composição.
- **A1.2** Consistência de agregados, valores monetários e transições de estado.
- **A1.3** Responsabilidades dos módulos e linguagem do negócio.
- **A1.4** Invariantes nos caminhos alternativos de alteração.
- **A1.5** Separação de transação, evento e efeito externo.
- **A1.6** Acoplamento com FastAPI e persistência nas regras de domínio.
- **A1.7** Duplicação de políticas e abstrações sem uso demonstrável.
- **A1.8** Correspondência entre decisões de arquitetura e código executado.

## A2 · Frontend e contrato

- **A2.1** Fronteiras de features e dependências entre elas.
- **A2.2** Rotas, SSR, hidratação e origem correta dos dados.
- **A2.3** Orval, tipos gerados, OpenAPI e clientes paralelos.
- **A2.4** Escopo das chaves de consulta por loja, usuário e recurso.
- **A2.5** Invalidação e descarte de respostas antigas na troca de sessão.
- **A2.6** Mutações, conflito de revisão, repetição e recuperação da intenção.
- **A2.7** Estados de carregamento, vazio, erro e retentativa.
- **A2.8** Abstrações repetidas e responsabilidade de componentes.

## A3 · PostgreSQL e concorrência

- **A3.1** Restrições de unicidade e chaves compostas por loja.
- **A3.2** Transações e ordem de bloqueios de estoque, cobrança e campanha.
- **A3.3** Disputas pela última unidade e pelo número do uniforme.
- **A3.4** Persistência de idempotência e vinculação entre intenção e efeito.
- **A3.5** Índices para consultas frequentes e filas pendentes.
- **A3.6** Migrações com dados anteriores, compatibilidade e retomada.
- **A3.7** Integridade de estornos, saldos e deduplicação de movimentos.
- **A3.8** Concorrência entre expiração, atualização e execução de trabalhos.

## B1 · Controles defensivos

- **B1.1** Contexto da loja nas rotas públicas e privadas.
- **B1.2** Matriz de funções e checagem de permissões no servidor.
- **B1.3** Expiração de sessão, saída e revogação de papéis.
- **B1.4** Delimitação de cookies, requisições de escrita e cache.
- **B1.5** Isolamento de dados pelos papéis do PostgreSQL e RLS.
- **B1.6** Minimização de dados em respostas, relatórios e logs.
- **B1.7** Configurações de produção e separação do simulador.
- **B1.8** Cobertura dos testes de autorização e revogação existentes.

## B2 · Testes e manutenção

- **B2.1** Registros verificáveis de falha inicial e regressão.
- **B2.2** Casos de fronteira e asserções de efeitos persistidos.
- **B2.3** Isolamento de massas e independência entre testes.
- **B2.4** Contraprovas com mutações e contratos inválidos.
- **B2.5** Peso de mocks e divergência das rotas reais.
- **B2.6** Estabilidade de esperas e diagnósticos de timeout.
- **B2.7** Legibilidade de fixtures e risco de falso positivo.
- **B2.8** Aderência entre cobertura declarada e testes selecionados.

## B3 · Operação e entrega

- **B3.1** Inicialização em Docker sem runtimes locais e paridade das imagens.
- **B3.2** Seleção de escopo por diff e economia dos runners.
- **B3.3** Proteção da main, identidade das imagens e vínculo com o SHA.
- **B3.4** Prontidão, encerramento e retomada de processos.
- **B3.5** Alertas, métricas e diagnóstico das filas.
- **B3.6** Cópia-base, WAL, arquivos e consistência da restauração.
- **B3.7** Rollback depois de escrita e migrações interrompidas.
- **B3.8** Limites dos dados de carga, capacidade e procedimentos operacionais.

## C1 · Negócio e finanças

- **C1.1** Loja, oferta, personalização e total até o recibo.
- **C1.2** Pedido repetido, cobrança incerta e pagamento tardio.
- **C1.3** Estorno parcial, contestação e fechamento de repasse.
- **C1.4** Comissão, arredondamento em centavos, custos e CSV.
- **C1.5** Número exclusivo, kit, mínimo por grupo e cancelamento.
- **C1.6** Autoria e revisão da arte após início do corte.
- **C1.7** Entrega parcial, substituição de peça e histórico de despacho.
- **C1.8** Suspensão, recuperação e acompanhamento pós-venda.

## C2 · Experiência e acessibilidade

- **C2.1** Consistência visual da vitrine, central e administração.
- **C2.2** Contexto de loja e orientação para a próxima ação.
- **C2.3** Telas estreitas, zoom, formulários e textos longos.
- **C2.4** Teclado, ordem do foco, diálogos e retorno ao gatilho.
- **C2.5** Nomes acessíveis, anúncios, erro e contraste.
- **C2.6** Preferência de movimento reduzido e estabilidade da página.
- **C2.7** Fluxos de recuperação e preservação do trabalho.
- **C2.8** Cobertura de inventário, provas visuais, axe e Impeccable.

## C3 · Adequação ao livro

- **C3.1** Reconstrução do projeto por Git e Docker.
- **C3.2** Rastreabilidade entre decisões, implementação e testes.
- **C3.3** Exemplos que justificam DDD e separação de camadas.
- **C3.4** TDD verificável, limites e contraprovas de comportamento.
- **C3.5** Sequência de migrações, contrato e integração com o frontend.
- **C3.6** Precisão de comandos, links e versões reproduzíveis.
- **C3.7** Complexidade desnecessária e explicações que induzem ao erro.
- **C3.8** Distinção entre prova local, simulação e operação comercial.
