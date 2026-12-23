# (2/34) Sonda · revisão técnica e reconstrução independente

A revisão local de *Redes de computadores e HTTP para quem desenvolve APIs* partiu de `70b65f3` do acervo. Abrange o [projeto](../../books/csharp/sonda/project/README.md) e os 15 capítulos da [edição em português](../../books/csharp/sonda/pt-br/Sumário.md). Os ensaios usam dados fictícios. Os identificadores das turmas são prefixos de SHA-256 das páginas Markdown concatenadas em ordem de nome.

## Projeto

Três agentes revisaram o comportamento, as provas e o uso da bancada. Após as correções, outros três examinaram a candidata. Os revisores da segunda fase voltaram a conferir os pontos que haviam assinalado. A coordenação executou os testes em cópias descartáveis.

| Achado | Contraprova e mudança |
| --- | --- |
| Estado do PUT | Em duas cópias instrumentadas, pausei o PUT depois de ele encontrar uma chave já ocupada. Fiz o DELETE retornar 204 e liberei o PUT. A versão anterior devolveu 204 apesar de recriar o item. A nova tenta a inclusão de novo quando a substituição perde a disputa. Ela devolveu 201 e o GET encontrou a escolha pedida. |
| Métodos e cabeçalhos | A prova de métodos exige agora sete recusas, inclusive para POST e PUT com o livro 43, verificando aviso e saldo após cada uma. Alterei separadamente a resposta do cliente para `application/problem+jsonp` e `Allow: TARGET`. A prova anterior aprovou ambas. A nova recusou cada alteração e passou com as respostas reais. |
| Cache | Omissa só na versão revista, a etiqueta ainda passava na comparação de desigualdade. O teste novo falhou justamente ao exigir sua presença. Após restaurar o servidor, passou a conferir também os títulos, a política, o campo de variação e o 304 com a nova etiqueta. |
| Diagnóstico | IPs ausentes, genéricos e de loopback deixam de satisfazer o cenário de duas pontas. A negociação exige identificadores preenchidos e protocolo coerente. A leitura da ficha confere o tipo e o JSON após parar o relógio. A coordenação simulou uma segunda visita com quatro alterações isoladas no identificador, no IP, no status e na quantidade de bytes. A prova antiga aceitou as quatro. A nova recusou todas e preservou o caso correto. |
| Plantão | A confirmação requer o JSON da mesma resposta que o navegador recebeu e o título visível. Uma ficha ausente, um ID 43, outro título ou um tipo com sufixo indevido falham mesmo quando o texto parece correto. |
| Ambiente | O atalho preserva os identificadores exportados. Um substituto de Docker confirmou que `0:0` deixava de ser sobrescrito. A orientação para Docker rootless depende do mapeamento observado. Não testamos uma instalação rootless real. Os comandos curl internos evitam proxies. A prova local com proxy inválido alcançou o servidor pela exceção explícita. |

## Montagem independente

Cada agente recebeu as 16 páginas, incluindo o sumário, em pasta própria. A separação foi por instruções em um computador compartilhado. Os estudantes puderam automatizar a transcrição. Não receberam o projeto, auxiliares editoriais ou soluções de colegas. A coordenação preservou os relatos e comparou os arquivos após encerrar cada turma. A reconstrução por agentes não substitui uma leitura-piloto humana.

| Agente | Edição | Evidência individual e primeira dificuldade |
| --- | --- | --- |
| sonda_a1 | `440eab10f64c` | Montou até a aula 15. Compilou na 5 e no fim. Verificou a saudação trocada e o corte de corpo. A instrução sobre a primeira exclusão admitia duas leituras na aula 8. |
| sonda_a2 | `440eab10f64c` | Compilou o resultado final, verificou os scripts e obteve as saídas 0, 14 e 0 no TCP. Notou a ambiguidade da aula 8, os dois sentidos do 409 e o exercício que pedia o relatório antes de implementar o comando. |
| sonda_a3 | `440eab10f64c` | Compilou nas aulas 5 e 15. Confirmou o eco, a saudação e o corte. Voltou à exclusão da aula 8, contou oito GETs na 12 e localizou a amostra do ícone na 15. |
| sonda_b1 | `c23762095200` | 31 compilações e 18 execuções isoladas nas 15 etapas. O emissor diferente levou ao retorno 14 e voltou a zero após a restauração. Sugeriu lembrar a retomada da Feira caso a sessão tenha sido encerrada. |
| sonda_b2 | `c23762095200` | Compilou as duas aplicações e confirmou os dez resultados previstos, inclusive a troca de byte e a recuperação. A comparação de endereços no plantão podia esconder uma diferença de porta. |
| sonda_b3 | `c23762095200` | Compilou nas aulas 5 e 15. Confirmou os retornos 0, 14 e 0 para a saudação e 23, 1 e 23 para o corte. A execução exigiu permissão para usar Docker. Não houve lacuna no texto. |

Os seis estudantes automatizaram a transcrição dos arquivos e aplicaram 34 substituições inequívocas. Nenhum teve de inventar código. Cada tentativa produziu os 39 arquivos ensinados, idênticos em bytes e permissões de execução aos da referência. Os arquivos de controle editorial, diagrama, licença e README ficam fora dessa contagem. As compilações geraram os binários no ensaio. A coordenação repetiu nas seis cópias congeladas a verificação dos roteiros e a compilação da Sonda com avisos como erros. No SDK 10.0.405 em Docker sem rede externa, `eco curto` retornou 1 e informou linhas incompletas. `eco tcp` voltou a zero com o eco íntegro de “Ação” e “42”.

Na aula 8, identificamos a primeira exclusão do item criado por PUT. A aula 12 separa os oito pedidos dos sete que imprimem identificadores e distingue o 409 de controle da exceção por serialização indevida. Na 14, a experiência com o identificador passou para depois do primeiro `probe` saudável. Na 15, a referência ao ícone aponta para a amostra `ruido`. As correções entre as turmas preservaram os blocos de montagem.

## Como verificar

Na raiz do acervo, com Docker e a bancada do leitor disponíveis, execute a reconstrução e a conferência local da edição.

```bash
bash .github/validar-livro.sh sonda
TUCANUVEM_LIVROS='["csharp/sonda"]' node .github/selecionados.mjs
```

Nesta revisão, a coordenação executou o serviço `livro` de `compose.editorial.yaml` pelo laboratório do leitor, usando uma sub-rede livre. A montagem das 15 etapas passou. Os ensaios incluíram duas pontas em contêineres separados, cache DNS positivo e negativo, TCP e UDP, TLS, corpo cortado após 200, escrita, negociação, proxy, cache, HTTP/2, CORS no Chromium, relatórios e três incidentes do plantão. O teste detectou o parágrafo oculto e confirmou o título após restaurá-lo.

Dentro da imagem de desenvolvimento, com `feira` resolvida para o loopback, `python3 scripts/exercicios.py` confirmou os nove desvios das aulas 6 a 14 e as nove recuperações. A prova de Caddy usou a receita e o roteiro de `scripts/http3.sh` em uma imagem temporária, sem rede externa na execução. O cliente recebeu HTTP/1.1 200 e a origem registrou HTTP/3.0 para o mesmo pedido.

No exercício reposicionado da aula 14, a coordenação trocou apenas a leitura de `connectionId` por `null`. O relatório mostrou duas vezes `Conexão ? indisponível` com 200. Ao restaurar o campo, exibiu `Conexão 0 nova` e depois `Conexão 0 reutilizada`. O número pode variar. O que importa é a repetição do identificador conhecido.

## Decisão

Edição local `b544b67274e6`. Na última releitura, B1, B2 e B3 confirmaram a orientação de retomada com `./m up` e a distinção entre caminho e origem. Os blocos de código permaneceram iguais aos de B. A coordenação repetiu a comparação com as seis montagens. Nenhum achado relevante ficou em aberto no percurso avaliado. As integrações foram centralizadas na bancada, sem publicar ou testar o ambiente de produção.
