# Viagem

**Passagem independente.** A ficha, os capítulos e o kit permitem seguir a reserva V7 desde o balcão até as falhas de comunicação e o estorno retomado. Reconstituí na aula 07 as chamadas 2/1/3 para recuperação, recusa e indisponibilidade persistente. Uma pousada que pede dez segundos de espera e deixa o cliente com apenas seis recebe as mesmas repetições que outra que não indicou prazo. Também falta uma forma de o chamador desistir durante o orçamento.

**Confronto e correção.** A referência seguia somente a pausa local. A aula 07 passa a considerar o `Retry-After`, medir o orçamento com `TimeProvider` e ligar o cancelamento do chamador ao prazo. A indicação de dez segundos deve reduzir as chamadas de três para uma sem mudar o 503. Há casos de data futura, saldo exato, data vencida e desistência durante a chamada. Conferi o anexo. Essa medição local não estabelece o resultado de uma escrita remota.
