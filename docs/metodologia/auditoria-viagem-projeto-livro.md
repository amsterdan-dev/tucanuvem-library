# (29/34) Viagem · Sistemas distribuídos e microsserviços com .NET

Parti de `28c8126`. Avaliei primeiro o [projeto de referência](../../books/csharp/viagem/project/README.md) e depois a [edição](../../books/csharp/viagem/pt-br/Sumário.md). O risco na agência era confirmar uma viagem sem uma das três decisões necessárias ou encerrar uma recusa sem devolver o pagamento.

## Primeira revisão do projeto

Três agentes leram o software sem recorrer às páginas. Reproduzi os casos em cópias de laboratório com PostgreSQL 18.7, Kestrel, gRPC e .NET SDK 10.0.405.

- **Identidade.** A viagem V7 continuou confirmada com o quarto livre depois que uma segunda chave foi interpretada de formas diferentes na rota e na central. O delimitador de consulta em `V7?extra` fazia o hotel receber a primeira chave. A agência agora exige letras ou algarismos ASCII antes de registrar ou compensar uma viagem. Repeti o cenário e encontrei V7 confirmada com quarto reservado e a segunda ficha ausente.
- **Retomada.** Na aula 13 um filho podia criar um pagamento para V8 sem viagem na central. Agora o filho verifica primeiro a etapa pendente. Com a alteração, a mesma chamada deixou o pagamento ausente. Mantive a troca de chave no exercício defeituoso, entre conferir a solicitação de V7 e inserir o pagamento. Na aula 07 distingui no roteiro a variante manual do aviso de adiamento da insistência indevida no 409.
- **Falso sucesso.** Simulei retorno 1 na retomada da 13 e uma saída 1 do filho encarregado de pular o estorno na 16. Antes, ambos produziam o código 42 com a mensagem que o validador aceitava. Agora os controles exigem os códigos dos processos e os fatos intermediários. As mesmas alterações interromperam o ensaio com diagnósticos distintos. Conferi também a ausência da última aula, um número fora da faixa e o uso de uma pasta já ocupada. A montagem exige a sequência completa e usa um nome próprio para cada bancada.

Revisei os demais controles para distinguir o defeito combinado de um erro incidental. Na 09, ao remover a transação, a prova original ainda aceitava os dois avisos e o único efeito. A nova simula a interrupção entre a gravação e a confirmação e detecta os dados persistidos indevidamente. Na 15, trocar a junção pela esquerda por uma junção interna também passava. A viagem aberta sem sinal, os encerramentos e o caso exatamente no limite do relógio agora fazem parte do teste.

## Segunda revisão do projeto

Outro trio inspecionou os contratos, as provas e a retomada. Um dos revisores identificou o risco de devolver uma etapa antiga. Introduzi uma segunda chamada durante o tratamento da emissão sem resposta e outra durante a indisponibilidade do caixa. Na primeira situação, obtive `embarcar` com `confirmada` gravada. Na segunda, obtive `estornar` com `liberar` gravado. A central agora é relida após a intervenção. Na V10, observei `confirmada/confirmada` e `liberar/liberar`. Os três revisores voltaram à alteração e não encontraram outras pendências relevantes. O teste determina a ordem das chamadas e não depende de coincidência de tempos.

## Montagem pelas páginas

Entreguei aos primeiros três agentes só as 18 páginas Markdown `bced7f2e4af1`. Eles seguiram o Sumário e a montagem a partir de uma pasta vazia, transcreveram os blocos e provaram a regra da oferta em recortes descartáveis, sem a infraestrutura externa à aula 01. Cada um observou o sucesso, a falha com código 42 e a recuperação. As adaptações de ensaio ficaram separadas da montagem. Após congelar as três tentativas, comparei os 30 arquivos de cada uma, inclusive permissões de execução e fim de arquivo da trava.

A1 e A3 pediram a versão de Compose antes da primeira conferência da fila. A2 encontrou no próprio apêndice a distinção entre conferir a configuração e executar a prova da 01. A1 e A2 observaram ainda que a consulta na 02 podia mostrar o cenário de erro e que retirar a chamada de escrita na 04 impedia a própria recuperação. Indiquei quando consultar, como pular a primeira gravação e como restaurar os exercícios. A1 e A3 distinguiram o loopback entre processos no mesmo contêiner da comunicação entre serviços por nome no Compose.

### Retorno ao projeto

| Aula | Mudança em uma cópia | Evidência |
| --- | --- | --- |
| 07 | Retirar `CancelAfter` | A versão anterior passava. A nova atinge o limite de segurança do manipulador local que simula uma chamada sem resposta |
| 10 | Omitir a publicação da recusa no modo defeituoso | A versão anterior aceitava o quarto reservado. A nova detecta a fila vazia. A execução restaurada mede zero, uma e zero mensagens prontas |
| 11 | Devolver a recusa do quarto sem gravá-la | O caso antes aprovado agora falha ao reler a central |
| 12 | Permitir concluir o cancelamento sem conferir o resultado da liberação | A prova antiga passava. A nova exige que V11 aguarde quando o hotel responde 404 |

A2 motivou a prova de prazo, a inspeção da fila e a distinção entre aceitação e conclusão. A3 identificou as lacunas de persistência e liberação. Testei também um prestador local que devolve 202. Aceitar qualquer sucesso HTTP passou a falhar na reserva e na liberação. O quarto exige 201 ou 200 para avançar e a liberação exige 204. Os três revisores técnicos voltaram a avaliar os controles e concluíram sem pendências relevantes.

## Segunda reconstrução

A turma B recebeu `6ddedc645a79` e repetiu a transcrição e o ensaio isolado da oferta. As três tentativas conferiram com os 30 arquivos da edição. B1 pediu a delimitação da cópia de estudo. B2 distinguiu o 200 da repetição na 04 do primeiro par de pedidos da 03. B3 perguntou qual recusa está sendo tratada quando a aula 10 se recupera.

Explicitei a diferença entre um comportamento recuperado e um dado recuperado. Em 08, a confirmação antecipada e a rejeição sem reposição levam ao mesmo sintoma. A publicação seguinte usa uma mensagem nova. Em 10, reiniciar a aula limpa as filas. Em 16, a retomada da V7 ocorre entre processos da mesma execução. Se a central registrou um cancelamento com saldo pago, o alarme da aula 15 excluiria esse estado terminal. A dívida exige reconciliação.

Em cópias descartáveis, conferi ainda os exercícios propostos.

- O administrador deixou a reserva livre na falha da 02. Na recuperação, encontrei a reserva mantida e o caixa vazio.
- Pulando apenas a primeira gravação da 04, a segunda requisição devolveu 201 e o banco ainda tinha uma reserva. Ignorar o adiamento na 07 produziu três chamadas. A rejeição sem reposição na 08 imprimiu `voltou=False`.
- A falta do registro de envio na 09 interrompeu a conferência de outra conexão. Repetir a transição na 10 devolveu verdadeiro e depois falso.
- Retirar o sinal da V9 na 15 produziu `V6,V7,V9`. Ajustei a expectativa e repeti. A troca pela junção interna deixou apenas V7. Incluir a igualdade no limite de quinze minutos trouxe V5 indevidamente.

### Terceira conferência do software

B2 também chamou a atenção para a contagem fixa na 09, o significado da resposta ao exportador na 14 e o motivo da interrupção de V8 na 16. Repeti duas alterações em cópias antes e depois da revisão.

1. Publiquei uma terceira mensagem na segunda passagem. A versão anterior lia duas e aprovava. A revista mede duas prontas antes do consumo e zero depois. Ela detectou a quantidade inicial divergente.
2. Troquei o `Unavailable` deliberado pelo vencimento do prazo. Mesmo registrando a emissão e deixando a central em `embarcar`, essa mudança agora é recusada. A revisão anterior aceitava a falha por outro motivo.

No rastreamento, imprimi o identificador da raiz para distinguir execuções. Medi uma resposta HTTP de sucesso do exportador OTLP em cada uma das três passagens e vi a relação local entre pai e filho alternar entre correta, incorreta e correta. Essa contagem não mede quantas atividades ficaram visíveis na tela do painel. Os revisores do software conferiram a alteração e não identificaram pendências relevantes.

## Terceira reconstrução e contraprovas

A turma C começou pelas páginas `9d5b0a0b8f67`, sem o pacote ou os fontes do projeto. Os três agentes reproduziram os 30 arquivos, ensaiaram a oferta da aula 01 em uma cópia isolada e reconheceram a falha e a recuperação. A transcrição assistida dos blocos confere a possibilidade de montagem. A leitura separada revelou questões que a igualdade de arquivos não responderia.

- C1 distinguiu a emissão da passagem do pagamento e perguntou onde deveria fazer as mudanças. Agora o leitor guarda a cópia fora de `aulas` e edita o caminho efetivamente lido. Nas aulas 11 e 12 dois quadros orientam a leitura das provas por viagem. Na 10, a confirmação da recusa passou a exigir uma reserva conciliada. Tanto uma linha ausente quanto um quarto já livre produzem zero alterações, mas só o segundo resultado permite confirmar. Simular sucesso nos dois casos interrompeu a prova de V8.
- C2 perguntou quando V7 foi gravada. Na 04, saltei a gravação inicial e devolvi 200 ao criar na repetição. A edição anterior aprovava. A nova mostrou `antes da repetição=ausente` e saiu com 42. Na 08 retirei a confirmação da segunda entrega. Na 09 e na 10 retirei a confirmação do consumo. As três versões antigas aprovavam. As novas detectaram entregas pendentes ao consultar a fila depois de fechar o canal. São três leituras espaçadas em 100 ms, com um consumidor isolado. Não generalizo o resultado a outros consumidores ou a entregas posteriores.
- C3 separou o que o coordenador sabe do que a viação talvez já tenha concluído. A etapa `embarcar` ainda pede emissão ou confirmação. Na 15, recomeçar uma tentativa sem progresso não rejuvenesce a pendência.

Em nova revisão, os três técnicos notaram que repetir uma liberação antes da consulta podia efetuar a própria compensação que o teste deveria conferir. Retirei o trabalho do consumidor e deixei a confirmação. Antes, a prova passava. Agora vi `FALHA 10 quarto esquecido`. A consulta exige V7 livre antes de repetir o trabalho. Na 08 e na 09, a falha didática escapava da inspeção do canal. Ao omitir as confirmações no modo `erro`, obtive a falha didática esperada mesmo com a entrega pendente. Depois de adiar a propagação de `Prova`, a mesma omissão interrompeu os dois ensaios pela entrega pendente. Um laboratório parou na partida do intermediário. Repeti a prova em bancada isolada com os serviços prontos. A recuperação das três aulas e a revisão técnica seguinte passaram.

Os três estudantes preservaram o primeiro resultado e reconstruíram os quatro fontes alterados em outra pasta. Na releitura, refinei a descrição da etapa de emissão, do uso de `Mudar` e dos identificadores na aula 14. A identidade da viagem não se confunde com a de cada rastro. Os três voltaram às páginas e não registraram pendências relevantes. A versão final das páginas tem prefixo `552dbff22f70`. O texto montado, o pacote e cada reconstrução revista coincidem nos 30 arquivos e permissões de execução.

## Verificação integrada

Para cada edição reconstruída, montei o programa a partir do texto e conferi o pacote correspondente. A verificação integral de 16 aulas inclui uma execução normal, a falha identificada e a recuperação de cada uma. Há 32 aprovações dessas aulas e mais 12 indicações de sucesso de processos filhos. Nas aulas 13 e 16 conferi também as sequências de retomada e o destino do pagamento. A prova usou PostgreSQL, RabbitMQ, HTTP, gRPC, processos locais e o receptor OTLP do painel.

Em cada trio, usei bancos distintos para as três provas complementares nas reconstruções. Verifiquei por SQL a única emissão de V7 e a baixa da saída na 09, os cancelamentos de V7 e V8 e a pendência de V9 sem lançamento na 12. Na 16, V7 terminou livre, recusada, estornada e cancelada. V8 terminou reservada, emitida, paga e confirmada. Repeti a sequência completa e as três provas após a revisão da turma C.

Conferi também 36 blocos de terminal por sintaxe, 74 destinos locais e seis recursos da edição. Os exercícios de integração usaram os canais locais de teste. Não fiz inspeção visual da interface do painel, teste com usuários humanos, operação em serviço externo ou publicação. Os ensaios com falhas simuladas não demonstram garantias de entrega em uma rede real.
