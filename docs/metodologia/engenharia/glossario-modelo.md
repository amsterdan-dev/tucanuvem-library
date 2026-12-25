# Glossário e fronteiras do projeto

Mantenha os termos estáveis ao longo dos capítulos. Defina cada palavra na primeira ocorrência no texto e atualize este arquivo no mesmo PR em que o conceito entrar no código.

## Termos do domínio

| Termo | Significado no projeto | O que NÃO significa | Introduzido em |
| --- | --- | --- | --- |
| Exemplo · Carrinho | Lista de intenção de compra do cliente | Não separa estoque | Capítulo 01 |
| Exemplo · Reserva | Baixa condicionada ao saldo ao aceitar um pedido | Não é apenas uma leitura de elegibilidade | Capítulo 14 |

## Fronteiras entre contextos (quando aplicável)

| Origem | Destino | O que atravessa a fronteira | Erro observável ou contrato |
| --- | --- | --- | --- |
| Exemplo · Pedidos | Catálogo | Solicitação de reserva para um item e quantidade | Conflito de saldo insuficiente ou revisão divergente |
