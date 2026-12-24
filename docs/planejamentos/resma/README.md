# IA generativa em aplicações ASP.NET Core

**Resma · Plano editorial v1 · 24 de dezembro de 2026**

Tucanuvem · C# e .NET · Português brasileiro · 8 partes, 40 capítulos

[Percurso capítulo por capítulo](roteiro.md) · [Aplicação e contratos](arquitetura.md) · [Contêineres e entrega](bancada.md) · [Avaliação e revisão](provas.md) · [Casos do ensaio](casos.csv)

## Uma pergunta de R$ 540

Clara prepara orçamentos para uma distribuidora de papelaria. Quando uma escola pede papel pelo site, ela lê a mensagem, localiza os produtos, consulta o preço da escola e confere o que consegue entregar. O **Resma** vai colocar a mensagem e a proposta na mesma tela. Clara poderá aproveitar o que o programa entendeu, corrigir um campo ou devolver uma pergunta ao comprador.

> “Me vê 2 de A4 75g.”

A escola costuma comprar de duas maneiras. Uma resma custa R$ 30. Uma caixa com dez resmas custa R$ 300. Antes de abrir o editor, faça as duas contas. Se Clara escolher a embalagem errada, a proposta muda de R$ 60 para R$ 600. O que ela pode preencher com segurança enquanto espera uma resposta?

A primeira tela deve aceitar o número 2 e deixar a embalagem pendente. A pergunta “São duas resmas avulsas ou duas caixas com dez resmas cada?” vale mais do que um total preciso calculado sobre um palpite. No ensaio de pesquisa, o modelo escolheu caixa nas duas instruções testadas. Voltaremos a essa mensagem quando houver um modelo real, uma busca, um banco e uma aprovação.

## Aonde queremos chegar

> “Na semana passada foram 9 caixas. Hoje quero 3 resmas de A4 75g e duas caixas de canetas azuis. Dá para entregar até sexta?”

O leitor deve mostrar, no navegador, como a equipe chega a duas linhas, R$ 138 e uma pergunta sobre o destino. O comprador informa o bairro. Clara encontra a política vigente, distingue prazo usual de promessa de entrega e revisa o texto. Outra pessoa altera o preço antes da aprovação. A proposta antiga para, a nova mostra R$ 141 e, mesmo com perda da resposta, a repetição da confirmação recupera um único comprovante. [Valores, datas e efeitos esperados](arquitetura.md#o-turno-de-clara).

**Competência de saída.** Diante de uma mensagem inédita, localizar o primeiro passo em que a interpretação se afastou do pedido, proteger o negócio desse erro e medir se o recurso economiza trabalho. O aluno entrega uma aplicação única, com tela, API, banco, modelo local, testes e imagem de execução. O exercício final muda para uma empresa de manutenção.

## Como construir

| Parte | O que o aluno já consegue mostrar ao terminar | Decisão que fica para a próxima parte |
| --- | --- | --- |
| [1 · 01 a 05](roteiro.md#parte-1) | Uma calculadora no navegador, uma regra em C# e a primeira resposta do modelo local | Como transformar a frase em campos que o vendedor pode revisar? |
| [2 · 06 a 10](roteiro.md#parte-2) | Uma sugestão rastreável com ausências, correções e avaliação por campo | Como conservar o trabalho e separar os clientes? |
| [3 · 11 a 15](roteiro.md#parte-3) | Uma mesa persistente com acesso por empresa, vários itens e proteção contra edição atrasada | Como encontrar um produto descrito com outras palavras? |
| [4 · 16 a 20](roteiro.md#parte-4) | Busca exata, por termos e por significado, com comparação e troca de índice | Como responder sobre regras da loja com uma fonte? |
| [5 · 21 a 25](roteiro.md#parte-5) | Política citada, consulta limitada de saldo e resposta revisável | O que precisa ser reconferido ao aprovar? |
| [6 · 26 a 30](roteiro.md#parte-6) | Aprovação humana, reenvio seguro, histórico e prova pelo navegador | Qual é o custo de manter a IA ligada? |
| [7 · 31 a 35](roteiro.md#parte-7) | Atendimento com falhas, limites de consumo e comparação honesta entre métodos | Como empacotar e recuperar a versão que passou? |
| [8 · 36 a 40](roteiro.md#parte-8) | Implantação em Docker, restauração, recuo e uma defesa técnica em outro setor | Onde esse recurso merece entrar no produto do leitor? |

Cada etapa modifica o mesmo sistema. A primeira inferência chega no capítulo 05. A primeira comparação com as regras chega no 10. O aluno vê uma utilidade antes de precisar entender vetores, índices ou migrações. O percurso principal utiliza modelos prontos, roda em CPU e prevê a medição dos limites da máquina. Nenhuma conta paga, kit de desenvolvimento ou banco local precisa ser instalado fora dos contêineres.

## Como acolher quem está começando

Antes do capítulo 01, propor quatro perguntas rápidas. Incluir uma pequena recuperação no primeiro uso de cada habilidade. As leituras indicadas permitem aprofundar sem obrigar o estudante a executar outro projeto.

| Dificuldade | Recuperação dentro de Resma | Livro que orienta a abordagem |
| --- | --- | --- |
| Distinguir um método de quem o chama | Seguir 2 e 3.000 centavos da página até o cálculo, passando pelos parâmetros | [Circula](../../../books/csharp/circula/pt-br/Sum%C3%A1rio.md) |
| Entender o que atravessa uma requisição | Comparar o formulário, o corpo enviado e o estado devolvido | [Pauta](../../../books/csharp/pauta/pt-br/Sum%C3%A1rio.md) |
| Escolher um teste que separe dois programas | Aceitar uma resma nos dois e trocar só a embalagem no segundo exemplo | [Tarifa](../../../books/csharp/tarifa/pt-br/Sum%C3%A1rio.md) e [Expedição](../../../books/csharp/expedicao/pt-br/Sum%C3%A1rio.md) |
| Ler uma consulta | Prever as linhas de duas empresas com o mesmo código e conferir pelo cliente SQL do contêiner | [Almoxarifado](../../../books/csharp/almoxarifado/pt-br/Sum%C3%A1rio.md) |

A posição sugerida na estante é após [Balcão](../../../books/csharp/eshop-on-web/pt-br/Sum%C3%A1rio.md). A leitura pressupõe familiaridade básica com C# e HTTP. A página ensina o necessário de Razor, banco, tarefas assíncronas, permissões e IA no primeiro uso. O nome Resma lembra o erro de embalagem que abre a história. “Atacado” identificaria o setor, mas deixaria de apontar essa decisão.

## Como dar profundidade às aulas

1. Mostrar a tela ou a fala que motivou a mudança. Retomar o resultado do capítulo anterior e apresentar a regra de negócio antes da previsão.
2. Percorrer um dado à mão. Seguir o número 10 da frase “uma caixa com dez resmas” até o campo de conteúdo da embalagem. Só então apresentar o nome da técnica que resolve a dificuldade.
3. Distinguir arquivo completo, trecho a substituir e recorte para leitura. Nomear a pasta, o terminal, os serviços ativos, o comando por extenso e a primeira saída que o aluno deve reconhecer. Acrescentar o atalho ao `./m` depois de explicar as duas pontas do comando.
4. Fazer uma solução plausível falhar pelo motivo certo. Manter um caso que continua funcionando, recuperar o sistema e repetir a verificação antes de seguir.
5. Propor uma variação com menos ajuda. A resolução aparece depois da tentativa, explicita a evidência mínima e admite caminhos diferentes. Encerrar com o que ficou salvo, como parar e uma dúvida que o estado atual ainda não resolve.

## Uma aula vista de perto

No capítulo 08, Clara recebe “Uma caixa com dez resmas de A4. Não sei a gramatura”. A aula começa com o desenho de uma caixa grande e dez maços dentro dela. Ao lado do desenho o estudante preenche um comprovante com três espaços. Quantas embalagens serão entregues? Quantas resmas existem em cada embalagem? O cliente escolheu a gramatura?

| Momento da oficina | Ação de quem estuda | Observação que decide o próximo passo |
| --- | --- | --- |
| Antes da IA | Circular “uma caixa” e sublinhar “dez resmas” | Os dois números são legítimos e têm funções diferentes. |
| Cliente controlado | Injetar a sugestão de dez caixas que apareceu na pesquisa | O objeto tem o tipo esperado. O número está na mensagem. As duas verificações deixam o defeito passar. |
| Regra comercial | Separar unidades pedidas de conteúdo por unidade e marcar a divergência na tela | Aceitar dez caixas agora pede intervenção. Apenas trocar o valor para um não resolve a gramatura ausente. |
| Recuperação | Corrigir para uma caixa, verificar que a gramatura segue vazia e manter a revisão incompleta | O orçamento precisa de mais uma pergunta. No capítulo 09 a pergunta passará a fazer parte da conversa. |
| Tentativa individual | Resolver “Duas caixas com doze canetas cada” e depois “Quero doze canetas avulsas” | Uma regra que pega sempre o primeiro número ainda precisa distinguir a embalagem. Adiar a discussão de disponibilidade comercial até o catálogo. |

**Pista opcional.** Desenhe as unidades que o vendedor tira da prateleira e escreva o que há dentro de cada uma.

**Critério para a resposta comentada.** Na primeira mensagem de canetas, o pedido tem duas embalagens com doze unidades cada. Na segunda, o comprador descreveu doze unidades avulsas. A tela pode preservar essa intenção mesmo se a distribuidora só vender caixas. Aceitar uma embalagem equivalente exige confirmar a substituição. A pergunta a levar para o capítulo 13 é quem pode dizer o que existe para vender.

## Do planejamento à edição

Este é o plano original, anterior à autorização de escrita. A produção avançou em conjunto com a implementação. O [sumário da primeira edição](../../../books/csharp/resma/pt-br/Sum%C3%A1rio.md) contém o percurso do estudante. Para executar o resultado, use o [projeto de referência](../../../books/csharp/resma/project/README.md). O [parecer da edição](../../metodologia/auditoria-resma-projeto-livro.md) registra as reconstruções e as diferenças entre as provas previstas e as realizadas.

A bancada final usa perfil local por diretório, banco e pesos em volumes. A preparação da entrega separa migração e contas. A composição editorial recompila a solução final, exige a integração com banco e verifica o placar gravado. A montagem sequencial, o navegador, as medições com os modelos e a restauração ficam em ensaios próprios. A implantação da mesa é local. A publicação na Tucanuvem distribui o livro e mantém o código acessível no GitHub.
