# Grade Onze · desempenho e estabilidade da interface

23 de dezembro de 2026 · [Verificação do PR #35](https://github.com/caranguejo-mg/grade-onze/pull/35#issuecomment-7983427000) · [Critérios da v020](versoes/v020.md) · [Aceite técnico](https://github.com/caranguejo-mg/grade-onze/blob/9ff512a842744a0bcca88b24c60aeb8f6cf5d7b8/docs/aceite.md) · [Ficha de decisão do produto](grade-onze-etapa-08-operacao-das-lojas.md#ficha-de-decisão-do-produto)

A vitrine mantinha o aspecto esperado nas capturas, mas o formulário se movia durante o carregamento. No desktop, o preço saía de baixo do nome da camisa para o canto direito e o formulário subia 21 px. A busca também subia 114 px. Agora a fonte provisória ocupa espaço semelhante ao título final e o preço ganha uma linha própria em ofertas estreitas.

[Experimentar a vitrine da Aurora](http://aurora.localhost:5173/) · [Comparar duas ofertas](http://central.localhost:5173/colecoes) · [Abrir o guia de medição](https://github.com/caranguejo-mg/grade-onze/blob/9ff512a842744a0bcca88b24c60aeb8f6cf5d7b8/docs/desempenho.md)

![Vitrine da Aurora com a foto à direita e o preço e o formulário de compra à esquerda](referencias/grade-onze/web/e2e/visual.spec.ts-snapshots/aurora-linux.png)

## Conferência de uso

Com Git e Docker no [clone local](referencias/grade-onze/README.md), `./dev up` inicia a demonstração. A compra usa o simulador. A central compara a mesma camisa a R$ 149,90 na Aurora e R$ 159,90 na Maré. `./dev ui-check` executa a [prova de fonte atrasada](https://github.com/caranguejo-mg/grade-onze/blob/9ff512a842744a0bcca88b24c60aeb8f6cf5d7b8/web/e2e/stability.spec.ts) junto com as demais verificações. As [referências para celular](referencias/grade-onze/web/e2e/visual.spec.ts-snapshots/colecoes-320-linux.png) mostram os dois cartões e a área de busca.

O parecer é de laboratório. Conferi os mesmos 39 identificadores de critérios, decisões e testes nas versões v017 a v020. Os 78 arquivos ligados pela matriz de aceite estão no Git. A matriz lista também os 17 cenários e distingue a revisão especializada que depende de equipe com escrita no repositório. O piloto com pessoas, medições em aparelhos reais e a aprovação final do produto continuam pendentes. Nenhuma instalação de produção, cobrança ou transferência real foi feita. A revisão anterior documenta a [operação por perfil e a decisão do produto](grade-onze-etapa-08-operacao-das-lojas.md) e a [primeira rodada de aceite](grade-onze-etapa-08-aceite.md) descreve a compra nas duas lojas. O plano não foi alterado nesta correção.

## Estabilidade da vitrine verificada

Codex, 23/12/2026. O squash [9ff512a](https://github.com/caranguejo-mg/grade-onze/commit/9ff512a842744a0bcca88b24c60aeb8f6cf5d7b8) preservou a árvore dos três commits de `0e9277144fa039d6993cd64a17105e36032dd241`. As nove verificações obrigatórias passaram. O repositório tinha um único mantenedor com escrita, sem pedido de revisão ou aprovação humana independente.

**Falha reproduzida.** A [comparação](https://github.com/caranguejo-mg/grade-onze/blob/9ff512a842744a0bcca88b24c60aeb8f6cf5d7b8/docs/desempenho.md) usou as imagens homologadas do #32 e do #34, depois a do #34 e a candidata. As 168 visitas cobriram seis tarefas em duas larguras. Três dos quatro casos de [fonte atrasada](https://github.com/caranguejo-mg/grade-onze/blob/9ff512a842744a0bcca88b24c60aeb8f6cf5d7b8/web/e2e/stability.spec.ts) falharam na imagem anterior. A candidata passou nos quatro. Conferimos também 38 combinações de largura e tela. A posição vertical dos controles permaneceu estável e a posição horizontal do preço mudou no máximo quatro pixels.

**Resultado e limite.** A 1440 px, o p75 de CLS caiu de 0,12295 para 0,00226 na vitrine e de 0,07918 para 0,0048 na busca. O volume inicial de JS e imagens permaneceu igual. No extrato de 100 pedidos, o p75 de LCP subiu de 60 para 228 ms no desktop e de 68 para 216 ms no perfil menor. O tempo até a abertura da composição do saldo permaneceu abaixo de 70 ms no p75. O perfil móvel simula uma tela de 390 px. O laboratório não mede o INP de campo nem substitui o uso por pessoas.

**Validação.** O ensaio local `./dev ui-check` passou em 115 cenários. O PR e o squash confirmaram, cada um, 348 testes da API com cobertura de 64% incluindo ramos, 86 testes do frontend, 22 de contrato, 183 integrações com PostgreSQL, duas provas de aceite, 79 casos funcionais e 36 visuais. Impeccable encontrou zero antipadrões e 35 avisos. As referências de captura permaneceram iguais.

| Execução | Duração | Soma dos executores | Quality | UI | E2E |
| --- | ---: | ---: | ---: | ---: | ---: |
| [PR](https://github.com/caranguejo-mg/grade-onze/actions/runs/51270447596) | 270 s | 982 s | 76 s | 175 s | 250 s |
| [Main](https://github.com/caranguejo-mg/grade-onze/actions/runs/51271310110) | 346 s | 1143 s | 108 s | 172 s | 211 s |

O par somou 616 s de duração e 2.125 s de execução agregada. Sem nova tentativa no GitHub. A [verificação do conjunto](https://github.com/caranguejo-mg/grade-onze/actions/runs/51271310110/job/158379232232) confirmou OpenAPI 0.20.0, banco `0040_art_authors`, processos e atestações. A varredura da API manteve seis achados médios, dois baixos e um insignificante. São oito no Python e um na biblioteca SQLite. A web ficou sem achados. O [registro de risco](https://github.com/caranguejo-mg/grade-onze/blob/9ff512a842744a0bcca88b24c60aeb8f6cf5d7b8/docs/entrega.md#registro-de-risco-da-fundação) prevê revisão pelo mantenedor de plataforma até 5 de janeiro de 2027 ou antes de exposição, o que vier primeiro.

| Evidência | Valor |
| --- | --- |
| Manifesto | `10babc9bcbee443228f65ff63a74667dcfe58419682c34127903effcabf7ac00` |
| API, migração e trabalhador | `ghcr.io/caranguejo-mg/grade-onze-api@sha256:6e8b8c23372a4564ec95dcd940c59bd25682e0a68f477a11997a41a10aa0f197` |
| Web | `ghcr.io/caranguejo-mg/grade-onze-web@sha256:0ef71c8e6b44eb9167231cd691e8863911d1ed0bc4be4b9590e38ef039f1705b` |
| OpenAPI SHA-256 | `bb26bb2c7fe08dd3c6fb1ff5b5fdf447cc988e4da97337688e7106e07a32ecad` |
| SHA-256 da lista ordenada de arquivos públicos e somas, igual na candidata e na imagem assinada | `f79ebd8d1b11425d2ceae527232c0509939ce4e1be74d542fab5cf85881c0aeb` |

**Continuidade.** A recuperação da main confirmou a compra aos 22 s e terminou o reparo seletivo aos 26 s. T10 preservou o pedido e a reserva nas trocas A → B → A. A reversão T11 confirmou uma única captura de R$ 149,90 e nenhuma mensagem pendente. A versão incompatível ficou bloqueada e a correção passou em cópia separada. A instalação local preservou o volume, as ofertas da Aurora e da Maré e a restrição das áreas privadas. Conferimos também os nove arquivos visuais do roteiro de aceite.

Os dados e os processos financeiros foram simulados. A avaliação comercial e o aceite final ainda dependem de [piloto autorizado](https://github.com/caranguejo-mg/grade-onze/blob/9ff512a842744a0bcca88b24c60aeb8f6cf5d7b8/docs/piloto.md), conferência assistiva e física, condições operacionais e decisão humana. O [parecer anterior](https://github.com/caranguejo-mg/grade-onze/pull/34#issuecomment-7982449889) registra o restante do escopo.

## Leitura dos resultados

As funções privadas foram medidas com dados controlados em Playwright. A abertura do extrato usou 100 pedidos e a do atendimento, 60 eventos. O laboratório mediu o clique até a condição de tela seguida de dois quadros. O uso de CPU, a rede interna, a máquina que agenda a execução e a ordem de renderização afetam esses números. Para três visitas, o p75 é o maior valor. Para quatro é o terceiro em ordem crescente.

A tabela traz o valor de pico de CLS e o volume adicional após a ação na candidata, além do p75 do tempo de interação. No corte, os três tempos correspondem a abrir o filtro vazio, voltar às pendentes e abrir a conferência de ANA.

| Tela | Largura | Tempo (ms) | Maior CLS | JS adicional (bytes) | Imagens adicionais (bytes) |
| --- | ---: | ---: | ---: | ---: | ---: |
| Foto da Aurora | 390 | 108 | 0 | 21.943 | 4.085 |
| Busca em Coleções | 390 | 91 | 0 | 0 | 0 |
| Personalização | 390 | 63 | 0 | 0 | 4.085 |
| Fila de corte | 390 | 60 / 59 / 76 | 0 | 0 | 0 |
| Extrato da loja | 390 | 62 | 0 | 0 | 0 |
| Atendimento da central | 390 | 97 | 0 | 0 | 0 |
| Foto da Aurora | 1440 | 95 | 0,00226 | 21.943 | 4.085 |
| Busca em Coleções | 1440 | 63 | 0,0048 | 0 | 0 |
| Personalização | 1440 | 47 | 0,002 | 0 | 4.085 |
| Fila de corte | 1440 | 42 / 42 / 48 | 0,00695 | 0 | 0 |
| Extrato da loja | 1440 | 45 | 0,00732 | 0 | 0 |
| Atendimento da central | 1440 | 74 | 0,00023 | 0 | 0 |

Pontos separam milhares. Cada ponto central nas séries abaixo separa visitas. As barras separam as três ações do corte em uma mesma visita. A comparação A usa as imagens dos PRs #32 e #34, a última já com o ajuste do diálogo de compra. A comparação B usa a imagem do PR #34 e a candidata. Não há atribuição de resultado isolado ao PR #33 porque a entrega daquele squash foi bloqueada.

<details>
<summary>Rodada A · 72 visitas</summary>

| Tela | Largura | Imagem | LCP em ms | CLS | Interações em ms |
| --- | ---: | --- | --- | --- | --- |
| Foto da Aurora | 390 | #32 | 288 · 80 · 128 | 0 · 0 · 0 | 122 · 143 · 113 |
| Foto da Aurora | 390 | #34 | 108 · 72 · 184 | 0 · 0 · 0 | 124 · 109 · 146 |
| Busca | 390 | #32 | 68 · 104 · 84 | 0 · 0 · 0 | 73 · 63 · 97 |
| Busca | 390 | #34 | 64 · 68 · 120 | 0 · 0 · 0 | 90 · 78 · 79 |
| Personalização | 390 | #32 | 80 · 76 · 120 | 0 · 0 · 0 | 63 · 79 · 79 |
| Personalização | 390 | #34 | 68 · 72 · 116 | 0 · 0 · 0 | 77 · 62 · 63 |
| Corte | 390 | #32 | 104 · 68 · 76 | 0 · 0 · 0 | 47/48/61 · 57/46/64 · 59/47/64 |
| Corte | 390 | #34 | 72 · 88 · 64 | 0 · 0 · 0 | 61/47/75 · 64/46/64 · 46/60/79 |
| Extrato | 390 | #32 | 88 · 76 · 64 | 0 · 0 · 0 | 60 · 47 · 63 |
| Extrato | 390 | #34 | 252 · 72 · 160 | 0 · 0 · 0 | 57 · 58 · 62 |
| Central | 390 | #32 | 172 · 360 · 160 | 0 · 0 · 0 | 92 · 187 · 77 |
| Central | 390 | #34 | 144 · 168 · 124 | 0 · 0 · 0 | 75 · 124 · 97 |
| Foto da Aurora | 1440 | #32 | 124 · 168 · 140 | 0,12295 · 0,11788 · 0,12295 | 129 · 97 · 92 |
| Foto da Aurora | 1440 | #34 | 224 · 236 · 120 | 0,12295 · 0,12295 · 0 | 92 · 115 · 95 |
| Busca | 1440 | #32 | 84 · 164 · 76 | 0,07918 · 0,07872 · 0,07918 | 61 · 64 · 57 |
| Busca | 1440 | #34 | 68 · 160 · 68 | 0,07918 · 0,07918 · 0,07918 | 63 · 79 · 64 |
| Personalização | 1440 | #32 | 96 · 116 · 112 | 0,03977 · 0,03887 · 0,03977 | 45 · 46 · 48 |
| Personalização | 1440 | #34 | 108 · 112 · 112 | 0,04008 · 0,04008 · 0,04008 | 108 · 48 · 57 |
| Corte | 1440 | #32 | 68 · 56 · 60 | 0,01674 · 0,01674 · 0,01674 | 45/46/47 · 54/40/91 · 35/31/59 |
| Corte | 1440 | #34 | 56 · 64 · 68 | 0,01674 · 0,01674 · 0,01674 | 46/28/47 · 46/44/41 · 31/30/42 |
| Extrato | 1440 | #32 | 56 · 68 · 52 | 0,00396 · 0,02098 · 0,00396 | 43 · 45 · 44 |
| Extrato | 1440 | #34 | 48 · 76 · 48 | 0,02096 · 0,02098 · 0,02098 | 46 · 45 · 46 |
| Central | 1440 | #32 | 132 · 188 · 128 | 0,00023 · 0,00023 · 0,00023 | 63 · 80 · 59 |
| Central | 1440 | #34 | 108 · 196 · 112 | 0,00023 · 0,00023 · 0,00023 | 58 · 96 · 74 |

</details>

<details>
<summary>Rodada B · 96 visitas</summary>

| Tela | Largura | Imagem | LCP em ms | CLS | Interações em ms |
| --- | ---: | --- | --- | --- | --- |
| Foto da Aurora | 390 | #34 | 100 · 80 · 104 · 88 | 0 · 0 · 0 · 0 | 133 · 97 · 98 · 97 |
| Foto da Aurora | 390 | Candidata | 96 · 72 · 80 · 112 | 0 · 0 · 0 · 0 | 108 · 108 · 110 · 79 |
| Busca | 390 | #34 | 68 · 80 · 88 · 60 | 0 · 0 · 0 · 0 | 79 · 63 · 77 · 76 |
| Busca | 390 | Candidata | 96 · 64 · 64 · 64 | 0 · 0 · 0 · 0 | 91 · 76 · 80 · 94 |
| Personalização | 390 | #34 | 72 · 88 · 64 · 68 | 0 · 0 · 0 · 0 | 76 · 78 · 63 · 67 |
| Personalização | 390 | Candidata | 116 · 80 · 124 · 68 | 0 · 0 · 0 · 0 | 59 · 91 · 63 · 62 |
| Corte | 390 | #34 | 68 · 56 · 52 · 52 | 0 · 0 · 0 · 0 | 45/60/47 · 41/42/63 · 48/46/64 · 64/59/64 |
| Corte | 390 | Candidata | 84 · 104 · 52 · 52 | 0 · 0 · 0 · 0 | 57/60/95 · 60/59/59 · 63/58/64 · 47/46/76 |
| Extrato | 390 | #34 | 68 · 60 · 64 · 184 | 0 · 0 · 0 · 0 | 56 · 64 · 63 · 58 |
| Extrato | 390 | Candidata | 388 · 216 · 216 · 164 | 0 · 0 · 0 · 0 | 60 · 63 · 58 · 62 |
| Central | 390 | #34 | 188 · 128 · 120 · 180 | 0 · 0 · 0 · 0 | 79 · 90 · 82 · 81 |
| Central | 390 | Candidata | 156 · 148 · 120 · 120 | 0 · 0 · 0 · 0 | 92 · 79 · 97 · 120 |
| Foto da Aurora | 1440 | #34 | 140 · 132 · 124 · 128 | 0,12295 · 0,12295 · 0,12295 · 0,12295 | 94 · 110 · 82 · 93 |
| Foto da Aurora | 1440 | Candidata | 144 · 112 · 124 · 120 | 0,00226 · 0,00219 · 0,00219 · 0,00226 | 94 · 94 · 108 · 95 |
| Busca | 1440 | #34 | 68 · 168 · 64 · 80 | 0,07918 · 0,07918 · 0,07918 · 0,07918 | 74 · 114 · 58 · 59 |
| Busca | 1440 | Candidata | 76 · 108 · 72 · 72 | 0 · 0,0048 · 0,0048 · 0,0048 | 60 · 79 · 60 · 63 |
| Personalização | 1440 | #34 | 88 · 288 · 80 · 92 | 0,04008 · 0,04008 · 0,04008 · 0,04008 | 46 · 190 · 58 · 46 |
| Personalização | 1440 | Candidata | 84 · 244 · 92 · 108 | 0,002 · 0,002 · 0,002 · 0,002 | 47 · 91 · 47 · 46 |
| Corte | 1440 | #34 | 80 · 148 · 64 · 56 | 0,01674 · 0,01674 · 0,01674 · 0,01674 | 43/29/60 · 40/45/57 · 30/31/47 · 45/44/61 |
| Corte | 1440 | Candidata | 56 · 216 · 108 · 60 | 0,00695 · 0,00695 · 0,00695 · 0,00695 | 29/30/45 · 53/42/59 · 30/31/48 · 42/46/47 |
| Extrato | 1440 | #34 | 56 · 124 · 60 · 48 | 0,02098 · 0,01942 · 0,02098 · 0,02096 | 47 · 89 · 43 · 47 |
| Extrato | 1440 | Candidata | 196 · 256 · 196 · 228 | 0,00729 · 0,00732 · 0,00729 · 0,00718 | 45 · 45 · 43 · 44 |
| Central | 1440 | #34 | 112 · 196 · 108 · 140 | 0,00023 · 0,00023 · 0,00023 · 0,00023 | 57 · 63 · 76 · 63 |
| Central | 1440 | Candidata | 116 · 628 · 120 · 144 | 0,00023 · 0,00023 · 0,00023 · 0,00023 | 62 · 191 · 74 · 74 |

</details>

## Custo e espera

O par do PR #35 somou 616 s de duração e 2.125 s dos executores, uma variação de -6,1% na duração em relação à média histórica de 656 s por par dos PRs #13 a #16. O par aprovado do #34 somou 704 s. Os escopos são diferentes. Não é possível inferir a economia que a divisão em outros PRs teria produzido.

O GitHub registrou a mesma árvore `008780c42e78bc356166e33afdcdfcbc1ef54dea` no último commit do PR e no squash. A integração do PR não guardou artefatos no Actions. A main manteve os arquivos listados abaixo. A soma dos executores inclui trabalhos paralelos. O armazenamento do registro de imagens é separado e o custo faturado não foi medido.

| Artefato | Bytes | Retenção |
| --- | ---: | --- |
| `images-51271310110-1` | 124.739.081 | 1 dia |
| `release-9ff512a842744a0bcca88b24c60aeb8f6cf5d7b8-1` | 304.258 | 7 dias |

O extrato merece nova comparação em rede limitada e com massa autorizada. A referência de campo exige dados por dispositivo e área. Os ensaios não mediram o INP de usuários reais. O [roteiro de piloto](https://github.com/caranguejo-mg/grade-onze/blob/9ff512a842744a0bcca88b24c60aeb8f6cf5d7b8/docs/piloto.md) preserva a necessidade de autorização, participação voluntária, minimização de dados e avaliação assistiva e física. A [simulação de custos](https://github.com/caranguejo-mg/grade-onze/blob/9ff512a842744a0bcca88b24c60aeb8f6cf5d7b8/docs/custos.md) e a [operação](https://github.com/caranguejo-mg/grade-onze/blob/9ff512a842744a0bcca88b24c60aeb8f6cf5d7b8/docs/operacao.md) dependem de validação comercial separada.
