# Capas da coleção C# e .NET

[Inventário de livros e projetos](../titulos-e-capas.md) · [Animais e cores reservados](colecao.json) · [Cenas e instruções de arte](ilustracoes.md) · [Ferramenta de conferência](compor.cjs)

A pessoa que lembra do tucano deve encontrar Circula antes mesmo de ler o título. Quem procura C# pela primeira vez precisa identificar o assunto mesmo com as imagens desativadas. Por isso a capa é uma cena inteira e o cartão do leitor apresenta o título e o projeto como texto acessível.

![Painel em cinco colunas, na mesma ordem do inventário de livros e projetos](colecao.webp)

## Como reconhecer a família

Parta das três referências aprovadas. Em [Circula](../../books/csharp/circula/pt-br/imagens/capa.webp), o fruto ainda está no ar. Em [Arquivo](../../books/csharp/arquivo/pt-br/imagens/capa.webp), uma gota cai do queixo da onça. Em [Radar](../../books/csharp/radar/pt-br/imagens/capa.webp), o polvo quase toca uma bolha. O gesto faz o olhar percorrer a cena e dá ao leitor algo para lembrar.

1. **Escolha um único animal inédito.** Antes de desenhar, consulte a [tabela ilustrada](../titulos-e-capas.md) e o [registro](colecao.json), inclusive para estudos de caso e trilhas paralelas. Procure uma silhueta fácil de distinguir. Duas espécies quase idênticas ou dois nomes para o mesmo animal confundem quem percorre a estante. Em reedições, preserve a associação do animal com o projeto.
2. **Reserve um fundo exclusivo.** Dê à paisagem uma cor dominante própria. Compare o resultado com as capas de tons mais próximos. Se parecerem iguais em miniatura, mude a paleta da cena. Trocar o nome da cor ou mover a amostra alguns pixels deixa a mesma ambiguidade. Os tons secundários podem reaparecer em detalhes de outros livros.
3. **Conte um acontecimento.** Escolha o instante imediatamente antes ou depois de uma ação. Dê espaço ao olhar e destaque o gesto, o objeto ou a marca que ele deixa. Varie o ponto de vista. A ligação com o projeto pode surgir do comportamento do animal. Evite computadores, diagramas, roupas e emblemas usados como explicação.
4. **Desenhe até as bordas.** Use formas geométricas curvas, silhuetas nítidas, grandes áreas de cor, sombras simples e três ou quatro planos de profundidade. Mantenha o entorno do rosto limpo e o animal em destaque. Preserve os traços que identificam a espécie. Evite textura fotográfica, brilho de plástico, volume 3D, ornamentos e excesso de detalhes.
5. **Entregue apenas arte.** A cena preenche os quatro cantos. Sem letras, números, título, assinatura, logotipo, moldura, faixa ou rodapé. Use arte original, sem reproduzir mascotes ou cenas existentes. Formato vertical 2:3, opaco, **1024 × 1536 pixels**. No catálogo, mantenha `books/csharp/<pasta>/pt-br/imagens/capa.webp`. Preserve as outras figuras, os idiomas e os metadados do livro.

## Verificar uma edição sem gravar no acervo

A partir da raiz de `tucanuvem-library`, use Bash e Docker. A primeira construção obtém o Chromium e o Playwright do [ambiente fixado](Dockerfile). Os comandos de conferência e geração funcionam sem rede. O sufixo `:ro` impede alterações no acervo durante a conferência.

```bash
docker build -f docs/capas/Dockerfile -t tucanuvem-capas:local docs/capas
docker run --rm --init --network none --user "$(id -u):$(id -g)" \
  -v "$PWD:/acervo:ro" tucanuvem-capas:local conferir
```

O comando `conferir` cruza as pastas com o registro, o primeiro título do sumário e o projeto de cada `book.json`. Detecta nomes repetidos de título, projeto, animal e paleta mesmo com variação de caixa, acentos e pontuação. Confere formato, opacidade, dimensões, cor medida, cores reservadas e arquivos de capa idênticos. Reconstitui o painel e a tabela em memória e compara os resultados byte a byte. Se o painel divergir, verifique os arquivos e a versão do ambiente antes de gerar outra cópia. A referência foi validada em Linux x64.

A ferramenta não reconhece sinônimos, anatomia, texto desenhado ou cores visualmente próximas. Essas verificações dependem da revisão visual abaixo.

## Criar o próximo volume

Use o [trecho para novas capas](ilustracoes.md#trecho-comum-para-novas-capas) com a ficha da cena. As instruções em inglês seguintes pertencem ao histórico das primeiras artes. Registre o resultado da [revisão individual](../direitos/README.md), inclusive qualquer material de referência usado.

1. Escolha o par título e projeto com o [guia de nomes](../titulos-e-capas.md). Prepare a pasta, o `book.json` e o `pt-br/Sumário.md`. Consulte as reservas antes de escolher o animal e o ambiente. Registre a nova cena em [ilustrações](ilustracoes.md).
2. Acrescente uma entrada ao [registro](colecao.json) com a pasta real como chave. Por exemplo, o projeto Balcão fica em `eshop-on-web`. A ordem das chaves determina a ordem do painel e da tabela. Preserve a ordem dos livros existentes.
3. Prepare uma ilustração PNG opaca, em tamanho final, com o nome da pasta do livro seguido de `.png`. Guarde a entrada fora de `books/`. Escolha um ponto no interior de uma área ampla da cor dominante da paisagem, longe do animal, das bordas e de reflexos. Registre a posição em `amostra`.
4. Importe somente as novas artes em uma cópia de trabalho. No exemplo, substitua `nova-pasta` pela chave cadastrada. Cada argumento após `gerar` seleciona uma arte para conversão. A pasta de entrada é montada somente para leitura.

```bash
entrada=/tmp/artes-tucanuvem
pasta=nova-pasta
docker run --rm --init --network none --user "$(id -u):$(id -g)" \
  -v "$PWD:/acervo" -v "$entrada:/entrada:ro" tucanuvem-capas:local gerar "$pasta"
```

Cada PNG importado vira um WebP com qualidade 0,97. A ferramenta mede a cor **depois** de comprimir a imagem. A fonte para futuras conferências é o WebP do próprio livro. Os demais WebP permanecem intactos. Os recortes em `arte/` e as primeiras propostas em `estudos/` são documentos históricos.

### Campos do registro

| Campo | Como preencher |
| --- | --- |
| `titulo` e `projeto` | Copie o primeiro título de `pt-br/Sumário.md` sem o `#` e o valor de `project` em `book.json`. |
| `situacao` | Descreva em uma frase curta o problema que o leitor resolve no projeto. |
| `animal` e `paleta` | Use os nomes em português da espécie e da cor predominante do ambiente. Ambos precisam ser exclusivos. |
| `amostra` | Use `[x, y]` em pixels a partir do canto superior esquerdo. O primeiro ponto é `[0, 0]` e o último é `[1023, 1535]`. |
| `fundo` | Em uma arte nova, use `""` para que `gerar` preencha o hexadecimal sRGB medido. Um valor existente precisa coincidir com o pixel registrado. |
| `reservadas` | Comece com `[]`. Em uma troca de paleta, preserve aqui os códigos das edições anteriores e esvazie `fundo` para medir a nova cor. Cada código, atual ou histórico, é exclusivo. |

Para atualizar o painel e a tabela após uma correção editorial, execute `gerar` sem nomes de pastas. Assim a ferramenta lê as capas existentes sem converter nenhuma delas. Preserve os comentários `capas:inicio` e `capas:fim` do inventário. Por fim, repita a conferência com a montagem somente para leitura.

```bash
docker run --rm --init --network none --user "$(id -u):$(id -g)" \
  -v "$PWD:/acervo" tucanuvem-capas:local gerar
docker run --rm --init --network none --user "$(id -u):$(id -g)" \
  -v "$PWD:/acervo:ro" tucanuvem-capas:local conferir
```

## Aceite editorial

- Abra a capa em tamanho real. Confira olhos, bico, patas, asas, articulações, apoios e sombras. Procure emendas, objetos soltos, cortes acidentais e qualquer sinal de escrita. Corrija a ilustração se algo prejudicar a leitura.
- Veja o [painel](colecao.webp) com cada capa a cerca de 140 pixels de largura. Cubra os títulos. É possível apontar o animal e dizer o que está fazendo? Compare com os dois fundos mais próximos e repita com pouca saturação. A silhueta precisa continuar distinta.
- No leitor local, confira o catálogo sem sessão em celular e computador. Verifique a imagem inteira, o nome acessível do cartão, o projeto, o link e o título do sumário. O texto tem de identificar o livro mesmo se a arte não carregar. Confira a seleção do indexador se houver capas em mais de um idioma. Preserve a exclusão dos rascunhos e do arquivo pessoal.
- Siga a [validação do acervo](../../AGENTS.md). Revise o diff, inclusive arquivos novos. Mantenha o trabalho local quando solicitado. As ferramentas deste guia não publicam livros.
