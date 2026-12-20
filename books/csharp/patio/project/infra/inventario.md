# Ficha de operação sem segredos

| Campo | Planejado | Observado | Quando e por quem |
| --- | --- | --- | --- |
| Região, sistema, recursos, disco livre | | | |
| IPv4, IPv6 e rota de administração | | | |
| Nome DNS, TTL e validade TLS | | | |
| Pessoa com acesso de resgate e teste | | | |
| Impressão digital pública do host | | | |
| Repositório e revisões dos dois apps | | | |
| Cópia externa mais recente e teste de recuperação | | | |
| Data e preço de renovação, armazenamento e tráfego | | | |

## Antes de liberar a oficina

Preencha uma linha por controle e por família de rede em uso. Use identificadores e horários, sem senhas, chaves privadas, tokens, códigos de recuperação ou URLs de alerta.

| Decisão | Prova esperada | Resultado, hora UTC e responsável | Ação se faltar |
| --- | --- | --- | --- |
| Acesso | Console independente ou resgate testado, segunda sessão por chave e sudo | | Manter sessão existente e adiar restrição |
| Firewall | Origem administrativa alcança SSH, demais origens só os serviços públicos previstos | | Rever origem e camada alterada |
| Nomes e TLS | A e, se usado, AAAA corretos, nome verificado e prazo observado | | Manter acesso restrito |
| Tarefas e Catálogo | 401 na raiz e lista sem conta, prontidão correta, gravação autorizada relida | | Suspender entrega |
| Perda do servidor | Cópia externa legível, tempo para recuperar e último registro que voltou | | Corrigir e repetir em destino novo |
| Continuidade | Alerta recebido fora da VPS, pessoa de plantão e próxima janela de correções | | Definir quem responde, inclusive sem o painel |

## Registro de experiência

| Hipótese | Mudança | Medida inicial | Resultado | Interpretação | Limite | Como desfazer |
| --- | --- | --- | --- | --- | --- | --- |
| | | | | | | |

## Relato

Data UTC, primeiro sintoma, usuários afetados, último estado bom, sinais por camada, hipótese descartada, mudança, efeito observado, contagem e integridade, tempo de retorno, risco restante, ação preventiva, responsável e data de revisão.
