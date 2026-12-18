# Travessa · caderno de experimentos

Faça uma cópia deste arquivo fora da pasta descartável. Não guarde segredos ou a configuração resolvida aqui. A pessoa que vai repetir a experiência precisa saber onde olhar e como decidir se ela deu errado.

## Condições

- Data e janela em UTC, responsável, nome LAB e capítulo
- Perfil e nós ligados, endereço de entrada, único gravável, posição do seguidor
- Versões, versões do esquema, número de itens e dos recibos, revisão da aplicação
- Processadores lógicos, RAM disponível e espaço antes e depois, concorrência de outros processos
- Cliente, rota, aquecimento, taxa oferecida e duração, amostra válida, número de repetições
- Critério de aprovação e critério para abortar antes de injetar o defeito

| Hipótese | Alteração | Métrica inicial | Resultado | Interpretação | Limitações |
| --- | --- | --- | --- | --- | --- |
| Exemplo medido na revisão. A segunda aplicação pode atender enquanto a primeira falha | SIGKILL em api01 | Duas APIs UP | 3 falhas em 42 sondas, retirada observada em até 1.635 ms | O outro destino continuou útil. A retirada não foi instantânea | Um host, intervalo entre sondas e tempo do comando incluídos |
| Sua hipótese | Uma variável por vez | Valor, unidade e origem | Valor, unidade, tamanho da amostra | O que o resultado permite afirmar | O que ainda precisa de outra prova |
| | | | | | |

Para carga anote VUs, inícios descartados, taxa concluída, erros de transporte, status HTTP, corpo útil, mediana, p95 e p99. Separe a leitura SQL, a API e o HTML. Para a troca de banco, compare cada par de chave e ID confirmado com a resposta SQL. Preserve o conjunto **antes** de reconciliar.

## Matriz de falhas

Use como previsões a confrontar com as suas observações. As linhas de convidados descrevem resultados esperados. Para o plantão, só leia a última linha depois da investigação independente.

| Mudança | O que interrompe | O que ainda pode funcionar | Evidência para decidir | Volta segura |
| --- | --- | --- | --- | --- |
| Identidade repetida de VM | Confiança no acesso ao clone | Matriz desligada e outros convidados | Impressões SSH, UUID, MAC, machine-id | Isolar e recriar o clone |
| Nome errado no TLS | Conexão HTTP autenticada | Resolução e TCP | Verificação de nome falha, nome certo passa | Corrigir nome ou certificado |
| Carga além da capacidade do gerador | Taxa oferecida | Pedidos que iniciaram | dropped_iterations e VUs | Invalidar a amostra e reduzir carga |
| Drenagem de uma bancada | Novas atribuições normais àquela dupla | Outra dupla, pedidos em andamento | Estado, sessões e X-Replica | ready e teste de conteúdo |
| Sessão local | Reconhecer o visitante no segundo nó | Leitura na origem | Mesmo cookie, registro 401, depois Bia 200 | Chaves protegidas e registro compartilhado |
| Processo encerrado | Trabalho em voo naquele destino | Outro destino e banco | Arquivo tempos e estado DOWN | Subir processo e aguardar UP |
| Resposta perdida no POST | Certeza do cliente | Commit no banco | Linhas e recibo consultados pela chave | Reconsultar ou repetir com a mesma chave |
| VM app01 desligada ou atrasada no padrão | Web e API locais ou prazo de resposta | app02 e db01 | Cronologia, sondas e fila no convidado | Reiniciar serviços ou retirar NetEm somente da interface de teste |
| Versão sem prontidão | Avanço da revisão | Segunda bancada anterior | 503 da candidata, mesmo contêiner da outra | Restaurar v1 e testar antes da v2 |
| Replay pausado | Visão atual no seguidor | Escrita no primário e recepção do WAL | Diferença de posições e ausência de verniz | Retomar e esperar o marco |
| DELETE válido | Registro nas duas cópias | Resto do serviço e dump anterior | Ausente na réplica, presente em conferencia | Restaurar em base separada e verificar |
| Parada planejada | Escrita durante a transição | Recibos já replicados | Três comparados e zero divergentes no roteiro | Promover depois de isolar e reconstruir seguidor |
| Receptor separado e queda | Gravação confirmada após separação | Dados anteriores | Um recibo divergente entre quatro no roteiro | Registrar, reconciliar só o caso autorizado e reconstruir |
| Entrada desligada | HTTPS comum | APIs internas | curl de fora da entrada e sondas diretas | Retornar lb01 e verificar o certificado |
| VRRP no convidado | Conexões em curso podem cair | Nova conexão se o outro nó assumir | Dono do IP antes e depois, reconexão | Restaurar um proprietário saudável, remover extensão |
| Coleta desligada | Visibilidade histórica | Tráfego da aplicação | Falta de amostras apesar de 200 na lista | Ligar o coletor |
| Cota esgotada | Nova conexão da segunda API | Primeiro pool, processo vivo | Viva 200, pronta 503 e contagem por aplicação | Repor doze, verificar ambos |
| Incidente 12 | Registrar o que falhou | Registrar o que permaneceu disponível | Cliente, roteamento, dependências, dados | Exigir conteúdo e redundância restaurados |

## Linha do tempo

| Instante UTC | Tempo relativo | Ação ou observação | Evidência | Pessoa responsável |
| --- | --- | --- | --- | --- |
| | 0 | Última leitura útil antes da mudança | | |
| | | Injeção ou primeiro sintoma | | |
| | | Detecção | | |
| | | Primeira leitura útil | | |
| | | Primeira escrita conferida, se aplicável | | |
| | | Integridade conferida | | |
| | | Redundância recomposta e fim da prova | | |

Feche o relatório com impacto percebido, dados perdidos ou incertos, causa, amplificadores, recuperação, tempo sem serviço, comparação com os objetivos, risco restante e ação preventiva com dono e teste de aceitação. Não transforme intervalos sem medição em zeros.
