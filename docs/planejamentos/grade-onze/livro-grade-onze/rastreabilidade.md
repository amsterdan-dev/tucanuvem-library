# Grade Onze · do código ao capítulo

**Planejamento editorial v004 · 23/12/2026** · [Plano](planejamento.md) · [Roteiro com contraprovas](roteiro.md)

**Como usar.** Se uma revisora quiser saber onde entra a corrida pela última camisa, procure S11. O primeiro link abre a linha do aceite em `f3c154e`. O capítulo 20 prepara o estoque. O 46 comprova a jornada completa. Na futura revisão, o resultado esperado será comparado à reconstrução da aula. A associação por si só comprova cobertura temática.

## Oito entregas, oito pontos de revisão

| Parte | Entrega do software | Referência histórica | Início da sequência didática |
| --- | --- | --- | --- |
| 1 | A primeira loja | [27fac4e](https://github.com/caranguejo-mg/grade-onze/commit/27fac4e55fd2d736f943dd8b19e5b10f4ec2d2f6) → [b3b4368](https://github.com/caranguejo-mg/grade-onze/commit/b3b4368926ba6ac475bd314476a2df80df3776d2) | [01 · Quem ficou sem camisa?](roteiro.md#cap-01) |
| 2 | Duas lojas, uma plataforma | [f48f790](https://github.com/caranguejo-mg/grade-onze/commit/f48f790fd4f6cca688c0c3f3504a02795e9f3165) → [aa980bd](https://github.com/caranguejo-mg/grade-onze/commit/aa980bdeb38b71b7b0dea9b002c59239958b7b3b) | [10 · Uma tarefa muda de loja](roteiro.md#cap-10) |
| 3 | Uma compra que resiste à repetição | [18b89d1](https://github.com/caranguejo-mg/grade-onze/commit/18b89d1aebd2ece72cbeedf92c8c2373e9c3a772) | [17 · A cor que chegou atrasada](roteiro.md#cap-17) |
| 4 | A encomenda do time | [f883348](https://github.com/caranguejo-mg/grade-onze/commit/f88334848acf9710f47eabd40596a0f643f484ad) | [25 · A proposta da capitã](roteiro.md#cap-25) |
| 5 | Da arte ao corte | [3ac4d8c](https://github.com/caranguejo-mg/grade-onze/commit/3ac4d8cc73a314edbf1ddcbb0617f400468c5a55) | [31 · O que foi aprovado?](roteiro.md#cap-31) |
| 6 | O calção que faltou | [4ee31c9](https://github.com/caranguejo-mg/grade-onze/commit/4ee31c90f12047344e3389f54056bfd5ff78f399) | [36 · Onze kits completos](roteiro.md#cap-36) |
| 7 | A loja depois de uma falha | [87ca6fd](https://github.com/caranguejo-mg/grade-onze/commit/87ca6fd0657073623cda761a9ee7fbc7212af258) | [41 · A vitrine demorou. Onde?](roteiro.md#cap-41) |
| 8 | Aceite e mudança de regra | [805570d](https://github.com/caranguejo-mg/grade-onze/commit/805570d3fe62c04def7fb89c89b8b2684c5837ea) → [f3c154e](https://github.com/caranguejo-mg/grade-onze/commit/f3c154eccfc90185f6447f68099c81029f7f4c8e) | [45 · Das coleções ao fechamento das cinco integrações](roteiro.md#cap-45) |

A história parte de [60eb9d3](https://github.com/caranguejo-mg/grade-onze/commit/60eb9d390354287febd48b1da8a07427e564efbe). As revisões intermediárias ajudam a explicar a ordem das decisões. O resultado técnico vigente é [f3c154e](https://github.com/caranguejo-mg/grade-onze/commit/f3c154eccfc90185f6447f68099c81029f7f4c8e). A simulação de [aa5aee8](https://github.com/caranguejo-mg/grade-onze/commit/aa5aee8697093a558381a2ec7251829b62564dec) pertence a um momento anterior. A referência final corrige alguns comportamentos que aparecem mais cedo na aprendizagem. Ensinar o comportamento corrigido na primeira passagem e estudar o defeito na retomada. Marcar toda falha reconstruída como experiência didática. Evitar atribuir a ordem dos testes à história de um commit agrupado.

## 39 itens de engenharia

B cobre sete regras do backend, F cobre seis da interface e I cobre sete de infraestrutura. D reúne oito decisões de domínio e operação. T acrescenta onze testes. O [parecer original](https://github.com/caranguejo-mg/grade-onze/blob/f3c154eccfc90185f6447f68099c81029f7f4c8e/docs/aceite.md) informa os limites de cada execução. T8 requer uma equipe com revisão independente. T10 exige histórico de versões. T11 com imagens assinadas depende de evidências externas. A edição distinguirá a prática local da verificação no servidor.

| Referência no projeto | Decisão ou caso | Capítulo principal |
| --- | --- | --- |
| [B1](https://github.com/caranguejo-mg/grade-onze/blob/f3c154eccfc90185f6447f68099c81029f7f4c8e/docs/aceite.md#L52) | Cobrança | [21 · Duas abas, uma compra](roteiro.md#cap-21) |
| [B2](https://github.com/caranguejo-mg/grade-onze/blob/f3c154eccfc90185f6447f68099c81029f7f4c8e/docs/aceite.md#L53) | Grade | [28 · A goleira veste dois tamanhos](roteiro.md#cap-28) |
| [B3](https://github.com/caranguejo-mg/grade-onze/blob/f3c154eccfc90185f6447f68099c81029f7f4c8e/docs/aceite.md#L54) | Tarefas | [10 · Uma tarefa muda de loja](roteiro.md#cap-10) |
| [B4](https://github.com/caranguejo-mg/grade-onze/blob/f3c154eccfc90185f6447f68099c81029f7f4c8e/docs/aceite.md#L55) | Loja suspensa | [38 · Atendimento com a loja suspensa](roteiro.md#cap-38) |
| [B5](https://github.com/caranguejo-mg/grade-onze/blob/f3c154eccfc90185f6447f68099c81029f7f4c8e/docs/aceite.md#L56) | Revisão | [06 · O contrato que atravessa a rede](roteiro.md#cap-06) |
| [B6](https://github.com/caranguejo-mg/grade-onze/blob/f3c154eccfc90185f6447f68099c81029f7f4c8e/docs/aceite.md#L57) | Bancada | [33 · A bancada das nove](roteiro.md#cap-33) |
| [B7](https://github.com/caranguejo-mg/grade-onze/blob/f3c154eccfc90185f6447f68099c81029f7f4c8e/docs/aceite.md#L58) | Ordem impressa | [34 · Uma ordem impressa ficou velha](roteiro.md#cap-34) |
| [F1](https://github.com/caranguejo-mg/grade-onze/blob/f3c154eccfc90185f6447f68099c81029f7f4c8e/docs/aceite.md#L64) | Prova visual | [32 · Quem pode aprovar o uniforme?](roteiro.md#cap-32) |
| [F2](https://github.com/caranguejo-mg/grade-onze/blob/f3c154eccfc90185f6447f68099c81029f7f4c8e/docs/aceite.md#L65) | Compra sem protocolo | [21 · Duas abas, uma compra](roteiro.md#cap-21) |
| [F3](https://github.com/caranguejo-mg/grade-onze/blob/f3c154eccfc90185f6447f68099c81029f7f4c8e/docs/aceite.md#L66) | Outra campanha | [27 · O conflito da campanha anterior](roteiro.md#cap-27) |
| [F4](https://github.com/caranguejo-mg/grade-onze/blob/f3c154eccfc90185f6447f68099c81029f7f4c8e/docs/aceite.md#L67) | Cor e imagem | [17 · A cor que chegou atrasada](roteiro.md#cap-17) |
| [F5](https://github.com/caranguejo-mg/grade-onze/blob/f3c154eccfc90185f6447f68099c81029f7f4c8e/docs/aceite.md#L68) | Última peça | [34 · Uma ordem impressa ficou velha](roteiro.md#cap-34) |
| [F6](https://github.com/caranguejo-mg/grade-onze/blob/f3c154eccfc90185f6447f68099c81029f7f4c8e/docs/aceite.md#L69) | Moderação | [14 · Duas lojas com o mesmo nome](roteiro.md#cap-14) |
| [I1](https://github.com/caranguejo-mg/grade-onze/blob/f3c154eccfc90185f6447f68099c81029f7f4c8e/docs/aceite.md#L75) | Primeiro PR | [09 · O primeiro PR e a primeira imagem](roteiro.md#cap-09) |
| [I2](https://github.com/caranguejo-mg/grade-onze/blob/f3c154eccfc90185f6447f68099c81029f7f4c8e/docs/aceite.md#L76) | Título | [09 · O primeiro PR e a primeira imagem](roteiro.md#cap-09) |
| [I3](https://github.com/caranguejo-mg/grade-onze/blob/f3c154eccfc90185f6447f68099c81029f7f4c8e/docs/aceite.md#L77) | Revogações | [44 · O banco esqueceu um corte](roteiro.md#cap-44) |
| [I4](https://github.com/caranguejo-mg/grade-onze/blob/f3c154eccfc90185f6447f68099c81029f7f4c8e/docs/aceite.md#L78) | Instalação antiga | [44 · O banco esqueceu um corte](roteiro.md#cap-44) |
| [I5](https://github.com/caranguejo-mg/grade-onze/blob/f3c154eccfc90185f6447f68099c81029f7f4c8e/docs/aceite.md#L79) | Imagens | [42 · Uma versão nova já gravou um pedido](roteiro.md#cap-42) |
| [I6](https://github.com/caranguejo-mg/grade-onze/blob/f3c154eccfc90185f6447f68099c81029f7f4c8e/docs/aceite.md#L80) | Ponto comum | [43 · Quanto do passado recuperar](roteiro.md#cap-43) |
| [I7](https://github.com/caranguejo-mg/grade-onze/blob/f3c154eccfc90185f6447f68099c81029f7f4c8e/docs/aceite.md#L81) | Migração | [42 · Uma versão nova já gravou um pedido](roteiro.md#cap-42) |
| [D1](https://github.com/caranguejo-mg/grade-onze/blob/f3c154eccfc90185f6447f68099c81029f7f4c8e/docs/aceite.md#L87) | Cancelamento | [30 · Uma camisa a menos](roteiro.md#cap-30) |
| [D2](https://github.com/caranguejo-mg/grade-onze/blob/f3c154eccfc90185f6447f68099c81029f7f4c8e/docs/aceite.md#L88) | Suspensão e cobrança | [22 · O dinheiro chegou tarde](roteiro.md#cap-22) |
| [D3](https://github.com/caranguejo-mg/grade-onze/blob/f3c154eccfc90185f6447f68099c81029f7f4c8e/docs/aceite.md#L89) | Corrida no corte | [35 · Trocaram o patrocinador](roteiro.md#cap-35) |
| [D4](https://github.com/caranguejo-mg/grade-onze/blob/f3c154eccfc90185f6447f68099c81029f7f4c8e/docs/aceite.md#L90) | Ajuste sem protocolo | [38 · Atendimento com a loja suspensa](roteiro.md#cap-38) |
| [D5](https://github.com/caranguejo-mg/grade-onze/blob/f3c154eccfc90185f6447f68099c81029f7f4c8e/docs/aceite.md#L91) | Volta ao elenco | [27 · O conflito da campanha anterior](roteiro.md#cap-27) |
| [D6](https://github.com/caranguejo-mg/grade-onze/blob/f3c154eccfc90185f6447f68099c81029f7f4c8e/docs/aceite.md#L92) | Estampas | [18 · Uma M para Ana, outra para Bia](roteiro.md#cap-18) |
| [D7](https://github.com/caranguejo-mg/grade-onze/blob/f3c154eccfc90185f6447f68099c81029f7f4c8e/docs/aceite.md#L93) | Mudança de credencial | [44 · O banco esqueceu um corte](roteiro.md#cap-44) |
| [D8](https://github.com/caranguejo-mg/grade-onze/blob/f3c154eccfc90185f6447f68099c81029f7f4c8e/docs/aceite.md#L94) | Movimentos físicos | [44 · O banco esqueceu um corte](roteiro.md#cap-44) |
| [T1](https://github.com/caranguejo-mg/grade-onze/blob/f3c154eccfc90185f6447f68099c81029f7f4c8e/docs/aceite.md#L100) | Cupom | [19 · O preço que a torcida aceitou](roteiro.md#cap-19) |
| [T2](https://github.com/caranguejo-mg/grade-onze/blob/f3c154eccfc90185f6447f68099c81029f7f4c8e/docs/aceite.md#L101) | Chave e revisão | [31 · O que foi aprovado?](roteiro.md#cap-31) |
| [T3](https://github.com/caranguejo-mg/grade-onze/blob/f3c154eccfc90185f6447f68099c81029f7f4c8e/docs/aceite.md#L102) | Capacidade exata | [33 · A bancada das nove](roteiro.md#cap-33) |
| [T4](https://github.com/caranguejo-mg/grade-onze/blob/f3c154eccfc90185f6447f68099c81029f7f4c8e/docs/aceite.md#L103) | Homônimas | [14 · Duas lojas com o mesmo nome](roteiro.md#cap-14) |
| [T5](https://github.com/caranguejo-mg/grade-onze/blob/f3c154eccfc90185f6447f68099c81029f7f4c8e/docs/aceite.md#L104) | Consulta antiga | [23 · A tela perdeu a conexão](roteiro.md#cap-23) |
| [T6](https://github.com/caranguejo-mg/grade-onze/blob/f3c154eccfc90185f6447f68099c81029f7f4c8e/docs/aceite.md#L105) | Reconexão | [23 · A tela perdeu a conexão](roteiro.md#cap-23) |
| [T7](https://github.com/caranguejo-mg/grade-onze/blob/f3c154eccfc90185f6447f68099c81029f7f4c8e/docs/aceite.md#L106) | Duas artes 3 | [31 · O que foi aprovado?](roteiro.md#cap-31) |
| [T8](https://github.com/caranguejo-mg/grade-onze/blob/f3c154eccfc90185f6447f68099c81029f7f4c8e/docs/aceite.md#L107) | Revisão especializada | [09 · O primeiro PR e a primeira imagem](roteiro.md#cap-09) |
| [T9](https://github.com/caranguejo-mg/grade-onze/blob/f3c154eccfc90185f6447f68099c81029f7f4c8e/docs/aceite.md#L108) | Título durante o E2E | [09 · O primeiro PR e a primeira imagem](roteiro.md#cap-09) |
| [T10](https://github.com/caranguejo-mg/grade-onze/blob/f3c154eccfc90185f6447f68099c81029f7f4c8e/docs/aceite.md#L109) | Alternância | [42 · Uma versão nova já gravou um pedido](roteiro.md#cap-42) |
| [T11](https://github.com/caranguejo-mg/grade-onze/blob/f3c154eccfc90185f6447f68099c81029f7f4c8e/docs/aceite.md#L110) | Retorno após escrita | [42 · Uma versão nova já gravou um pedido](roteiro.md#cap-42) |

### Uma regra pode exigir mais de uma aula

Uma entrada na tabela é o ponto de referência para a leitura. Para fechar cada item, cumprir também as retomadas abaixo. As provas parciais não recebem aceite integral.

| Prova | Primeiro passo | Onde concluir e como distinguir um falso positivo |
| --- | --- | --- |
| B5 e S04 | 06, etiqueta obrigatória e esquema inicial | 07, mutação de revision, cliente desatualizado e chave de consulta no mesmo cache |
| F4 | 17, atraso das três imagens | 18, selecionar verde com imagem indisponível e conferir o SKU gravado no carrinho |
| T1 | 19, recalcular cupom | 21 e 22, cupom vencido antes da gravação dá 409. Pedido anteriormente confirmado preserva R$ 90. Só uma nova intenção aceita pode chegar a R$ 100 |
| T6 | 23, reconectar sem escrita | 24, distinguir ajuste nunca enviado e resposta 202 perdida. Contar um único abatimento no segundo caso |
| S10 | 26, atribuição exclusiva | 29, duas escolhas da mesma inscrição viram linhas comerciais distintas |
| S15 | 36, retenção após o defeito | 37 a 39, retorno e reposição pela equipe, liberação com identidade preservada |
| I5, T11, S07 | 42, compatibilidade e exemplo de manifesto | 46, prova local com 0041. Atestação remota requer evidência própria |
| D7, D8, I6, S16 e S17 | 43 e 44, recuperação parcial | 46, restaurar o conjunto completo depois de todas as migrações |

## 17 cenários integrados

Cada código S corresponde ao número publicado em `docs/aceite.md`. A tabela aponta o primeiro capítulo responsável pela prova principal. O capítulo 46 reúne o conjunto para revisão.

| Referência no projeto | Decisão ou caso | Capítulo principal |
| --- | --- | --- |
| [S01](https://github.com/caranguejo-mg/grade-onze/blob/f3c154eccfc90185f6447f68099c81029f7f4c8e/docs/aceite.md#L118) | Fronteiras | [04 · Quem manda na transação?](roteiro.md#cap-04) |
| [S02](https://github.com/caranguejo-mg/grade-onze/blob/f3c154eccfc90185f6447f68099c81029f7f4c8e/docs/aceite.md#L119) | Experiência visual | [08 · O rascunho que sobrevive ao conflito](roteiro.md#cap-08) |
| [S03](https://github.com/caranguejo-mg/grade-onze/blob/f3c154eccfc90185f6447f68099c81029f7f4c8e/docs/aceite.md#L120) | Entrada no projeto | [02 · Uma pasta vazia e um nome na vitrine](roteiro.md#cap-02) |
| [S04](https://github.com/caranguejo-mg/grade-onze/blob/f3c154eccfc90185f6447f68099c81029f7f4c8e/docs/aceite.md#L121) | Contrato | [06 · O contrato que atravessa a rede](roteiro.md#cap-06) |
| [S05](https://github.com/caranguejo-mg/grade-onze/blob/f3c154eccfc90185f6447f68099c81029f7f4c8e/docs/aceite.md#L122) | Processo de equipe | [09 · O primeiro PR e a primeira imagem](roteiro.md#cap-09) |
| [S06](https://github.com/caranguejo-mg/grade-onze/blob/f3c154eccfc90185f6447f68099c81029f7f4c8e/docs/aceite.md#L123) | Entrega | [42 · Uma versão nova já gravou um pedido](roteiro.md#cap-42) |
| [S07](https://github.com/caranguejo-mg/grade-onze/blob/f3c154eccfc90185f6447f68099c81029f7f4c8e/docs/aceite.md#L124) | Reversão após tráfego | [42 · Uma versão nova já gravou um pedido](roteiro.md#cap-42) |
| [S08](https://github.com/caranguejo-mg/grade-onze/blob/f3c154eccfc90185f6447f68099c81029f7f4c8e/docs/aceite.md#L125) | Isolamento | [10 · Uma tarefa muda de loja](roteiro.md#cap-10) |
| [S09](https://github.com/caranguejo-mg/grade-onze/blob/f3c154eccfc90185f6447f68099c81029f7f4c8e/docs/aceite.md#L126) | Kit de futebol | [28 · A goleira veste dois tamanhos](roteiro.md#cap-28) |
| [S10](https://github.com/caranguejo-mg/grade-onze/blob/f3c154eccfc90185f6447f68099c81029f7f4c8e/docs/aceite.md#L127) | Concorrência | [26 · Duas atletas querem a 10](roteiro.md#cap-26) |
| [S11](https://github.com/caranguejo-mg/grade-onze/blob/f3c154eccfc90185f6447f68099c81029f7f4c8e/docs/aceite.md#L128) | Venda direta | [46 · Dois recibos e uma semana de campeonato](roteiro.md#cap-46) |
| [S12](https://github.com/caranguejo-mg/grade-onze/blob/f3c154eccfc90185f6447f68099c81029f7f4c8e/docs/aceite.md#L129) | Dinheiro | [22 · O dinheiro chegou tarde](roteiro.md#cap-22) |
| [S13](https://github.com/caranguejo-mg/grade-onze/blob/f3c154eccfc90185f6447f68099c81029f7f4c8e/docs/aceite.md#L130) | Cancelamento e abatimento | [30 · Uma camisa a menos](roteiro.md#cap-30) |
| [S14](https://github.com/caranguejo-mg/grade-onze/blob/f3c154eccfc90185f6447f68099c81029f7f4c8e/docs/aceite.md#L131) | Mudança de arte | [35 · Trocaram o patrocinador](roteiro.md#cap-35) |
| [S15](https://github.com/caranguejo-mg/grade-onze/blob/f3c154eccfc90185f6447f68099c81029f7f4c8e/docs/aceite.md#L132) | Entrega parcial | [36 · Onze kits completos](roteiro.md#cap-36) |
| [S16](https://github.com/caranguejo-mg/grade-onze/blob/f3c154eccfc90185f6447f68099c81029f7f4c8e/docs/aceite.md#L133) | Recuperação | [43 · Quanto do passado recuperar](roteiro.md#cap-43) |
| [S17](https://github.com/caranguejo-mg/grade-onze/blob/f3c154eccfc90185f6447f68099c81029f7f4c8e/docs/aceite.md#L134) | Perda da instalação | [44 · O banco esqueceu um corte](roteiro.md#cap-44) |

## Registros de decisões arquiteturais

Há 48 títulos de ADR no arquivo consultado, com numeração descontínua até 051. Preservar os identificadores do projeto. Cada escolha terá o problema que a motivou, o custo assumido, o teste que a protege e uma circunstância para reconsiderá-la. Vários registros podem servir à mesma aula.

| Referência no projeto | Decisão ou caso | Capítulo principal |
| --- | --- | --- |
| [ADR 002](https://github.com/caranguejo-mg/grade-onze/blob/f3c154eccfc90185f6447f68099c81029f7f4c8e/docs/decisoes.md#L3) | Monólito modular | [01 · Quem ficou sem camisa?](roteiro.md#cap-01) |
| [ADR 003](https://github.com/caranguejo-mg/grade-onze/blob/f3c154eccfc90185f6447f68099c81029f7f4c8e/docs/decisoes.md#L27) | Isolamento no PostgreSQL | [05 · O banco também conhece a loja](roteiro.md#cap-05) |
| [ADR 006](https://github.com/caranguejo-mg/grade-onze/blob/f3c154eccfc90185f6447f68099c81029f7f4c8e/docs/decisoes.md#L37) | Renderização por loja | [07 · Da API ao primeiro HTML](roteiro.md#cap-07) |
| [ADR 007](https://github.com/caranguejo-mg/grade-onze/blob/f3c154eccfc90185f6447f68099c81029f7f4c8e/docs/decisoes.md#L43) | OpenAPI e cliente de consulta | [06 · O contrato que atravessa a rede](roteiro.md#cap-06) |
| [ADR 008](https://github.com/caranguejo-mg/grade-onze/blob/f3c154eccfc90185f6447f68099c81029f7f4c8e/docs/decisoes.md#L7) | Docker para toda a equipe | [02 · Uma pasta vazia e um nome na vitrine](roteiro.md#cap-02) |
| [ADR 009](https://github.com/caranguejo-mg/grade-onze/blob/f3c154eccfc90185f6447f68099c81029f7f4c8e/docs/decisoes.md#L11) | Primeira entrega por PR | [09 · O primeiro PR e a primeira imagem](roteiro.md#cap-09) |
| [ADR 010](https://github.com/caranguejo-mg/grade-onze/blob/f3c154eccfc90185f6447f68099c81029f7f4c8e/docs/decisoes.md#L49) | Identidade das imagens e ensaio | [09 · O primeiro PR e a primeira imagem](roteiro.md#cap-09) |
| [ADR 011](https://github.com/caranguejo-mg/grade-onze/blob/f3c154eccfc90185f6447f68099c81029f7f4c8e/docs/decisoes.md#L15) | Camadas dentro do contexto | [04 · Quem manda na transação?](roteiro.md#cap-04) |
| [ADR 012](https://github.com/caranguejo-mg/grade-onze/blob/f3c154eccfc90185f6447f68099c81029f7f4c8e/docs/decisoes.md#L19) | Funcionalidades no frontend | [07 · Da API ao primeiro HTML](roteiro.md#cap-07) |
| [ADR 013](https://github.com/caranguejo-mg/grade-onze/blob/f3c154eccfc90185f6447f68099c81029f7f4c8e/docs/decisoes.md#L23) | A mesma identidade nas três áreas | [08 · O rascunho que sobrevive ao conflito](roteiro.md#cap-08) |
| [ADR 014](https://github.com/caranguejo-mg/grade-onze/blob/f3c154eccfc90185f6447f68099c81029f7f4c8e/docs/decisoes.md#L55) | Autorização das tarefas por loja | [10 · Uma tarefa muda de loja](roteiro.md#cap-10) |
| [ADR 015](https://github.com/caranguejo-mg/grade-onze/blob/f3c154eccfc90185f6447f68099c81029f7f4c8e/docs/decisoes.md#L31) | Primeiro ensaio de recuperação | [05 · O banco também conhece a loja](roteiro.md#cap-05) |
| [ADR 016](https://github.com/caranguejo-mg/grade-onze/blob/f3c154eccfc90185f6447f68099c81029f7f4c8e/docs/decisoes.md#L67) | Suspensão comercial e incidente de segurança | [10 · Uma tarefa muda de loja](roteiro.md#cap-10) |
| [ADR 017](https://github.com/caranguejo-mg/grade-onze/blob/f3c154eccfc90185f6447f68099c81029f7f4c8e/docs/decisoes.md#L73) | Sessão e revisão do vínculo | [10 · Uma tarefa muda de loja](roteiro.md#cap-10) |
| [ADR 018](https://github.com/caranguejo-mg/grade-onze/blob/f3c154eccfc90185f6447f68099c81029f7f4c8e/docs/decisoes.md#L79) | Solicitação e ativação de loja | [11 · A confecção bate à porta](roteiro.md#cap-11) |
| [ADR 019](https://github.com/caranguejo-mg/grade-onze/blob/f3c154eccfc90185f6447f68099c81029f7f4c8e/docs/decisoes.md#L85) | Confirmação de contato | [11 · A confecção bate à porta](roteiro.md#cap-11) |
| [ADR 020](https://github.com/caranguejo-mg/grade-onze/blob/f3c154eccfc90185f6447f68099c81029f7f4c8e/docs/decisoes.md#L93) | Ativação e primeiro vínculo | [11 · A confecção bate à porta](roteiro.md#cap-11) |
| [ADR 021](https://github.com/caranguejo-mg/grade-onze/blob/f3c154eccfc90185f6447f68099c81029f7f4c8e/docs/decisoes.md#L101) | Cota de execução e documentação | [09 · O primeiro PR e a primeira imagem](roteiro.md#cap-09) |
| [ADR 022](https://github.com/caranguejo-mg/grade-onze/blob/f3c154eccfc90185f6447f68099c81029f7f4c8e/docs/decisoes.md#L107) | Emissão e revogação do primeiro convite | [13 · O primeiro acesso da titular](roteiro.md#cap-13) |
| [ADR 023](https://github.com/caranguejo-mg/grade-onze/blob/f3c154eccfc90185f6447f68099c81029f7f4c8e/docs/decisoes.md#L115) | Primeiro acesso da titular | [13 · O primeiro acesso da titular](roteiro.md#cap-13) |
| [ADR 024](https://github.com/caranguejo-mg/grade-onze/blob/f3c154eccfc90185f6447f68099c81029f7f4c8e/docs/decisoes.md#L123) | Convites de equipe para consulta | [13 · O primeiro acesso da titular](roteiro.md#cap-13) |
| [ADR 025](https://github.com/caranguejo-mg/grade-onze/blob/f3c154eccfc90185f6447f68099c81029f7f4c8e/docs/decisoes.md#L131) | Papéis e transferência da loja | [13 · O primeiro acesso da titular](roteiro.md#cap-13) |
| [ADR 026](https://github.com/caranguejo-mg/grade-onze/blob/f3c154eccfc90185f6447f68099c81029f7f4c8e/docs/decisoes.md#L139) | Recuperação de acesso | [13 · O primeiro acesso da titular](roteiro.md#cap-13) |
| [ADR 027](https://github.com/caranguejo-mg/grade-onze/blob/f3c154eccfc90185f6447f68099c81029f7f4c8e/docs/decisoes.md#L149) | Paralelismo e medição da CI | [09 · O primeiro PR e a primeira imagem](roteiro.md#cap-09) |
| [ADR 028](https://github.com/caranguejo-mg/grade-onze/blob/f3c154eccfc90185f6447f68099c81029f7f4c8e/docs/decisoes.md#L157) | Prova da titular para consultar a equipe | [14 · Duas lojas com o mesmo nome](roteiro.md#cap-14) |
| [ADR 029](https://github.com/caranguejo-mg/grade-onze/blob/f3c154eccfc90185f6447f68099c81029f7f4c8e/docs/decisoes.md#L167) | Uma confirmação por decisão da equipe | [14 · Duas lojas com o mesmo nome](roteiro.md#cap-14) |
| [ADR 030](https://github.com/caranguejo-mg/grade-onze/blob/f3c154eccfc90185f6447f68099c81029f7f4c8e/docs/decisoes.md#L179) | Moderação por loja e por decisão | [14 · Duas lojas com o mesmo nome](roteiro.md#cap-14) |
| [ADR 031](https://github.com/caranguejo-mg/grade-onze/blob/f3c154eccfc90185f6447f68099c81029f7f4c8e/docs/decisoes.md#L189) | Compra de teste por loja e pessoa | [15 · A mesma camisa em dois recibos](roteiro.md#cap-15) |
| [ADR 032](https://github.com/caranguejo-mg/grade-onze/blob/f3c154eccfc90185f6447f68099c81029f7f4c8e/docs/decisoes.md#L201) | Rascunho e publicação por loja | [16 · Publicar uma camisa](roteiro.md#cap-16) |
| [ADR 033](https://github.com/caranguejo-mg/grade-onze/blob/f3c154eccfc90185f6447f68099c81029f7f4c8e/docs/decisoes.md#L213) | Identidade da camisa e grade de tamanhos | [16 · Publicar uma camisa](roteiro.md#cap-16) |
| [ADR 034](https://github.com/caranguejo-mg/grade-onze/blob/f3c154eccfc90185f6447f68099c81029f7f4c8e/docs/decisoes.md#L223) | Agrupamento de PRs por etapa | [01 · Quem ficou sem camisa?](roteiro.md#cap-01) |
| [ADR 035](https://github.com/caranguejo-mg/grade-onze/blob/f3c154eccfc90185f6447f68099c81029f7f4c8e/docs/decisoes.md#L235) | Retenção de uma oferta | [16 · Publicar uma camisa](roteiro.md#cap-16) |
| [ADR 036](https://github.com/caranguejo-mg/grade-onze/blob/f3c154eccfc90185f6447f68099c81029f7f4c8e/docs/decisoes.md#L245) | Confirmação da venda direta | [19 · O preço que a torcida aceitou](roteiro.md#cap-19) |
| [ADR 037](https://github.com/caranguejo-mg/grade-onze/blob/f3c154eccfc90185f6447f68099c81029f7f4c8e/docs/decisoes.md#L255) | Reserva, recebimento e ajuste | [20 · A última M](roteiro.md#cap-20) |
| [ADR 038](https://github.com/caranguejo-mg/grade-onze/blob/f3c154eccfc90185f6447f68099c81029f7f4c8e/docs/decisoes.md#L263) | Atribuição por inscrição | [26 · Duas atletas querem a 10](roteiro.md#cap-26) |
| [ADR 039](https://github.com/caranguejo-mg/grade-onze/blob/f3c154eccfc90185f6447f68099c81029f7f4c8e/docs/decisoes.md#L271) | Mínimo e saldo na entrega conjunta | [30 · Uma camisa a menos](roteiro.md#cap-30) |
| [ADR 040](https://github.com/caranguejo-mg/grade-onze/blob/f3c154eccfc90185f6447f68099c81029f7f4c8e/docs/decisoes.md#L280) | O aceite pertence à prova e à grade | [31 · O que foi aprovado?](roteiro.md#cap-31) |
| [ADR 041](https://github.com/caranguejo-mg/grade-onze/blob/f3c154eccfc90185f6447f68099c81029f7f4c8e/docs/decisoes.md#L288) | Reserva, emissão e decisão física | [33 · A bancada das nove](roteiro.md#cap-33) |
| [ADR 042](https://github.com/caranguejo-mg/grade-onze/blob/f3c154eccfc90185f6447f68099c81029f7f4c8e/docs/decisoes.md#L296) | Autorização de atendimento por ocorrência | [38 · Atendimento com a loja suspensa](roteiro.md#cap-38) |
| [ADR 043](https://github.com/caranguejo-mg/grade-onze/blob/f3c154eccfc90185f6447f68099c81029f7f4c8e/docs/decisoes.md#L306) | Separar entrega da peça, estorno e repasse | [39 · O que a loja pode receber](roteiro.md#cap-39) |
| [ADR 044](https://github.com/caranguejo-mg/grade-onze/blob/f3c154eccfc90185f6447f68099c81029f7f4c8e/docs/decisoes.md#L314) | Recuperação por jornada | [43 · Quanto do passado recuperar](roteiro.md#cap-43) |
| [ADR 045](https://github.com/caranguejo-mg/grade-onze/blob/f3c154eccfc90185f6447f68099c81029f7f4c8e/docs/decisoes.md#L322) | Medidas de operação sem informação de cliente | [41 · A vitrine demorou. Onde?](roteiro.md#cap-41) |
| [ADR 046](https://github.com/caranguejo-mg/grade-onze/blob/f3c154eccfc90185f6447f68099c81029f7f4c8e/docs/decisoes.md#L330) | Participação explícita no simulador de carga | [41 · A vitrine demorou. Onde?](roteiro.md#cap-41) |
| [ADR 047](https://github.com/caranguejo-mg/grade-onze/blob/f3c154eccfc90185f6447f68099c81029f7f4c8e/docs/decisoes.md#L338) | Coleções públicas entre lojas | [45 · Das coleções ao fechamento das cinco integrações](roteiro.md#cap-45) |
| [ADR 048](https://github.com/caranguejo-mg/grade-onze/blob/f3c154eccfc90185f6447f68099c81029f7f4c8e/docs/decisoes.md#L348) | Dia de confirmação da devolução | [45 · Das coleções ao fechamento das cinco integrações](roteiro.md#cap-45) |
| [ADR 049](https://github.com/caranguejo-mg/grade-onze/blob/f3c154eccfc90185f6447f68099c81029f7f4c8e/docs/decisoes.md#L358) | Relatório conferido antes da exportação | [40 · O relatório e a consulta que o sustenta](roteiro.md#cap-40) |
| [ADR 050](https://github.com/caranguejo-mg/grade-onze/blob/f3c154eccfc90185f6447f68099c81029f7f4c8e/docs/decisoes.md#L366) | Autorização para compor a média da loja | [45 · Das coleções ao fechamento das cinco integrações](roteiro.md#cap-45) |
| [ADR 051](https://github.com/caranguejo-mg/grade-onze/blob/f3c154eccfc90185f6447f68099c81029f7f4c8e/docs/decisoes.md#L374) | Autoria de uma revisão de uniforme | [32 · Quem pode aprovar o uniforme?](roteiro.md#cap-32) |

## Onde o livro precisa ir além do aceite do produto

| Prova editorial futura | O que guardar | O que obriga a rever a aula |
| --- | --- | --- |
| Montagem cumulativa de 01 a 48 | Estado inicial e final de cada aula, caminhos, bytes, modos, versão, comandos, resultado e diferenças explicadas | A aula só funciona porque a solução estava no disco |
| Revisão da linguagem | Primeira aparição do termo, exemplo, comparação e previsão posterior | A leitora acerta copiando sem conseguir prever uma variação |
| Defeito deliberado | Caso válido de controle, asserção exata no caso defeituoso e repetição depois do reparo | O teste passa com o defeito ou reprova por falta de dependência |
| Referência integral | Lista de arquivos de `f3c154e`, responsável pela aula, gerador ou tratamento explícito de cada diferença | Um arquivo indispensável depende de um clone pronto ou o resultado diverge sem explicação |
| Reconstrução independente | Tentativas preservadas, causas de bloqueio, ajustes e nova confirmação nas duas rodadas | O estudante precisa de material que só a autoria possui |
| Decisão editorial | Notas sobre legibilidade, navegação, acesso, licenças, atualização, ensaios e limitações | Um resultado técnico aparece como validação de uso por pessoas |

[Voltar ao roteiro](roteiro.md)
