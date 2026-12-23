# Expedição · Testes de APIs em .NET

## Quando uma prova depende do computador

Uma reconstrução independente da edição `bacbdbf` encontrou uma falha intermitente na aula 11. A transportadora já havia registrado a caixa de 804 g. Antes de a bancada conseguir interromper o intermediário, o cliente recebeu `200`. Na repetição sem mudar o código, a conexão caiu no momento desejado. O controle de quatro segundos também limitava o tempo disponível para observar a confirmação e interromper o processo.

Separamos os objetivos. Em 803 g cada tentativa continua vencendo em quatro segundos. Só para a queda de 804 g a bancada recria o serviço com uma janela maior e consulta o contador no processo auxiliar já em execução. A confirmação do parceiro continua sendo o sinal para interromper o serviço. A prova recusa resposta HTTP, expiração do cliente e falha genérica da ferramenta. Exige encerramento da conexão, retomada, número correspondente ao banco e a contagem exata das confirmações.

Na bancada editorial, introduzimos **seis segundos de espera depois do sinal**. A conexão terminou com `curl` 52. Ao repetir a operação, o mesmo registro forneceu a etiqueta. O segundo estudante chegou ao resultado sem essa espera artificial. A bancada ainda depende de recursos suficientes para iniciar os serviços e operar dentro dos prazos. O teste mede a recuperação de uma interrupção local.

## O papel bate com o banco?

- Na aula 10, duas chamadas simultâneas e uma segunda remessa com o mesmo peso permitem conferir a identidade de cada etiqueta. Em uma cópia, alteramos em dez unidades todos os números devolvidos pelo auxiliar ao chamador. A igualdade entre as duas respostas sobreviveu. A comparação com o PostgreSQL acusou a divergência. Restaurado o auxiliar, a mesma prova passou.
- Na 11, o simulador de 805 g devolve uma confirmação legível para 806 g. A resposta precisa ser `502`. A consulta final verifica as cinco remessas, com as identidades e os pesos enviados. Para 801 e 804 g, também confere os números entregues ao balcão.
- Na 13, exigimos a linha de 905 g com o número correto **antes** da confirmação no Redis. A entrega pendente passou ao segundo consumidor e a repetição conservou uma emissão.
- Na 15, a edição do peso retira o recibo anterior. O Chromium segurou o envio e simulou a perda da conexão. Os campos permaneceram bloqueados durante o envio e voltaram a funcionar após a falha. A tela conservou a remessa para a retomada.
- Na 17, cada usuário virtual compara as voltas com a primeira etiqueta. O controle original detectou a expectativa errada de 502 g mesmo quando todas as requisições HTTP tiveram sucesso. Na edição revista, duas execuções completaram 282 e 278 pares válidos com quatro usuários. São medidas locais da API em memória, sem estimativa de capacidade de produção.

## Reconstrução e limites

Foram duas montagens independentes a partir dos capítulos, em pastas vazias. Nas duas edições os **59 arquivos ensinados** coincidiram byte a byte com a respectiva referência. A licença, o README e os dois auxiliares editoriais são adicionais. A primeira montagem seguiu a ordem das aulas, incluindo o defeito de peso que sobrevive ao esquema do contrato e a comparação entre cobertura e mutações. A segunda remontou as 18 aulas e repetiu a suíte final, o banco acumulado, a interrupção, a reentrega, o navegador e a carga. Um filtro de relatório perdeu os códigos de saída dos controladores nessa primeira passagem da contraprova. Os resultados dos contêineres foram conferidos e o banco passou novamente sem o filtro, com cliente persistente. A bancada editorial executou também os roteiros com clientes efêmeros.

O validador da referência reconstruiu e executou as 18 etapas em Docker, incluindo os defeitos planejados e os 37 testes finais. A migração recebeu a verificação de ida, recusa da reversão destrutiva, retorno seguro e reaplicação preservando a etiqueta. Usamos redes de estudo e dados fictícios. Uma leitura-piloto humana permanece fora do escopo.

Passaram os 32 testes locais do leitor. Em cada tema o Chromium percorreu 19 páginas, dois recursos, 204 blocos de código, 71 links e 18 cópias por teclado, a 360 px no claro e 1280 px no escuro. Inventário sem alteração.

**Entrega confirmada.** [Acervo a95c0cb](https://github.com/caranguejo-mg/tucanuvem-library/actions/runs/50565552102) · [Leitura pública](https://tucanuvem.up.railway.app/livros/testes-de-apis-em-net-1-edicao-2026-12-17/pt-br/sumario). 19 páginas 2 recursos e 2 rotas 404 confirmados. Catálogo `f90c02d8c39dd060b118d816f0e2eb997537dc3116590abfebe8215654edf1cc`. 6 objetos enviados, 5 páginas indexadas, 31 edições reutilizadas.
