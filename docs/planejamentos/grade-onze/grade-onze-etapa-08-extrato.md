# Quanto tempo leva para conferir o extrato?

23/12/2026 · [Observação anterior](grade-onze-etapa-08-desempenho.md) · [Grade Onze](https://github.com/caranguejo-mg/grade-onze/tree/9ff512a842744a0bcca88b24c60aeb8f6cf5d7b8) · [Simulação da etapa 08](grade-onze-etapa-08-simulacao.md)

**O indicador passou a acompanhar outro momento da tela.** Nas 12 visitas móveis à imagem atual, o maior elemento registrado ao fim do carregamento foi o subtítulo H2. Nas 24 visitas móveis à imagem anterior e ao controle, foi o título H1. A 1440 px, as 12 visitas à imagem atual registraram o H1 duas vezes, com a segunda área maior. Retirar a fonte alternativa só no laboratório voltou a antecipar o indicador.

**Ainda há variação na chegada dos dados.** A 390 px com rede limitada, o p75 do LCP da imagem atual foi de 1.744 ms, contra 364 ms na anterior. Na comparação por rodada, a diferença mediana do LCP foi de 930 ms e a da lista pronta foi de 66,6 ms. A lista teve p75 de 1.736 ms, contra 1.421 ms na anterior. Em rede local, a lista ficou disponível mais cedo na imagem atual nas duas larguras pela mediana das diferenças.

A mudança do LCP sozinha superestima a diferença percebida na chegada da lista. A amostra não permite afirmar que todo o aumento veio da tipografia nem descartar variação real. Mantive a correção do preço e da busca. O maior p75 do LCP atual ficou abaixo da referência de 2,5 s e o CLS abaixo de 0,1. Monitorar o tempo de chegada da lista em ambiente autorizado antes de concluir sobre uso real.

## O que o navegador mediu

Na primeira comparação do extrato, o p75 do LCP subiu de 68 para 216 ms a 390 px e de 60 para 228 ms a 1440 px. O LCP marca quando o navegador exibiu o maior conteúdo visível. O título inicial e o saldo que aparece depois da consulta podem disputar essa posição. Para conferir a experiência de quem usa o relatório, registrei também quando as cem linhas estavam no documento e quanto demorou para abrir os detalhes da 98ª.

| Grupo | Site | Estilo |
| --- | --- | --- |
| Anterior | [#34](https://github.com/caranguejo-mg/grade-onze/pull/34), `0f8ceb1` | Original da revisão |
| Atual | [#35](https://github.com/caranguejo-mg/grade-onze/pull/35), `9ff512a` | Original da revisão |
| Controle | Mesma imagem do #35 | Apenas na resposta CSS de laboratório, retirei `Barlow Fallback` da lista de fontes de título e preservei o comprimento em bytes |

Cada linha representa seis navegações independentes. Usei o percentil 75 por posto mais próximo, a quinta observação das seis em ordem crescente. Os tempos estão em milissegundos. O CLS é uma pontuação sem unidade. A última coluna mostra a frequência da etiqueta registrada no último evento de LCP de cada visita.

| Tela em px | Rede | Grupo | Primeira pintura | LCP | 100 linhas no documento | Lista após 2 quadros | Detalhe | CLS | Elemento do LCP |
| ---: | --- | --- | ---: | ---: | ---: | ---: | ---: | ---: | --- |
| 390 | local | anterior | 156 | 156 | 1039 | 1181 | 44 | 0,00000 | H1 × 6 |
| 390 | local | atual | 160 | 856 | 708 | 840 | 45 | 0,00000 | H2 × 6 |
| 390 | local | controle | 136 | 136 | 860 | 909 | 50 | 0,00000 | H1 × 6 |
| 390 | limitada | anterior | 364 | 364 | 1316 | 1421 | 97 | 0,02242 | H1 × 6 |
| 390 | limitada | atual | 452 | 1744 | 1566 | 1736 | 91 | 0,02242 | H2 × 6 |
| 390 | limitada | controle | 324 | 324 | 1240 | 1315 | 72 | 0,02242 | H1 × 6 |
| 1440 | local | anterior | 148 | 148 | 663 | 726 | 49 | 0,02098 | H1 × 6 |
| 1440 | local | atual | 176 | 480 | 627 | 694 | 107 | 0,00732 | H1 × 6 |
| 1440 | local | controle | 68 | 68 | 304 | 347 | 46 | 0,02098 | H1 × 6 |
| 1440 | limitada | anterior | 332 | 332 | 1282 | 1362 | 63 | 0,01942 | H1 × 6 |
| 1440 | limitada | atual | 332 | 1088 | 1183 | 1239 | 67 | 0,00718 | H1 × 6 |
| 1440 | limitada | controle | 320 | 320 | 1355 | 1466 | 58 | 0,01942 | H1 × 6 |

### Diferenças dentro de cada rodada

Mediana das seis diferenças entre a imagem atual e cada referência na mesma rodada. Valores positivos indicam tempo maior na imagem atual. Essa medida usa pares e pode diferir da subtração dos percentis da primeira tabela.

| Tela em px | Rede | LCP vs. anterior | Lista vs. anterior | Detalhe vs. anterior | LCP vs. controle | Lista vs. controle | Detalhe vs. controle |
| ---: | --- | ---: | ---: | ---: | ---: | ---: | ---: |
| 390 | local | +264,0 | -58,1 | +3,4 | +344,0 | -23,3 | +3,7 |
| 390 | limitada | +930,0 | +66,6 | -7,6 | +958,0 | +133,3 | +10,2 |
| 1440 | local | +158,0 | -23,6 | +7,7 | +212,0 | +50,4 | +4,9 |
| 1440 | limitada | +634,0 | +18,4 | +0,7 | +634,0 | -6,8 | +4,2 |

## Como repetir e interpretar

1. Em uma rede interna do Docker, use as imagens web indicadas a seguir com a mesma API de teste. O navegador foi Chromium em Playwright, em português do Brasil, com telas de 390 × 850 px com toque e 1440 × 1080 px com mouse, ambas com fator de escala 1. Abri um contexto novo por visita. As seis ordens possíveis dos três grupos foram distribuídas pelas rodadas.
2. Sirva `/repasses` na Aurora. Construa o extrato com o [modelo financeiro](https://github.com/caranguejo-mg/grade-onze/blob/9ff512a842744a0bcca88b24c60aeb8f6cf5d7b8/web/e2e/settlements-view.mjs). Intercepte as leituras de sessão e extrato para fornecer uma editora e cem vendas diretas de R$ 100,00 com repasse confirmado. A soma é de R$ 10.000,00 com R$ 500,00 de comissão e R$ 9.500,00 repassados. Não grave operações.
3. Use rede local e, separadamente, a emulação de 80 ms de latência, 10 Mbit/s para baixar e 2 Mbit/s para enviar. As respostas privadas são fornecidas pelo teste. A medição não representa a latência de um banco ou provedor em produção.
4. Observe `first-contentful-paint`, `largest-contentful-paint` e `layout-shift`. Para o CLS descarte entradas com interação recente e use a maior janela de até cinco segundos com intervalos inferiores a um segundo. Observe a inserção das cem linhas e os dois quadros de animação seguintes como aproximação da apresentação da lista.
5. Espere as fontes e mais 500 ms. Traga a 98ª linha à vista e abra a composição do saldo. Meça do evento de clique à presença do título dos detalhes e aos dois quadros seguintes. Essa medida inclui o custo do controlador de testes e não é o INP de campo.

As primeiras 12 visitas serviram para conferir o instrumento durante a preparação simultânea dos ambientes. A tabela usa uma nova série de 72 visitas. O JS registrou 631.705 bytes em cada uma. A máquina é compartilhada, o número de repetições é pequeno e as telas são emuladas. Não há amostra de clientes reais.

| Imagem web | Digest |
| --- | --- |
| #34 | `sha256:1dd0b2e3368cafbd984185f88782dd36ee6ba959e626b8df93e35be9e9a7d142` |
| #35 | `sha256:0ef71c8e6b44eb9167231cd691e8863911d1ed0bc4be4b9590e38ef039f1705b` |
