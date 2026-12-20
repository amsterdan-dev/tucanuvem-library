# Circula

**Tentativa pela edição em português.** Da pasta vazia ao saldo, segui a passagem do exemplar individual às coleções, ao arquivo e aos testes. Remontei o contrato das rotas em memória, da troca por PostgreSQL e do atendimento por dois processos. A conferência final liga o vencedor da disputa, o empréstimo do segundo exemplar e a nova retirada do primeiro a três linhas do banco. A apresentação promete decidir a quem emprestar. Faltou delimitar a entrada antes dessa decisão. No capítulo 14, um pedido com dois campos `memberCode` válidos levantou a dúvida sobre qual leitor receberia a cópia. A conferência do 15 usa apenas um código por pedido. Registrei como hipótese exigir um único valor e recusar a ambiguidade antes da escrita.

**Confronto e correção.** O host deixava a leitura de nomes repetidos no padrão permissivo de System.Text.Json. Configurei a recusa no .NET 10 e acrescentei a contraprova ao cliente. Com permissão e exemplar disponível, o corpo ambíguo deve receber `400`. Ao voltar à opção permissiva, a previsão é `201`. Depois da recuperação, a disputa e a contagem de três linhas detectam uma escrita indevida mesmo que a API devolva o erro esperado. Essa comparação de texto e arquivos não demonstra simultaneidade entre processos nem substitui a execução em Docker.

O emissor local também passa a usar Keycloak 26.8.3, como Arquivo.
