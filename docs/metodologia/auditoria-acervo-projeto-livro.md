# (26/34) Acervo · Busca e indexação com OpenSearch

Parti de `e5d7f05`. Primeiro revisei o [projeto de referência](../../books/csharp/acervo/project/README.md). Em seguida, conferi as 14 aulas e a montagem pelo [Sumário](../../books/csharp/acervo/pt-br/Sumário.md). O caso acompanha fotografias, um mapa e uma carta de acesso restrito.

## Projeto

Na primeira fase, três revisores independentes examinaram consultas e relevância, atualização das fichas e as provas do laboratório. Reproduzi os achados com o SDK .NET 10.0.405, PostgreSQL e OpenSearch em uma rede local isolada. Mantive o código das fichas e as versões externas ao verificar a repetição da carga.

| Alteração de ensaio | Antes | Depois |
| --- | --- | --- |
| Omitir `publico` de F-01 | A repetição e a comparação final aceitavam a foto que desaparecia da pesquisa | As duas recusaram a ficha. Restaram duas fichas públicas e uma foto |
| Omitir `tipo` de F-01 | A foto aparecia na consulta e sumia da contagem, embora a cópia fosse aprovada | As duas recusaram a ficha. Restaram três fichas públicas e uma foto |
| Calcular o recíproco com divisão inteira | A média 0,333 passava para as posições 0, 2 e 1 | A prova exige 0,500 para a referência e 1,000 para a candidata |

O construtor completava as propriedades ausentes com valores padrão. `MesmoConteudo` compara a árvore recebida com os campos que o programa deveria ter gravado. O diário também exige coerência entre o código da linha e o da ficha. Preservei o exercício de repetir uma gravação interrompida e a recusa de um título divergente na mesma versão.

Três novos revisores fizeram a segunda fase. Reproduzi os dois problemas de interpretação de consultas em cópias que modificam a resposta depois de recebê-la do motor. Na aula 12, tanto `timed_out` quanto um limite inferior do total viravam `false`. Com o ajuste a consulta normal continuou confirmando a cópia e as duas simulações foram inconclusivas. Na aula 7, o tempo esgotado produzia o código 42 reservado à exposição da contagem da carta. Agora interrompe a prova. O caso planejado exige as duas fotos e a contagem de uma carta. O revisor voltou aos controles após os ajustes.

A montagem exige a sequência completa até o capítulo escolhido e uma pasta vazia para o destino. Conferi as recusas por aula faltante, número fora da faixa e reutilização da pasta. O roteiro separa o nome de cada bancada da retomada no dia seguinte.

## Primeira reconstrução

Os três agentes A receberam apenas as páginas `5374ae430788`, sem pacote ou acesso à solução. Os três levantaram a mesma primeira dúvida. Ao comparar “Praça” com “praca”, também mudava a inicial. O novo controle reduz ambas a minúsculas antes de variar a cedilha. Especifiquei onde trocar o literal para buscar “aca”.

- A1 localizou o exercício que interrompia a página antes da impressão dos resultados e o bloco de comandos vazio no fim. A aula 8 imprime os dois recortes antes da verificação. A 14 mostra onde `Posicoes` já repetiu a consulta na própria execução.
- A2 separou retirar o hífen de descartar o prefixo e apontou que qualquer outra vencedora podia representar a derrota da foto na aula 6. A prova exige F-02 na variação com peso maior da descrição. Expliquei também como separar análise e peso na aula 11.
- A3 apontou que dois recibos interrompiam `Single()` na aula 9 e que o fragmento indicado para remover na 12 já tinha mudado. A regravação de F-01 passou a ser uma chamada separada. Para demonstrar a sobra na última página, o texto indica a condição inteira que confere o total exato.

## Segunda reconstrução

As páginas `0d92abe2185e` foram entregues a B1, B2 e B3 de forma independente. A coordenação ensaiou em cópias as intervenções dos capítulos, com os serviços internos da mesma bancada.

| Intervenção | Observação |
| --- | --- |
| Pesquisar “aca” e, em outra aula, retirar o último filtro do analisador | Uma ficha por trecho. Sem o filtro de radicais, o plural permaneceu em `pracas` |
| Colocar a carta na frente da foto que deveria ganhar na variação da aula 6 | O controle de prioridade interrompeu a prova |
| Omitir a entrada de Z-99 | As duas páginas posteriores a F-02 terminaram em M-03. A guarda acusou a perda da distinção |
| Regravar a primeira ficha ou trocar o corpo da segunda | Cada tentativa parou na validação final das ações do lote |
| Separar análise e peso | 2, 2, 1 e 0, 1, 1. Os dois trios chegaram à média 0,667 com efeitos diferentes para Joana |
| Retirar a comparação de total | `FALHA 12 sobra na última página` |
| Atrasar a candidata ou retirar a trava do diário | `candidata atrasada` e `diário livre durante a troca` nas respectivas aulas |

B1 pediu uma explicação inicial sobre os serviços e o nó de busca. Antecipei o papel do índice e os limites de memória. Acrescentei a restauração da rota de explicação e distingui o empate com o controle da melhora perdida.

B2 perguntou como enxergar a grafia devolvida e percebeu que a amostra confundia tipo de documento com permissão. A foto deve manter a grafia do título. Na ordenação, a primeira colocada sozinha é insuficiente. Exigimos as duas fotos e a carta antes do filtro. Preparei outra coleção com uma foto particular e uma carta pública. Só C-06 pode aparecer na consulta protegida.

B3 perguntou por que uma gravação em conflito ainda passava na aula 10. Mostrei como comparar o corpo da mensagem com o já armazenado. Na última aula, distingui a recusa antes de chamar `Voltar`, por falta da revisão 6, da recusa dentro da operação quando entra a revisão 7. Só o segundo caso exige o bloqueio do diário.

## Verificação das correções

Fiz três alterações deliberadas em cópias das duas versões. Normalizei o título na própria lista, limitei a busca da aula 6 a um resultado e troquei o filtro de permissão pela exclusão de cartas. As três execuções anteriores terminavam com sucesso. Na revisão, a comparação com o título original, o controle da lista de três itens e a exigência de C-06 recusaram as respectivas alterações. No exercício da aula 10, o índice conservou “Praça Nova” e respondeu 409, enquanto a comparação com a mensagem de versão igual imprimiu `False`.

## Terceira reconstrução e releitura

C1, C2 e C3 receberam `10ce295f3f47`. A dúvida inicial comum foi por que iniciar dois serviços para comparar duas strings. Antecipei no sumário a diferença entre a regra local e a bancada que espera os serviços e já traz o driver do banco.

- C1 e C2 distinguiram trecho de palavra e termo de busca. Conferi as consultas no índice da aula 6. “aca” não trouxe fichas. “praca artes” trouxe F-01, C-04 e F-02. Esclareci também que a leitura direta pelo alias inspeciona a ficha, sem aplicar o filtro de pesquisa.
- C2 observou que o exercício das escolas substituiria quatro termos por dois e quebraria a expectativa da aula 4. A chamada separada para “Sábia Sabiá” produziu `sabi | sabi`.
- C3 pediu uma prova com os mesmos conteúdos e versões diferentes. A variante `revisao` recebe F-01 com versão 6, embora o diário mantenha a versão 1. O livro mostra as verificações de `Igual` e `Copiar`. Explicitei ainda o período observado na troca do alias e a identificação da bancada antes de encerrar os serviços.

Na releitura das sete páginas alteradas, os três preservaram a primeira entrega e reconstruíram os mesmos 26 arquivos do pacote final. Só `aulas/09.cs` e `aulas/12.cs` mudaram no projeto desde a montagem C. Os estudantes não identificaram outra pendência relevante.

## Cobertura e limites

Usei PostgreSQL 18.7 e um nó de OpenSearch 3.10.1. As três passagens de `scripts/validar.sh` pelo pacote de cada rodada tiveram 28 sucessos e 14 falhas previstas, com retorno 42 e motivo conferido. Cada trio montou o projeto a partir do texto, com transcrição auxiliada por scripts. Os nove agentes exercitaram a regra da primeira aula em recortes sem o banco. A coordenação executou as integrações em Docker. Em cada trio, conferi em bancos separados a aula 12, a troca na 13 e o retorno na 14, com o diário e o destino do alias nas duas últimas.

Enfraqueci isoladamente a comparação de versão em `Igual` e depois em `Copiar`. A primeira tentativa de retirar a linha afetou também a análise de nulidade do compilador e não valeu como prova. Mantive o acesso ao campo e substituí a comparação com o diário por um teste que só rejeitaria versões negativas. Observei “aceitou versão diferente”. Retirei separadamente a condição da versão no tratamento do conflito e obtive “aceitou repetição de versão diferente”. A aula 9 imprime o campo inválido `titlo` e as versões. Conferi `F-01 versão=2` na regravação indevida.

A edição final reúne 16 páginas `093a3d2ddac8`. Os identificadores das páginas neste parecer são os doze primeiros caracteres do SHA-256 da concatenação dos Markdown por nome. Conferi conteúdo e execução dos arquivos do pacote, inventário dos seis recursos, 65 destinos locais e sintaxe dos 33 blocos de terminal. O ensaio não representa um cluster em várias máquinas, um serviço aberto ao público nem um teste com leitores humanos. Os agentes leram os Markdown sem os binários da edição.

Na última revisão repeti a aula 9 com o material restaurado e as aulas 12 a 14 nas três remontagens. As quatro recuperações passaram. Consultei o diário de cada banco, o alias `nova` depois da promoção e `antiga` após o retorno. Concluí a etapa C local sem achados relevantes em aberto no escopo da obra. Sem envio ao GitHub ou à Railway.
