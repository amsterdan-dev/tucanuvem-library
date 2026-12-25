# IA generativa em aplicações ASP.NET Core

- **Autora:** Tucanuvem
- **Edição:** 1ª edição, 24 de dezembro de 2026
- **Idioma:** Português do Brasil

> **Como esta edição foi feita.** Tucanuvem é a assinatura editorial. Usamos inteligência artificial na escrita e na revisão do texto, nos exemplos de código e na criação da capa. Os exercícios do projeto foram testados em Docker.
>
> Esta é uma publicação independente, sem vínculo, autorização, patrocínio ou aprovação da Microsoft ou dos demais titulares das marcas citadas.
>
> **Licenças.** Texto original de Amsterdan Vasconcelos, publicado pela Tucanuvem sob [CC BY-NC-ND 4.0](https://creativecommons.org/licenses/by-nc-nd/4.0/deed.pt-br). Código próprio dos exemplos e do projeto sob [licença MIT](https://tucanuvem.up.railway.app/codigo-mit.txt). Capas e ilustrações próprias têm direitos reservados. Materiais de terceiros seguem seus próprios termos. Veja [como compartilhar](https://tucanuvem.up.railway.app/termos).

“Na semana passada foram 9 caixas. Hoje quero 3 resmas de A4 75g. Aproveita e põe duas caixas de canetas azuis. Chega sexta?”

Clara tem quatro minutos para dar retorno à Escola Ipê. Marque no papel cada número que vira quantidade na cotação. Circule as informações que faltam para responder à última pergunta. Um programa pode reconhecer cada número da frase e fechar a venda errada.

Vamos construir o **Resma**, uma mesa de orçamentos B2B. Você vai entregar a Clara uma tela em que ela lê a mensagem, pede ajuda a um modelo local, confere as sugestões, escolhe produtos e aprova uma versão com preço e prazo verificáveis. Vamos tirar o modelo do ar durante um atendimento. O que Clara ainda consegue fazer?

Siga uma caixa até a tela. No capítulo 14 o programa separa os itens da conversa. No 28 você confere o que a aprovação vai registrar. No [capítulo 30](30%20-%20O%20atendimento%20inteiro%20pelo%20teclado.md), a mesa ganha a lista de orçamentos, o catálogo com embalagens, o assistente e a revisão por teclado. Compare o que o modelo sugeriu com o que Clara decidiu cobrar.

## Antes do turno

Traga noções de métodos, coleções e classes em C#. Circula e Pauta ajudam com a linguagem e HTTP. Comece em uma pasta vazia. Basta um editor, Bash, Docker com Compose para contêineres Linux e um navegador. Reserve internet e espaço para imagens, pacotes e dois modelos. Usaremos CPU. O tempo depende do equipamento. Use só dados fictícios. O exercício termina em uma aprovação interna, sem enviar e-mail ou efetivar vendas.

**Máquina A** e **Máquina B** são terminais na mesma pasta. Execute os blocos Bash na máquina, salvo indicação explícita. **Arquivo** dá o conteúdo completo. Crie as pastas indicadas no caminho com o editor, use UTF-8 e finais de linha LF. **Substitua** troca uma ocorrência exata pelo bloco **Por**. Ao reescrever, troque o arquivo todo. Guarde as mudanças de montagem e desfaça as experiências temporárias. Pare a aplicação com Ctrl+C antes de alterar dependências ou testar na mesma pasta. Ao mudar de dia, volte à mesma pasta e confira a última prova.

Faça uma previsão antes de rodar cada experiência. Em uma folha, anote entrada, expectativa, observação e decisão. Se uma resposta gerada divergir da nossa, preserve a divergência. A comparação depende dela. Você pode avançar pela rota manual durante uma indisponibilidade e voltar às experiências reais quando recuperar os modelos.

## Parte 1 · O pedido no balcão

1. [A primeira resposta da mesa](01%20-%20A%20primeira%20resposta%20da%20mesa.md) Separe o arquivo que você edita do processo que responde.
2. [Quando dois significam vinte](02%20-%20Quando%20dois%20significam%20vinte.md) Teste uma conta que engana quando se vende por unidade.
3. [A tela que deixa uma dúvida em aberto](03%20-%20A%20tela%20que%20deixa%20uma%20d%C3%BAvida%20em%20aberto.md) Faça a mesa preservar o pedido incompleto.
4. [A regra que escolheu a compra errada](04%20-%20A%20regra%20que%20escolheu%20a%20compra%20errada.md) Construa uma referência barata e encontre a primeira escolha perigosa.
5. [Uma resposta que veio de outro processo](05%20-%20Uma%20resposta%20que%20veio%20de%20outro%20processo.md) Converse com um modelo local e meça o que aconteceu.

## Parte 2 · Uma sugestão sob exame

6. [O mesmo botão, dois clientes](06%20-%20O%20mesmo%20bot%C3%A3o%2C%20dois%20clientes.md) Troque o provedor sem trocar a página.
7. [Um objeto bem formado pode estar errado](07%20-%20Um%20objeto%20bem%20formado%20pode%20estar%20errado.md) Diferencie transporte, formato, domínio e interpretação.
8. [Mostre o trecho de onde veio o número](08%20-%20Mostre%20o%20trecho%20de%20onde%20veio%20o%20n%C3%BAmero.md) Localize um trecho literal e conteste a relação entre os campos.
9. [A pergunta que completa a mensagem](09%20-%20A%20pergunta%20que%20completa%20a%20mensagem.md) Faça uma pergunta curta e rejeite uma resposta atrasada.
10. [Qual instrução ganhou?](10%20-%20Qual%20instru%C3%A7%C3%A3o%20ganhou.md) Reproduza quarenta pedidos e conte os erros que o HTTP esconde.

## Parte 3 · A empresa, o comprador e a ficha

11. [Amanhã a ficha ainda estará aqui?](11%20-%20Amanh%C3%A3%20a%20ficha%20ainda%20estar%C3%A1%20aqui.md) Siga um orçamento da memória até o disco do PostgreSQL.
12. [Duas distribuidoras têm a ficha 7](12%20-%20Duas%20distribuidoras%20t%C3%AAm%20a%20ficha%207.md) Proteja duas fichas de mesmo número em sessões diferentes.
13. [O preço que vale para esta escola](13%20-%20O%20pre%C3%A7o%20que%20vale%20para%20esta%20escola.md) Calcule o mesmo produto em dois contratos e no limite da vigência.
14. [Papel e canetas na mesma frase](14%20-%20Papel%20e%20canetas%20na%20mesma%20frase.md) Detecte uma linha esquecida e mantenha a pergunta sobre entrega.
15. [A resposta chegou depois da correção](15%20-%20A%20resposta%20chegou%20depois%20da%20corre%C3%A7%C3%A3o.md) Impeça uma gravação antiga e descarte a leitura atrasada.

## Parte 4 · Palavras e vetores

16. [O cliente diz sulfite](16%20-%20O%20cliente%20diz%20sulfite.md) Recupere um produto por apelido da loja.
17. [Por que a caneta passou na frente do papel?](17%20-%20Por%20que%20a%20caneta%20passou%20na%20frente%20do%20papel.md) Calcule a distância de dois vetores antes de confiar em 1.024 coordenadas.
18. [A vaga roubada na lista de três](18%20-%20A%20vaga%20roubada%20na%20lista%20de%20tr%C3%AAs.md) Reproduza uma perda de cobertura causada pelo filtro tardio.
19. [Vale somar as duas buscas?](19%20-%20Vale%20somar%20as%20duas%20buscas.md) Compare duas listas sem somar escalas incompatíveis.
20. [Trocar o modelo sem misturar os vetores](20%20-%20Trocar%20o%20modelo%20sem%20misturar%20os%20vetores.md) Troque a geração ativa sem expor um lote incompleto.

## Parte 5 · O que podemos prometer

21. [Duas políticas, uma data](21%20-%20Duas%20pol%C3%ADticas%2C%20uma%20data.md) Leia a regra vigente preservando a exceção.
22. [Primeiro busque, depois responda](22%20-%20Primeiro%20busque%2C%20depois%20responda.md) Separe o erro de recuperação do erro de geração.
23. [Uma citação verdadeira e uma promessa falsa](23%20-%20Uma%20cita%C3%A7%C3%A3o%20verdadeira%20e%20uma%20promessa%20falsa.md) Desmonte uma promessa falsa apoiada por uma referência real.
24. [Até onde uma ferramenta pode ir?](24%20-%20At%C3%A9%20onde%20uma%20ferramenta%20pode%20ir.md) Dê ao modelo uma consulta limitada e conte as chamadas.
25. [A sexta-feira da escola](25%20-%20A%20sexta-feira%20da%20escola.md) Faça um minuto mudar a data sem mudar o saldo.

## Parte 6 · A decisão de Clara

26. [O preço mudou enquanto a tela estava aberta](26%20-%20O%20pre%C3%A7o%20mudou%20enquanto%20a%20tela%20estava%20aberta.md) Congele a revisão comercial e descubra a diferença de três reais.
27. [Um clique com consequências](27%20-%20Um%20clique%20com%20consequ%C3%AAncias.md) Force uma falha depois da primeira gravação e verifique o recuo.
28. [Clara clicou duas vezes](28%20-%20Clara%20clicou%20duas%20vezes.md) Recupere o mesmo recibo depois de perder a resposta.
29. [Quem escolheu dez caixas?](29%20-%20Quem%20escolheu%20dez%20caixas.md) Reconstrua a diferença entre proposta e escolha sem copiar a conversa para logs.
30. [O atendimento inteiro pelo teclado](30%20-%20O%20atendimento%20inteiro%20pelo%20teclado.md) Percorra a mesa com teclado, resposta atrasada e tela de 320 pixels.

## Parte 7 · Quanto custa a ajuda

31. [O atendimento não pode esperar para sempre](31%20-%20O%20atendimento%20n%C3%A3o%20pode%20esperar%20para%20sempre.md) Estabeleça um prazo para a inferência e continue o atendimento manual.
32. [Uma escola ocupou toda a fila](32%20-%20Uma%20escola%20ocupou%20toda%20a%20fila.md) Ocupe uma vaga e prove que a outra empresa continua atendida.
33. [Onde foram parar os segundos?](33%20-%20Onde%20foram%20parar%20os%20segundos.md) Meça a fila, a consulta da ficha e a assistência sem exportar a conversa.
34. [A versão nova ficou mais convincente](34%20-%20A%20vers%C3%A3o%20nova%20ficou%20mais%20convincente.md) Recuse uma regressão cara mesmo com a mesma taxa de acerto.
35. [Deixar ligado, restringir ou remover?](35%20-%20Deixar%20ligado%2C%20restringir%20ou%20remover.md) Compare trabalho humano com e sem ajuda e decida o que manter.

## Parte 8 · Da imagem ao próximo plantão

36. [A imagem que sai da máquina de desenvolvimento](36%20-%20A%20imagem%20que%20sai%20da%20m%C3%A1quina%20de%20desenvolvimento.md) Separe a oficina da imagem que atende Clara.
37. [Primeiro o banco, depois o atendimento](37%20-%20Primeiro%20o%20banco%2C%20depois%20o%20atendimento.md) Inicie banco, migração, contas e proxy em uma composição independente.
38. [Voltar sem apagar o que aconteceu](38%20-%20Voltar%20sem%20apagar%20o%20que%20aconteceu.md) Comprove uma restauração em outro volume e escolha como recuar.
39. [O plantão da distribuidora](39%20-%20O%20plant%C3%A3o%20da%20distribuidora.md) Resolva três incidentes e confirme um turno inteiro por HTTPS.
40. [Três aparelhos na recepção](40%20-%20Tr%C3%AAs%20aparelhos%20na%20recep%C3%A7%C3%A3o.md) Leve o método a uma empresa de manutenção e descubra dois erros com o mesmo total.

## Para consultar durante a construção

Não é preciso abrir outra página para montar o projeto. Quando uma versão mudar, confira o contrato que importa para cada experiência.

| Pergunta que surgiu na mesa | Documentação de quem mantém a tecnologia |
| --- | --- |
| Por que o serviço atende pelo nome e a tarefa avulsa não publica a porta? | [Redes do Compose](https://docs.docker.com/compose/how-tos/networking/) e [execução de tarefas](https://docs.docker.com/reference/cli/docker/compose/run/) |
| O que meu cliente promete e o que o modelo consegue devolver? | [IChatClient no .NET](https://learn.microsoft.com/en-us/dotnet/ai/ichatclient) e [saída estruturada no Ollama](https://docs.ollama.com/capabilities/structured-outputs) |
| Por que o cookie sozinho não basta? | [Identity](https://learn.microsoft.com/en-us/aspnet/core/security/authentication/identity?view=aspnetcore-10.0) e [proteção contra requisições forjadas](https://learn.microsoft.com/en-us/aspnet/core/security/anti-request-forgery?view=aspnetcore-10.0) |
| Como o banco percebe outra gravação? | [Concorrência otimista no EF Core](https://learn.microsoft.com/en-us/ef/core/saving/concurrency) e [bloqueios no PostgreSQL](https://www.postgresql.org/docs/18/explicit-locking.html) |
| Como gerar, armazenar e buscar representações numéricas? | [Embeddings no Ollama](https://docs.ollama.com/api/embed), [pgvector](https://github.com/pgvector/pgvector) e [integração .NET](https://github.com/pgvector/pgvector-dotnet) |
| Como conferir a fonte e medir o resultado? | [Recuperação e geração](https://learn.microsoft.com/en-us/dotnet/ai/conceptual/rag) e [bibliotecas de avaliação](https://learn.microsoft.com/en-us/dotnet/ai/evaluation/libraries) |
| Quando a aplicação está pronta para receber tráfego? | [Ordem dos serviços](https://docs.docker.com/compose/how-tos/startup-order/), [sondas do ASP.NET Core](https://learn.microsoft.com/en-us/aspnet/core/host-and-deploy/health-checks?view=aspnetcore-10.0) e [restauração do banco](https://www.postgresql.org/docs/18/backup-dump.html) |
