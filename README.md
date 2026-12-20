# Tucanuvem · acervo

Este é o repositório privado dos livros, traduções, capas, imagens, anexos e projetos da [Tucanuvem](https://tucanuvem.vercel.app). O site fica em [`books`](https://github.com/caranguejo-mg/books). **Para publicar conteúdo, faça push na `main` de `margem-library`.** A atualização chega ao leitor sem novo deploy na Vercel.

[Adicionar um livro](#adicionar-um-livro) · [Atualizar um livro](#atualizar-um-livro) · [Restaurar um livro](#restaurar-um-livro) · [Validar e publicar](#validar-e-publicar) · [Instruções para agentes](AGENTS.md) · [Teste reversível do MyMeetings](AGENTS.md#8-teste-reversível-do-mymeetings)

[Direitos, identidade e licenças](docs/direitos/README.md) · [Inventário e guia de títulos](docs/titulos-e-capas.md) · [Modelo e conferência das capas](docs/capas/README.md) · [Coleção de C# e .NET](docs/colecao-dotnet.md)

[Plano da metodologia e progresso](docs/metodologia/plano.md) · [Didática e profundidade](docs/didatica.md) · [Validação dos projetos](docs/validacao.md)

O [manual editorial](EDITORIAL.md) orienta as novas obras. O [guia de escrita e revisão](docs/metodologia/escrita.md) traz exemplos de apresentação, capítulos, exercícios e pareceres. Consulte [decisões e retomada](docs/metodologia/memoria.md) antes de escolher o próximo trabalho.

## Biblioteca pública

A leitura é livre, sem senha. Os repositórios e o bucket continuam privados. Obras de terceiros ficam no arquivo separado `margem-arquivo`. Só o acervo autoral destinado à leitura pública pertence a este repositório. Use `"access": "draft"` em trabalhos locais. Ao autorizar uma publicação, confira os direitos de todas as edições, imagens e anexos e informe `"access": "public"` em `book.json`. Inclua também `"project"` com o nome do projeto. A pasta de referência `project/` não é entregue pelo leitor.

## Arquitetura e publicação

1. O [GitHub Actions](.github/workflows/acervo.yml) valida o acervo com uma revisão fixa do leitor, inclusive em mudanças só de documentação. Pull requests para `main` só validam. No push para `main`, o [filtro](.github/precisa-publicar.sh) dispensa o publicador para documentação isolada. O Markdown em `books/` conta como conteúdo.
2. O [publicador](https://github.com/caranguejo-mg/books/blob/main/scripts/publish.mjs) envia ao Cloudflare R2 privado um arquivo por hash SHA-256 ausente do catálogo ativo. Os arquivos ficam em `objects/<hash>`. Depois de gravar e verificar `catalogs/<hash>`, o publicador troca `current.json` com uma escrita condicional.
3. O servidor da Tucanuvem na Vercel verifica a autorização de cada obra no catálogo e lê o R2 diretamente pela API S3, com permissão somente de leitura. O navegador recebe os livros públicos pelo site, sem acesso às chaves do R2. Cada instância verifica a versão ativa na primeira requisição após 15 segundos de cache.

## Antes de editar

Ao criar ou atualizar um livro ou seu projeto, siga a [regra de reconstrução independente](docs/metodologia/montagem.md#regra-permanente-de-reconstrução). Confira se a edição inteira pode ser refeita a partir das páginas, inclusive quando só `project/` mudou. Registre as duas rodadas ou justifique a dispensa para uma alteração sem efeito no percurso.

**Só tem este repositório?** Você pode editar os originais e fazer a [conferência local da edição](AGENTS.md#conferência-local-sem-rede) com Node.js 26. Para a validação completa, o Actions usa a revisão do leitor definida em `READER_REVISION`. A [seção 4 do AGENTS.md](AGENTS.md#4-validar-mesmo-com-apenas-este-repositório) mostra como testar pelo pull request ou usar uma cópia temporária dessa revisão com acesso de leitura ao site.

**Quer abrir o leitor no computador?** Mantenha os dois clones lado a lado, siga o [passo a passo do leitor](https://github.com/caranguejo-mg/books/blob/main/docs/primeiros-passos.md) e abra a estante sem senha. Para instalar as dependências do leitor a partir desta pasta, use `npm --prefix ../books ci`. A edição e a validação local dispensam chaves do R2.

```text
pasta-de-trabalho/
├── books/                    código do leitor e package.json
└── margem-library/           execute aqui os comandos deste guia
    └── books/                categorias e livros
```

Na raiz de `margem-library`, confira `git status -sb`. Se houver trabalho em andamento, preserve-o antes de trocar de branch ou restaurar arquivos. Continue quando não houver alterações pendentes.

```sh
git switch main
git pull --ff-only origin main
```

## Adicionar um livro

### 1. Escolha a categoria e crie a pasta

A coleção em produção é [C# e .NET](books/csharp/). O leitor também reconhece Go (`go`), Arquitetura (`architecture`), Infraestrutura (`infrastructure`), IA (`ai`) e Banco de Dados (`databases`). Para aceitar uma nova categoria ou outro idioma, [publique o leitor compatível e atualize a revisão fixa](https://github.com/caranguejo-mg/books/blob/main/docs/desenvolvimento.md#compatibilidade) antes de incluir o conteúdo.

O catálogo encontra os livros pelas pastas e os exibe automaticamente em ordem alfabética pelo título. O índice ignora fichas sem `"access": "public"`. Todas as traduções e todos os recursos aceitos de um livro autorizado ficam disponíveis, mesmo quando não têm links no sumário.

O exemplo fictício **Filas em Go** usa uma pasta curta, sem espaços. Substitua os nomes pelos do livro que você vai cadastrar.

```sh
mkdir -p books/go/filas-em-go/pt-br
```

### 2. Preencha os metadados

Crie `books/go/filas-em-go/book.json` com a identidade, o projeto e o estado de rascunho.

```json
{
  "name": "Filas em Go",
  "edition": "1ª edição",
  "publication": "2026-12-16",
  "project": "Fila",
  "access": "draft"
}
```

Use o formato `1ª edição`, `2ª edição` etc. A data aceita `AAAA`, `AAAA-MM` ou `AAAA-MM-DD`. O leitor combina `name`, `edition` e `publication` para gerar o identificador do livro na URL. Para manter duas edições distintas, crie pastas separadas com identificadores diferentes. As traduções da mesma edição compartilham o `book.json`.

### 3. Escreva o sumário e o primeiro capítulo

Cada pasta de idioma precisa de um arquivo chamado exatamente `Sumário.md`, inclusive em `en/`, e de pelo menos um outro arquivo `.md`. Coloque os capítulos diretamente na pasta do idioma. O sumário deve conter links relativos para os capítulos na sequência desejada.

Em `pt-br/Sumário.md`, use o título do livro como primeiro título de nível 1. Nos destinos dos links, escreva `%20` para cada espaço e `%C3%A1` para `á`.

```markdown
# Filas em Go

- **Autora:** Tucanuvem

> **Como esta edição foi feita.** Tucanuvem é a assinatura editorial. Esta é uma publicação independente. Descreva aqui quem preparou a edição, o uso real de IA, os testes e os créditos pertinentes.

> **Licenças.** Texto original de Amsterdan Vasconcelos, publicado pela Tucanuvem sob [CC BY-NC-ND 4.0](https://creativecommons.org/licenses/by-nc-nd/4.0/deed.pt-br). Código próprio dos exemplos e do projeto sob [licença MIT](https://tucanuvem.vercel.app/codigo-mit.txt). Capas e ilustrações próprias têm direitos reservados. Materiais de terceiros seguem seus próprios termos. Veja [como compartilhar](https://tucanuvem.vercel.app/termos).

1. [Primeiro consumidor](01%20-%20Primeiro%20consumidor.md)
```

Em `pt-br/01 - Primeiro consumidor.md`, escreva o capítulo.

```markdown
# Primeiro consumidor

Neste capítulo, vamos ler uma mensagem da fila e confirmar o processamento.

[Voltar ao sumário](Sum%C3%A1rio.md)
```

Todo `.md` na pasta do idioma entra no catálogo, mesmo sem link no sumário. Guarde rascunhos fora dela. Ao adicionar uma tradução, crie `en/` ou `pt-br/` ao lado do outro idioma. Se os identificadores dos capítulos coincidirem, a troca de idioma abre o mesmo capítulo. Caso contrário, abre o sumário da outra edição.

### 4. Acrescente os recursos opcionais

| Caminho dentro do livro | Como usar |
| --- | --- |
| `pt-br/imagens/capa.webp` | Capa reconhecida pelo catálogo. Mantenha esse nome exato. |
| `pt-br/imagens/fila-01.png` | Na página, use `![Fluxo da fila](imagens/fila-01.png)`. São aceitos GIF, PNG, JPG, JPEG e WebP. |
| `pt-br/arquivos/exemplo-01.tar.gz` | Para oferecer um download, use `[Baixar exemplo](arquivos/exemplo-01.tar.gz)`. Confira o conteúdo do pacote antes de incluí-lo. |
| `project/` | Código de trabalho privado ao lado das pastas de idioma. Fica fora do R2. |

As mesmas regras valem para `en/`. Em `imagens/` e `arquivos/`, use arquivos diretamente na pasta, sem subpastas ou links simbólicos. Comece por letra ou número. Imagens aceitam letras ASCII, números, hífens, pontos e sublinhados. Para anexos, use apenas letras ASCII minúsculas, números e hífens antes de `.tar.gz`. Confira o conteúdo do pacote com `tar -tvzf` antes de publicá-lo. **Todos os arquivos aceitos em `imagens/` e `arquivos/` são publicados**, mesmo sem link no texto.

Para testar um rascunho, faça uma cópia temporária do acervo fora do Git e habilite `"access": "public"` somente na ficha da cópia. Aponte `BIBLIOTECA_DIR` para o diretório de categorias dessa cópia durante a conferência local. No original, confirme a autorização para publicar e os direitos de todas as edições, imagens e anexos antes de trocar `draft` por `public`. Selecione os arquivos do exemplo e siga para [Validar e publicar](#validar-e-publicar). Inclua separadamente as imagens ou os anexos que criou.

```sh
git add -- books/go/filas-em-go/book.json \
  'books/go/filas-em-go/pt-br/Sumário.md' \
  'books/go/filas-em-go/pt-br/01 - Primeiro consumidor.md'
```

## Atualizar um livro

1. Abra a pasta do idioma. Para corrigir o [sumário do MyMeetings](books/csharp/mymeetings/pt-br/Sum%C3%A1rio.md), edite `books/csharp/mymeetings/pt-br/Sumário.md`.
2. Preserve `name`, `edition`, `publication` e os nomes dos capítulos para manter os links salvos. Ao criar um capítulo, inclua o link no sumário. Ao remover ou renomear um arquivo, atualize as referências e confira as âncoras.
3. Para trocar uma figura ou um pacote, substitua o arquivo no idioma correto. Para atualizar o projeto de trabalho, edite `project/`. Se o leitor precisar da nova versão, gere e revise também o anexo em `arquivos/`.
4. Revise e selecione apenas as alterações relacionadas. Para a correção de sumário, use os comandos abaixo e siga para [Validar e publicar](#validar-e-publicar).

```sh
git diff -- 'books/csharp/mymeetings/pt-br/Sumário.md'
git add -- 'books/csharp/mymeetings/pt-br/Sumário.md'
```

## Restaurar um livro

Comece pela [preparação da branch](#antes-de-editar). Identifique a alteração no histórico e escolha **uma** das opções abaixo. Os comandos usam o MyMeetings como exemplo.

```sh
git log --oneline -- books/csharp/mymeetings/
```

### Desfazer uma alteração inteira

Use esta opção se o commit contiver somente o que você quer desfazer. Substitua `SHA_DA_ALTERACAO` pelo identificador do commit que introduziu a mudança. Confira todos os arquivos com `git show --stat SHA_DA_ALTERACAO`. Se o commit afetar outros livros ou o projeto de trabalho, use a opção de recuperação por caminho.

```sh
git revert --no-commit SHA_DA_ALTERACAO
```

A reversão fica preparada para revisão. Em caso de conflito, resolva-o antes de prosseguir ou use `git revert --abort` para cancelar a reversão em andamento.

### Recuperar apenas um arquivo ou livro

Se o commit também mudou outros livros, selecione o caminho exato. Substitua `SHA_DA_VERSAO_BOA` pelo identificador da versão que deve voltar. Essa operação substitui as mudanças posteriores nos caminhos selecionados. Confira o diff antes de continuar.

```sh
arquivo='books/csharp/mymeetings/pt-br/Sumário.md'
git diff HEAD SHA_DA_VERSAO_BOA -- "$arquivo"
```

Se essa for a versão desejada, execute no mesmo terminal os comandos abaixo. O último deve terminar sem exibir diferenças.

```sh
git restore --source=SHA_DA_VERSAO_BOA --staged --worktree -- "$arquivo"
git diff --cached --exit-code SHA_DA_VERSAO_BOA -- "$arquivo"
```

Para restaurar todo o conteúdo de leitura do MyMeetings, que tem apenas a edição em português, use estes caminhos no lugar do arquivo individual. Isso preserva `project/`. Em um livro bilíngue, inclua também a pasta `en/`.

```sh
git diff --stat HEAD SHA_DA_VERSAO_BOA -- books/csharp/mymeetings/book.json books/csharp/mymeetings/pt-br/
git restore --source=SHA_DA_VERSAO_BOA --staged --worktree -- \
  books/csharp/mymeetings/book.json books/csharp/mymeetings/pt-br/
```

Em ambos os casos, siga para [Validar e publicar](#validar-e-publicar). A restauração cria um novo commit e preserva o histórico. Evite force push, alterações manuais em `current.json` e exclusão de objetos do R2.

## Validar e publicar

1. Confira os arquivos selecionados. A última linha abaixo usa o leitor vizinho. Se ele estiver ausente ou em outra revisão, siga as [alternativas de validação](AGENTS.md#validação-completa).

   ```sh
   git status -sb
   git diff --cached --stat
   git diff --cached --check
   git diff --cached
   npm --prefix ../books run check
   ```

   A validação lê os arquivos do disco, inclusive alterações ainda não selecionadas para o commit. Confira se todos os capítulos e recursos necessários entraram no Git. Para pré-visualizar, execute `npm --prefix ../books run dev` e abra [a Tucanuvem local](http://127.0.0.1:3000). Reinicie o servidor ao mudar a estrutura, os metadados ou o sumário.

2. Com os testes aprovados, adapte a mensagem à operação e envie a mudança. Prefira um commit por alteração que possa precisar de reversão independente.

   ```sh
   git commit -m "Corrige o sumário do MyMeetings"
   git push origin main
   ```

3. Abra [Validar e publicar acervo](https://github.com/caranguejo-mg/margem-library/actions/workflows/acervo.yml) e escolha a execução do seu commit. Confira se **Publicar no R2 privado** executou **Sincronizar objetos e ativar o catálogo** com sucesso. Se a publicação aparecer como `skipped`, a execução não atualizou a biblioteca.
4. Aguarde cerca de 15 segundos após a publicação. Recarregue a [Tucanuvem](https://tucanuvem.vercel.app), confira sem login a edição, o trecho alterado ou restaurado e os links afetados. Para um livro novo, teste também a busca e a abertura do primeiro capítulo.

### Quando a publicação é pulada

O [filtro do workflow](.github/precisa-publicar.sh) compara o início e o fim de cada push na `main`. **Ler e validar todas as edições** continua executando. **Publicar no R2 privado** fica como `skipped` se não houver diferenças ou se todas estiverem nos caminhos abaixo.

- Arquivos `.md` ou `.mdx` na raiz, incluindo `README.md` e `AGENTS.md`, e os nomes `README`, `README.txt`, `README.rst` e `README.adoc`.
- Qualquer arquivo em `docs/` na raiz, inclusive imagens.
- Arquivos `.md` ou `.mdx` em `.github/`.
- O arquivo `.agents/skills/<nome>/SKILL.md` de cada procedimento. Scripts auxiliares continuam no cálculo da publicação.

Arquivos Markdown em `books/` fazem parte do acervo. Se o push também alterar um capítulo, um sumário ou qualquer outro arquivo fora dessa lista, o workflow mantém a publicação após a validação. Mover um capítulo para `docs/` conta como remoção do capítulo.

Se um push de documentação chegar enquanto uma publicação anterior está em andamento, essa publicação pode concluir. Se uma publicação anterior falhou, corrija a causa antes de repetir. **Run workflow** na `main` do acervo pode publicar mesmo com as opções padrão. A opção `projects` acrescenta os testes dos dois projetos. No [workflow do site](https://github.com/caranguejo-mg/books/actions/workflows/validar-margem.yml), a execução manual padrão apenas valida e `redeploy` força a republicação na Vercel.

### Interpretar o resultado

- `id` identifica o catálogo pelo SHA-256. `uploaded` conta os objetos de conteúdo enviados e exclui o catálogo e o apontador.
- `changed: true` indica que a versão ativa mudou. Alterar apenas metadados pode atualizar o catálogo com zero objetos de conteúdo enviados.
- `changed: false` e `uploaded: 0` indicam que o catálogo já era idêntico. É o resultado esperado ao mudar apenas `project/` ou repetir a publicação do mesmo acervo. Se você esperava ver um capítulo novo, confira se ele entrou no commit e está diretamente na pasta do idioma.
- Se a publicação falhar, confira a etapa e o commit mais recente da `main`. Corrija o problema e publique a revisão atual. Para reprocessá-la sem outro commit, use **Run workflow** na `main` ou `gh workflow run acervo.yml --ref main` com o GitHub CLI autenticado.

## Manutenção e privacidade

Mantenha os dois repositórios privados. No bucket `margem-library`, mantenha `r2.dev` desativado e não associe domínios públicos. A [configuração do leitor](https://github.com/caranguejo-mg/books#configura%C3%A7%C3%A3o-de-produ%C3%A7%C3%A3o) descreve as permissões de cada serviço.

- O [workflow](.github/workflows/acervo.yml) usa `READER_READ_KEY` para ler o repositório do site. `READER_REVISION` fixa o SHA do leitor, do validador e do publicador. Atualize essa revisão ao adotar mudanças nesses componentes.
- O GitHub Actions usa as variáveis `R2_ENDPOINT` e `R2_BUCKET` e os secrets `R2_ACCESS_KEY_ID` e `R2_SECRET_ACCESS_KEY` do publicador, com **Object Read & Write** somente neste bucket. Configure `R2_BUCKET` por último. Sem ela, a publicação é pulada. A Vercel usa outro par, com **Object Read only**. A [tabela de acessos](https://github.com/caranguejo-mg/books/blob/main/docs/operacao.md#quem-tem-acesso-a-quê) identifica cada consumidor.

### Planejamento e escrita

**Antes de criar ou revisar um livro**, leia o [padrão de didática e profundidade](docs/didatica.md). Para C# e .NET consulte a [fila aprovada dos volumes 12 a 24](docs/colecao-dotnet.md), o [roteiro de validação](docs/validacao.md) e a [auditoria dos estudos de caso](docs/auditoria-estudos.md). A trilha de fundamentos começa por Sonda, seguida por Radar e Escala. Consulte o andamento em [Coleção de C# e .NET](docs/colecao-dotnet.md).

### Projetos de referência

[eShopOnWeb](books/csharp/eshop-on-web/project/) e [MyMeetings](books/csharp/mymeetings/project/) foram importados dos commits locais `8ad2c7e` e `195a276`, respectivamente. As licenças estão nas pastas dos projetos. Os clones de origem preservam as alterações locais externas a esses commits.

Execute os comandos de cada projeto na própria pasta. Mudanças em qualquer parte de um livro de C# com projeto, inclusive no texto e nos anexos, selecionam os testes daquele livro. A opção manual **Testar todos os projetos de C# e .NET** inclui toda a coleção. Na `main` a execução manual pode publicar.
