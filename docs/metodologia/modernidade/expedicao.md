# Expedição

**Tentativa pela edição em português.** Acompanhei a etiqueta repetida desde a resposta perdida até a cobrança observada. Recompus a sequência de preço e relógio controlados, cliente em memória, imagem, pacto, banco e reinício. Na matriz do capítulo 12, todas as confirmações levavam `X-Confirm: yes`. Retirar a checagem desse cabeçalho ainda permitiria passar por todas as linhas. Também ficou uma dúvida sobre o motivo do `401` se o próprio servidor intercepta o redirecionamento. Projetei a contraprova com sessão e dono válidos, variando apenas a confirmação e inspecionando o registro antes do pedido aceito. Na sequência, distingui a repetição na fila dos testes de arquitetura, tela, mutação e carga.

**Confronto e correção.** Na referência, o evento de login impunha a mesma resposta ao esquema inteiro. Consultei, sem rede, o pacote de referência ASP.NET Core da imagem Docker do SDK 10.0.405 e confirmei a presença de `DisableCookieRedirect`. Usei a opção no grupo privado. A matriz agora exige ausência de redirecionamento, leitura sem escrita e duas recusas antes da confirmação válida. O validador remove a condição em cópia e exige o desvio de `400` para `204`. Conferir a disponibilidade da API não demonstra a execução da suíte, a segurança de um fluxo de login nem a política do navegador.

A prova de carga usa k6 2.4.0. Ao atualizar, confira os limites de latência, erros, iterações e identidade da etiqueta. Uma resposta 200 isolada não basta.

A reconstrução na CI revelou que as duas requisições sem sessão válida traziam o endereço de login junto ao 401. A asserção original confundia a presença de Location com um redirecionamento. O teste agora exige o código e o destino exato do esquema. Uma contraprova força o 302 mantendo o endereço.
