# Por que Tucanuvem

**Decisão editorial de 19 de dezembro de 2026.** O tucano já acompanha a busca na página inicial. A nuvem lembra o lugar de onde chegam os livros. “Li na Tucanuvem” cabe na fala e é fácil de digitar sem acentos, hífen ou números. O nome serve para outras áreas além de .NET. PulaGalho também é fácil de lembrar, mas sugere pular etapas. Tatuvento e Batuquati pediriam que outro animal assumisse a entrada da biblioteca. A escolha foi editorial.

## Pesquisa brasileira

Consultei o [índice de marcas do INPI](https://dadosabertos.inpi.gov.br/index/marcas/) e processei o CSV `MARCAS_DADOS_BIBLIOGRAFICOS.csv`, indicado ali em 19/12/2026 às 07h46min40s, com 950,4 MB. A data do arquivo não informa a última publicação da Revista incluída. A base muda. O resultado abaixo registra esta consulta.

O [programa da consulta](marcas.py) leu 6.737.809 registros, de todos os estados de tramitação, sem limitar a classe. Comparou o campo `elemento_nominativo` em minúsculas, sem acentos, espaços ou pontuação. Também procurou os nomes dentro de expressões maiores e algumas variações escritas. Um registro pode ocupar várias linhas do CSV.

| Nome proposto | Iguais após normalização |
| --- | ---: |
| PulaGalho | 0 |
| Tatuvento | 0 |
| Batuquati | 0 |
| Gingaju | 0 |
| Capilelê | 0 |
| **Tucanuvem** | **0** |
| Trembulê | 0 |
| Capivapo | 0 |
| Cutucaju | 0 |

Para Tucanuvem, a busca mais ampla também voltou vazia. Entre as formas testadas estavam “Tuca Nuvem”, “Tuca-Nuvem”, “Tuka Nuvem”, “Tucano Nuvem”, “Tucanuven”, “Tucanuvens” e “Tucano na Nuvem”. A única ocorrência parcial do filtro conjunto foi “GINGA - GUARD”, processo 824128788, arquivado. O começo de “Ginga Guard” acionou a expressão permissiva de Gingaju. Descartei esse falso positivo.

Como controle, uma busca separada pela marca anterior encontrou “Margem” em vigor nos processos 922251622, 922252629 e 933580401. Também apareceu o pedido “editora margem” 940336073 e há uso público por uma [editora](https://editoramargem.com/). A consulta interativa e o arquivo de especificações por classe falharam nesta sessão. Não concluí que os processos cobrem a mesma atividade ou que o uso anterior era irregular.

## Presença na internet

Na busca aberta por “Tucanuvem”, “Tuca Nuvem” e “tucanuvem.com.br” não identifiquei uma biblioteca ou editora homônima. Consultei também resultados indexados de redes sociais, GitHub e páginas do governo. A ausência de um resultado relevante não assegura que um perfil esteja livre. A consulta pública a [tucanuvem.com.br](https://rdap.registro.br/domain/tucanuvem.com.br) devolveu HTTP 404. A [consulta complementar da BrasilAPI](https://brasilapi.com.br/api/registrobr/v1/tucanuvem.com.br) retornou `status_code` 0 e `AVAILABLE` para esse domínio em 19/12/2026. Disponibilidade pode mudar e não equivale a registro de marca. A de [tucanuvem.com](https://rdap.verisign.com/com/v1/domain/tucanuvem.com) indicou 404 com interrupção da conexão. Esta última ficou inconclusiva. Confirme no [Registro.br](https://registro.br/) antes de decidir sobre um domínio. Nenhuma compra, reserva, troca de DNS ou de endereço foi feita.

## Como repetir

Na raiz do acervo, com Bash e Docker, a consulta transmite o CSV sem armazenar um cadastro local dos titulares. A rede do contêiner permanece desligada. Confira o término de ambos os comandos e o total lido. Um erro de transporte ou uma exportação parcial invalida a comparação.

```bash
set -o pipefail
curl -fSL https://dadosabertos.inpi.gov.br/download/marcas/MARCAS_DADOS_BIBLIOGRAFICOS.csv | docker run --rm -i --network none -v "$PWD/docs/direitos:/consulta:ro" python:3.13-slim python -B /consulta/marcas.py
```

## Antes de investir na marca

1. Refazer a busca na [base do INPI](https://busca.inpi.gov.br/pePI/) e na [Revista da Propriedade Industrial](https://revistas.inpi.gov.br/rpi/). Pesquisar também os radicais separados, aproximações de som e identidade visual, inclusive marcas mistas, e comparar os produtos e serviços de cada resultado. Verificar uso anterior, nomes empresariais e perfis sociais relevantes.
2. Começar pela [classe 41, item 410091](https://www.gov.br/inpi/pt-br/servicos/marcas/classificacao-marcas/Lista_Nice_NCL_13_2026.pdf#page=267), publicação on-line de livros e periódicos eletrônicos. Examinar a classe 9 se a marca distinguir software ou publicações baixáveis e a 16 se houver livros impressos. Ensinar a programar, por si só, não descreve um serviço de desenvolvimento sob encomenda.
3. Confirmar com o responsável a titularidade, a atividade efetiva e o escopo do pedido. Avaliar eventual depósito do nome e do sinal gráfico com especialista. Não usar o símbolo de marca registrada sem a concessão correspondente.

Esta triagem não certifica disponibilidade nem substitui o exame do INPI. Os critérios de semelhança, afinidade e anterioridade vão além da grafia exata. Ver [orientações do INPI](https://www.gov.br/inpi/pt-br/acesso-a-informacao/perguntas-frequentes/marcas) e [Lei da Propriedade Industrial, arts. 124 e 129](https://www.planalto.gov.br/ccivil_03/leis/l9279.htm).
