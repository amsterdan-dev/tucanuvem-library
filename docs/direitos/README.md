# Tucanuvem · origem das edições públicas

Em 19/12/2026 conferimos o acervo local a partir da revisão `2197167`. A [escolha do nome e a consulta ao INPI](marca.md) têm registro próprio. O [manual editorial](../../EDITORIAL.md) rege o texto. O [cadastro](../titulos-e-capas.md) preserva o título, o projeto, a espécie, a cor e o caminho de cada obra.

**Escopo.** São 32 edições públicas, 518 páginas Markdown contando os sumários, 145 imagens e 59 anexos. O [inventário por edição](inventario.json) registra a contagem de páginas, os domínios encontrados nos links Markdown diretos fora de blocos de código e a origem e o SHA-256 de cada um dos 204 recursos. O arquivo pessoal de obras de terceiros permanece fora do site. Esta conferência identifica materiais, créditos e mudanças. Ela não detecta toda semelhança textual, não pesquisa bases de plágio e não prova a titularidade de uma obra.

## O que foi conferido em cada livro

A assinatura **Tucanuvem** identifica a edição e reúne as informações de produção no sumário. A autoria de materiais de terceiros continua separada. Os textos e exemplos foram trabalhados com IA, sob direção editorial, e as capas foram geradas para a coleção. Para cada livro novo, registre o processo que de fato ocorreu. Não atribua revisão humana individual ou criação exclusiva sem evidência.

| Projeto | Páginas | Cena verificada na capa | Outros recursos na edição |
| --- | ---: | --- | --- |
| Circula | 21 | Tucano e fruta diante do bico | 1 diagrama |
| Pauta | 17 | Perereca e gota na folha | 1 diagrama |
| Almoxarifado | 17 | Esquilo no galho com uma noz | 1 diagrama |
| Expedição | 19 | Pinguim no salto | 1 diagrama |
| Arquivo | 13 | Onça e reflexo na água | 1 diagrama |
| Tarifa | 13 | Tartaruga entre as algas | 1 diagrama |
| Cotador | 14 | Beija-flor junto à flor | 1 diagrama |
| Oficina | 14 | Pica-pau e lascas | 1 diagrama |
| Reembolsos | 14 | Preguiça alcançando uma folha | 4 diagramas e 2 retomadas |
| Avisos | 14 | Lobo-guará de focinho erguido | 1 diagrama |
| Vitrine | 14 | Suindara e ponto de luz | 1 diagrama |
| Ingressos | 14 | Borboleta e casulo | 1 diagrama |
| Balcão | 26 | Caranguejo e concha | 3 diagramas e 21 anexos com aviso MIT |
| Encontros | 27 | Jubarte rompendo a água | 6 diagramas próprios, 17 figuras de referência e 22 anexos com aviso MIT |
| Sonda | 16 | Tamanduá seguindo a trilha | 1 diagrama |
| Radar | 16 | Polvo e bolha | 1 diagrama |
| Escala | 16 | Flamingo sobre o reflexo | 1 diagrama |
| Virada | 16 | Raposa na neve | 1 diagrama |
| Pátio | 12 | Abelha na flor | 11 diagramas e 1 pacote |
| Travessa | 13 | Formiga transportando uma folha | 12 diagramas e 1 pacote |
| Cofre | 11 | Tatu-bola e gota | 1 diagrama e 1 pacote |
| Esteira | 21 | Salmão em salto sobre a corredeira | 4 diagramas e 1 pacote |
| Conector | 17 | Camaleão entre dois galhos | 4 diagramas e 1 pacote |
| Condomínio | 17 | Castor com ramo de casca clara sobre o lago | 4 diagramas e 1 pacote |
| Viagem | 17 | Andorinha em curva sobre o vale | 4 diagramas e 1 pacote |
| Central | 15 | Golfinho sobre a crista da onda | 4 diagramas e 1 pacote |
| Placar | 16 | Lebre no salto sobre a encosta | 4 diagramas e 1 pacote |
| Acervo | 15 | Panda-vermelho alcança a folha dourada | 4 diagramas e 1 pacote |
| Galeria | 15 | Pavão com as penas abertas em leque | 4 diagramas e 1 pacote |
| Frota | 15 | Elefante com a tromba erguida na savana | 4 diagramas e 1 pacote |
| Razão | 16 | Capivara junto à flor na lagoa | 4 diagramas e 1 pacote |
| Legado | 17 | Garça-branca pousando na estaca | 4 diagramas e 1 pacote |

No [painel das capas](../capas/colecao.webp) não identifiquei assinatura, logotipo ou personagem famoso evidente. Preservei as artes. Não houve busca reversa exaustiva. O [histórico das ilustrações](../capas/ilustracoes.md) registra a referência visual das primeiras capas e separa dela a nova orientação. Descreva o animal, o gesto, a luz, a paleta e o enquadramento. Se a imagem lembrar uma cena identificável de outra obra, faça uma composição diferente e reveja antes de publicar.

## De onde vêm os arquivos

- **Resma.** A [captura do orçamento 7](../../books/csharp/resma/pt-br/imagens/mesa-resma.png) do capítulo 30 é da [mesa implementada pela Tucanuvem](../../books/csharp/resma/project/src/Resma.Web/Pages/Mesa.cshtml), na revisão da primeira edição em 24/12/2026. O Chromium registrou a página em desenvolvimento com dados fictícios e uma resposta do Qwen3 0.6B local. A captura mostra a página completa, sem edição da resposta. A imagem segue os termos das ilustrações próprias. O código da mesa mantém a licença MIT.
- **Diagramas.** Os 96 PNGs da coleção têm fonte Mermaid identificada em `project/diagramas/` ou `project/docs/diagramas/`. Um nome de arquivo coincidente indica onde revisar. Confira também o significado do desenho e a origem da composição ao trocar uma figura.
- **Balcão.** O estudo usa [eShopOnWeb, revisão 4306a45](https://github.com/MicrosoftLearning/eShopOnWeb/tree/4306a451e8e376ab4c11bb68ceb894f55b3947f8), da .NET Foundation e colaboradores. As imagens do catálogo de demonstração acompanham o exercício. Preserve a [licença de origem](../../books/csharp/eshop-on-web/project/LICENSE) e os créditos. Não separe imagens de produtos para uma campanha comercial sem conferir os direitos correspondentes.
- **Encontros.** A referência é [Modular Monolith with DDD, revisão 91c8ef2](https://github.com/kgrzybek/modular-monolith-with-ddd/tree/91c8ef24b4cb6ef558c95d8267fa07d68c7059f8), de Kamil Grzybek. A [lista das 17 figuras](encontros.json) distingue 13 imagens idênticas aos arquivos Git da revisão e quatro adaptações de C4. As legendas identificam a origem. Consulte a [licença](../../books/csharp/mymeetings/project/LICENSE) e confira eventuais avisos do arquivo individual.
- **Downloads.** Cada sumário dos dois estudos reproduz o aviso correspondente e os 43 pacotes trazem `AVISO-MIT.txt` na raiz. O texto identifica o projeto, a revisão, a atribuição e a licença. A [MIT](https://opensource.org/license/mit) exige preservar os avisos nas cópias e partes substanciais. Isso não atribui automaticamente MIT ao livro, à capa ou a todas as dependências. Nos pacotes de Pátio e Travessa também foi atualizada a assinatura do README. Os arquivos dos exercícios foram preservados.

## Como repetir a conferência

Execute na raiz do acervo. As imagens precisam estar disponíveis localmente para a execução sem acesso externo.

```bash
docker run --rm --network none -v "$PWD:/acervo:ro" -w /acervo node:26-bookworm-slim node .github/editorial.mjs
docker run --rm --network none -v "$PWD:/acervo:ro" -w /acervo python:3.13-slim python -B .github/casos/avisos.py
```

Para uma alteração legítima, documente primeiro a origem, o autor, a versão, o que foi modificado e os termos aplicáveis. Atualize a legenda, o sumário e o pacote. Para preparar os avisos dos dois estudos em **cópia de revisão**, rode a segunda linha acima com volume gravável, `--user "$(id -u):$(id -g)"` e `--incluir` após `avisos.py`. Compare o conteúdo e as permissões de cada entrada. Refaça os registros de reconstrução segundo o [guia de validação](../validacao.md).

```bash
proposta=$(mktemp)
docker run --rm --network none -v "$PWD:/acervo:ro" -w /acervo node:26-bookworm-slim node .github/direitos.mjs --propor > "$proposta" && diff -u docs/direitos/inventario.json "$proposta"
```

O `diff` retorna 1 quando há diferenças. Confira a proposta linha a linha antes de substituir o inventário. Um domínio novo pede leitura da fonte. Para novo idioma ou outra assinatura autorizada, adapte a validação da edição junto com a ficha. Não publique uma permissão inferida a partir do tipo de arquivo. A conferência automatizada não examina cada frase nem toda forma de link. Refaça a prova do projeto e do leitor antes do envio.

## Licenças aprovadas em 19/12/2026

Amsterdan Vasconcelos autorizou o lançamento e informou que não conhece outros materiais de terceiros incorporados além dos identificados. A assinatura editorial pública permanece Tucanuvem. A identificação e o contato ficam no [expediente](https://tucanuvem.up.railway.app/creditos#contato).

- O texto original pode ser redistribuído com atribuição para fins não comerciais e sem compartilhamento de adaptações conforme a [CC BY-NC-ND 4.0](https://creativecommons.org/licenses/by-nc-nd/4.0/deed.pt-br). Não inclua ilustrações, capas ou contribuições de terceiros nessa autorização.
- O [aviso MIT do código](codigo-mit.txt) acompanha os 32 projetos e seus 59 downloads. Dentro de cada projeto, use `LICENSE-CODE.txt`. Os dois estudos conservam os dois avisos em `AVISO-MIT.txt` nos pacotes. Os outros cinco downloads contêm `LICENSE-CODE.txt`. Ao reproduzir exemplos, inclua o aviso.
- As capas e ilustrações próprias têm direitos reservados. Materiais de terceiros mantêm seus avisos e licenças. Para uma exceção, registre a origem e adapte o expediente e a conferência antes de abrir a obra.

## Manutenção e novas contribuições

1. Confirmar contribuições de terceiros, contratos e autorizações que só a equipe conhece. Manter comprovantes e dados pessoais em arquivo restrito. Decidir se deseja liberar usos adicionais de texto, código próprio ou imagens em licenças específicas.
2. Aprovar a identificação pública, o canal de contato e o tratamento de dados descrito no [guia do leitor](https://github.com/amsterdan-dev/tucanuvem/blob/main/docs/direitos.md). Não divulgar dados da conta para preencher esses campos.
3. Examinar eventuais semelhanças específicas apontadas por autores ou leitores. Registrar o item, a origem e a medida tomada. Havendo dúvida material, interromper a distribuição daquele recurso enquanto se esclarece a situação.

A [Lei de Direitos Autorais, arts. 7º, 8º, 11, 29 e 46](https://www.planalto.gov.br/ccivil_03/leis/l9610.htm) distingue ideias e métodos de sua expressão e trata de autoria, reprodução, adaptação e citação. Para código, veja também a [Lei do Software](https://www.planalto.gov.br/ccivil_03/leis/l9609.htm). Consulte os [termos aplicáveis da OpenAI](https://openai.com/pt-BR/policies/terms-of-use/) e a [política de publicação](https://openai.com/policies/sharing-publication-policy/) conforme o produto usado. A atribuição contratual de um resultado não resolve sozinha exclusividade, proteção autoral brasileira ou direitos de terceiros. Use as [diretrizes de publicações da Microsoft](https://www.microsoft.com/en-us/legal/intellectualproperty/trademarks/publications) ao mencionar seus produtos.

## Doca

A edição [do projeto Doca](../../books/csharp/doca/pt-br/Sum%C3%A1rio.md) tem situação, sequência de problemas, redação, código, provas, conjunto de dados e diagramas originais. As referências técnicas estão vinculadas às decisões nas páginas. Consultamos documentação pública da Microsoft, do Docker, do Npgsql e do PostgreSQL. O arquivo de trava registra metadados de dependência. O pacote não incorpora os binários de terceiros. Não usamos o texto, a estrutura de capítulos, as figuras nem os exemplos dos manuais comerciais sugeridos como tema. A cena da capa foi gerada com IA a partir de descrição própria, sem referência visual externa. Veja [a direção de arte](../capas/ilustracoes.md).

## Rastro

A edição [do projeto Rastro](../../books/csharp/rastro/pt-br/Sum%C3%A1rio.md) tem situação, sequência de problemas, redação, código, provas, conjunto de dados e diagramas originais. As referências técnicas estão vinculadas às decisões nas páginas. Consultamos documentação pública da Microsoft, do Docker, do Npgsql e do PostgreSQL. O arquivo de trava registra metadados de dependência. O pacote não incorpora os binários de terceiros. Não usamos o texto, a estrutura de capítulos, as figuras nem os exemplos dos manuais comerciais sugeridos como tema. A cena da capa foi gerada com IA a partir de descrição própria, sem referência visual externa. Veja [a direção de arte](../capas/ilustracoes.md).

As aulas de mecanismos consultam ainda a documentação do LevelDB, o artigo de Ongaro e Ousterhout sobre Raft e a especificação HTTP. Os exemplos em C# são modelos didáticos originais. Os testes não importam código nem imagens dessas publicações.

## Endereços das licenças

Em 23/12/2026, atualizamos os links para os [termos](https://tucanuvem.up.railway.app/termos) e a [licença do código](https://tucanuvem.up.railway.app/codigo-mit.txt). O escopo corresponde às 34 edições do [inventário](inventario.json), incluindo os avisos nos sumários, nas referências e nas páginas que reproduzem a licença.

A comparação dos 61 pacotes com o acervo `b291da8` cobriu os 1.902 arquivos internos, a ordem e as permissões. Somente o endereço no aviso mudou em cada pacote. Os créditos, os termos e o código executável permaneceram iguais. Os 16 percursos de montagem reproduziram os 636 arquivos esperados. Aplica-se a [dispensa por metadado administrativo](../metodologia/montagem.md#quando-aplicar) às 34 obras, pois nenhum passo de aprendizagem, comando ou resultado esperado mudou.

Ao revisar os originais, confira os expedientes com `node .github/direitos.mjs` e os avisos dos downloads com `python3 -B .github/casos/avisos.py`. Mudanças de hash exigem revisão do conteúdo antes da atualização do inventário.
