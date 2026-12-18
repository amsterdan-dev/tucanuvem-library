# Capas da coleção C# e .NET

[Inventário e escolha de títulos](../titulos-e-capas.md) · [Cores e quebras](colecao.json) · [Instruções para ilustrar](ilustracoes.md) · [Compositor](compor.cjs)

![Coleção em quatro colunas](colecao.webp)

## Como reconhecer a família

O alto da capa identifica a Margem e a coleção. O título responde ao que se aprende. A cena mostra uma decisão do domínio e o rodapé dá nome ao projeto. Mantenha essa ordem. A pessoa que só lembra da guarita precisa localizar Tarifa, e quem procura refatoração deve reconhecer o assunto sem conhecer o projeto.

1. **Fundo exclusivo.** Consulte o [registro](colecao.json) antes de escolher a cor. Reserve um hexadecimal sRGB de seis dígitos em maiúsculas para cada livro. Nunca repita uma cor de outro volume, inclusive entre estudos de caso, fundamentos e série principal. Mantenha as cores de títulos já distribuídos reservadas nas reedições. Evite também tons que só se distinguem pelo código. Faça uma comparação em miniatura e sob baixa saturação. Reconheça o projeto também pelo desenho, título e nome.
2. **Composição.** Use 1024 × 1536 pixels, orientação vertical, fundo liso e tinta marfim `#FFF4DC`. Preserve os 72 pixels de margem lateral dos textos, o símbolo de livro aberto, o filete superior e a identificação da família. Use Manrope de peso 800 no título. A ferramenta ajusta o corpo entre 82 e 158 pixels, respeitando até 880 pixels por linha e contraste mínimo de 4,5 para 1. A quebra manual pode ter de duas a quatro linhas. Leia o título inteiro antes de decidir onde quebrar. Não acrescente subtítulo, versão, contagem de páginas ou número editorial.
3. **Ilustração.** Faça uma cena isométrica sobre uma base clara recortada, com cores quentes, sombras em petróleo, grão de guache e pessoas em escala coerente. Mostre uma ação do projeto. Um balcão com o último pacote conta mais sobre a disputa do que um logotipo de tecnologia. Evite textos gerados, etiquetas legíveis, marcas, personagens conhecidos, molduras e fundos opacos. Reserve a área central inferior para a cena, com até 966 × 670 pixels, sem deformá-la. A assinatura do projeto precisa respirar no rodapé.
4. **Entrega.** O leitor recebe apenas `books/csharp/<pasta>/pt-br/imagens/capa.webp`. O registro, as ilustrações transparentes, o painel de revisão e a ferramenta ficam em `docs/capas/`, fora do catálogo. Preserve outras figuras e idiomas. Se houver mais de uma capa por idioma, confira qual o indexador seleciona antes de substituir qualquer arquivo.

## Verificar uma edição sem gravar no acervo

Na raiz de `margem-library`, use Bash e Docker para Linux. A construção da imagem baixa Chromium, Playwright e a fonte nas versões do [Dockerfile](Dockerfile). Os passos seguintes funcionam sem rede. A entrada de construção é apenas esta pasta. Para validar, monte o acervo somente para leitura.

```bash
# Máquina do editor
docker build -f docs/capas/Dockerfile -t margem-capas:local docs/capas
docker run --rm --init --network none --user "$(id -u):$(id -g)" \
  -v "$PWD:/acervo:ro" margem-capas:local conferir
```

O comando verifica a relação entre pastas e registro, rejeita repetição de nome de projeto ou fundo e compara cada título com o primeiro cabeçalho do sumário. Em seguida, testa transparência dos cantos, dimensões do texto e contraste. Compõe tudo em memória e exige igualdade de bytes com as capas e o painel. Se houver divergência, confira a versão da imagem, a plataforma e a arte usada antes de gravar uma nova edição. A referência desta edição foi renderizada em Linux x64.

## Criar o próximo volume

1. Escolha e registre o par livro e projeto no [inventário](../titulos-e-capas.md). Crie a pasta e o sumário antes da conferência. Em `colecao.json` acrescente uma entrada com a pasta como chave, o nome em `projeto`, a cor em `fundo` e as partes do título em `linhas`. Juntas, com um espaço entre elas, precisam reproduzir o título. A ordem do registro determina apenas o painel de revisão.
2. Prepare uma ilustração própria. Use como referência as [instruções de arte](ilustracoes.md) e acrescente ali a descrição da nova cena. Confira a imagem sobre o fundo escolhido. Deixe só os PNGs autorizados para importação em uma pasta local separada, por exemplo `/tmp/artes-margem`. Para a pasta de livro `escala`, o arquivo seria `escala.png`. Uma ilustração horizontal 3:2 com canal alfa e margem transparente nos cantos evita cortes. Examine mãos, objetos, bordas e legibilidade em miniatura.
3. Execute a importação em uma cópia de trabalho. Ajuste os dois nomes do exemplo. Cada argumento depois de `gerar` identifica uma ilustração a importar ou substituir. A ferramenta preserva as outras fontes, grava a arte transparente com 1200 pixels de largura e recompõe as capas e o painel. Revise o diff antes de aceitar as alterações.

```bash
# Máquina do editor, exemplo para uma próxima entrada
entrada=/tmp/artes-margem
pasta=escala
docker run --rm --init --network none --user "$(id -u):$(id -g)" \
  -v "$PWD:/acervo" -v "$entrada:/entrada:ro" margem-capas:local gerar "$pasta"
```

Para recompor com as artes guardadas, por exemplo depois de ajustar uma quebra, dispense a pasta externa.

```bash
# Máquina do editor
docker run --rm --init --network none --user "$(id -u):$(id -g)" \
  -v "$PWD:/acervo" margem-capas:local gerar
docker run --rm --init --network none --user "$(id -u):$(id -g)" \
  -v "$PWD:/acervo:ro" margem-capas:local conferir
```

## Aceite editorial

- Abra [o painel](colecao.webp) e a capa no tamanho final. A cena se entende com 140 pixels de largura? O título tem todas as letras e acentos? A última linha respira? Compare com os dois fundos mais próximos. Se parecerem iguais, volte à paleta.
- Veja a estante no leitor local sem sessão em celular e computador. Confira a capa exibida, o texto do cartão, o link e o primeiro cabeçalho do sumário. A imagem autorizada deve abrir sem senha. As rotas de imagens do arquivo pessoal devem responder 404. A imagem no cartão é decorativa e o título precisa continuar como texto acessível.
- Siga a [validação do acervo](../../AGENTS.md). Confirme o conjunto de alterações incluindo novos arquivos. Não substitua material de terceiros. Guarde a revisão local até haver um pedido de publicação.
