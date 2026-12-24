# Tucanuvem · acervo

Este é o repositório público dos livros, traduções, capas, imagens, anexos e projetos da [Tucanuvem](https://tucanuvem.up.railway.app). O site fica em [`tucanuvem`](https://github.com/amsterdan-dev/tucanuvem). **Para publicar conteúdo, faça o push autorizado na `main` e siga a [entrega no volume](https://github.com/amsterdan-dev/tucanuvem/blob/main/docs/publicacao.md).**

[Adicionar um livro](#adicionar-um-livro) · [Atualizar um livro](#atualizar-um-livro) · [Restaurar um livro](#restaurar-um-livro) · [Validar e publicar](#validar-e-publicar) · [Instruções para agentes](AGENTS.md) · [Teste reversível do MyMeetings](AGENTS.md#8-teste-reversível-do-mymeetings)

[Direitos, identidade e licenças](docs/direitos/README.md) · [Inventário e guia de títulos](docs/titulos-e-capas.md) · [Modelo e conferência das capas](docs/capas/README.md) · [Coleção de C# e .NET](docs/colecao-dotnet.md)

[Plano da metodologia e progresso](docs/metodologia/plano.md) · [Didática e profundidade](docs/didatica.md) · [Validação dos projetos](docs/validacao.md)

O [manual editorial](EDITORIAL.md) orienta as novas obras. O [guia de escrita e revisão](docs/metodologia/escrita.md) traz exemplos de apresentação, capítulos, exercícios e pareceres. Consulte [decisões e retomada](docs/metodologia/memoria.md) antes de escolher o próximo trabalho.

## Biblioteca pública

A leitura é livre, sem senha. O código do site é público. Os commits, os anexos e os projetos também estão públicos no GitHub. Guarde os rascunhos localmente. A marca draft só controla a presença no leitor. Só o acervo autoral destinado à leitura pública pertence a este repositório. Use `"access": "draft"` em trabalhos locais. Ao autorizar uma publicação, confira os direitos de todas as edições, imagens e anexos e informe `"access": "public"` em `book.json`. Inclua também `"project"` com o nome do projeto. A pasta de referência `project/` não é entregue pelo leitor.

## Arquitetura e publicação

1. Quando um push na main altera `books/`, [Publicar livros na Railway](.github/workflows/entregar.yml) compara a árvore com a última versão ativa e testa os livros afetados. Uma alteração apenas em documentação externa não dispara esse fluxo.
2. Um job separado envia as fichas selecionadas e os arquivos novos ou modificados. A busca é recomposta com os trechos alterados. Exclusões saem da estante e da busca. A pasta `project/` fica fora do volume.
3. O operador verifica o pacote e a versão anterior antes da troca. Confira a [operação e a recuperação](https://github.com/amsterdan-dev/tucanuvem/blob/main/docs/operacao.md#quando-publica).

## Antes de editar

Ao criar ou atualizar um livro ou seu projeto, siga a [regra de reconstrução independente](docs/metodologia/montagem.md#regra-permanente-de-reconstrução). Confira se a edição inteira pode ser refeita a partir das páginas, inclusive quando só `project/` mudou. Registre as duas rodadas ou justifique a dispensa para uma alteração sem efeito no percurso.

**Só tem este repositório?** Faça a [conferência local da edição](AGENTS.md#conferência-local-sem-rede). A [validação completa](AGENTS.md#validação-completa) usa a revisão pública do leitor.

**Quer abrir o leitor no computador?** Use as pastas locais `tucanuvem/` para `tucanuvem` e `tucanuvem-library/` para `tucanuvem-library`. Mantenha os dois clones lado a lado, siga o [passo a passo do leitor](https://github.com/amsterdan-dev/tucanuvem/blob/main/docs/primeiros-passos.md) e abra a estante sem senha. Para instalar as dependências do leitor a partir desta pasta, use `npm --prefix ../tucanuvem ci`. A edição e a validação local dispensam acesso à Railway.

```text
pasta-de-trabalho/
├── books/                    código do leitor e package.json
└── tucanuvem-library/           execute aqui os comandos deste guia
    └── books/                categorias e livros
```

Na raiz de `tucanuvem-library`, confira `git status -sb`. Se houver trabalho em andamento, preserve-o antes de trocar de branch ou restaurar arquivos. Continue quando não houver alterações pendentes.

```sh
git switch main
git pull --ff-only origin main
```

## Adicionar um livro

### 1. Escolha a categoria e crie a pasta

A coleção em produção é [C# e .NET](books/csharp/). O leitor também reconhece Go (`go`), Arquitetura (`architecture`), Infraestrutura (`infrastructure`), IA (`ai`) e Banco de Dados (`databases`). Para aceitar uma nova categoria ou outro idioma, [publique o leitor compatível e aguarde o deploy](https://github.com/amsterdan-dev/tucanuvem/blob/main/docs/desenvolvimento.md#compatibilidade) antes de incluir o conteúdo.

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

> **Licenças.** Texto original de Amsterdan Vasconcelos, publicado pela Tucanuvem sob [CC BY-NC-ND 4.0](https://creativecommons.org/licenses/by-nc-nd/4.0/deed.pt-br). Código próprio dos exemplos e do projeto sob [licença MIT](https://tucanuvem.up.railway.app/codigo-mit.txt). Capas e ilustrações próprias têm direitos reservados. Materiais de terceiros seguem seus próprios termos. Veja [como compartilhar](https://tucanuvem.up.railway.app/termos).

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
| `project/` | Código de trabalho público ao lado das pastas de idioma. Fica fora do volume. |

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

Em ambos os casos, siga para [Validar e publicar](#validar-e-publicar). A restauração cria um novo commit e preserva o histórico. Evite force push, alterações manuais em `active` e exclusão de objetos do volume.

## Validar e publicar

1. Confira os arquivos selecionados. A última linha abaixo usa o leitor vizinho. Se ele estiver ausente ou em outra revisão, siga as [alternativas de validação](AGENTS.md#validação-completa).

   ```sh
   git status -sb
   git diff --cached --stat
   git diff --cached --check
   git diff --cached
   npm --prefix ../tucanuvem run check
   ```

   A validação lê os arquivos do disco, inclusive alterações ainda não selecionadas para o commit. Confira se todos os capítulos e recursos necessários entraram no Git. Para pré-visualizar, execute `npm --prefix ../tucanuvem run dev` e abra [a Tucanuvem local](http://127.0.0.1:3000). Reinicie o servidor ao mudar a estrutura, os metadados ou o sumário.

2. Com os testes aprovados, adapte a mensagem à operação e envie a mudança. Prefira um commit por alteração que possa precisar de reversão independente.

   ```sh
   git commit -m "Corrige o sumário do MyMeetings"
   git push origin main
   ```

3. Confira o SHA e o resultado em [Actions](https://github.com/amsterdan-dev/tucanuvem-library/actions/workflows/entregar.yml). Teste a página, a busca e os recursos atualizados.

### Quando a publicação é pulada

Sem mudança desde a última ativação, a entrega é pulada. **Run workflow** com a verificação marcada testa a conexão. Desmarque para publicar alterações pendentes. A validação geral em `acervo.yml` continua manual.

### Interpretar o resultado

O `id` identifica o catálogo pelo SHA-256. A preparação deixa o serviço inalterado. A ativação informa `anterior`, `ativa` e `gravados`. Confirme o ID no destino e a leitura do conteúdo. Em caso de divergência, reveja a revisão do leitor, o estado da `main` e a versão ativa.

## Manutenção e privacidade

Mantenha as credenciais e os pacotes operacionais fora do Git. O GitHub preserva os originais enviados. Para recuperar o volume, reconstrua a edição a partir dos commits aprovados. A [configuração do leitor](https://github.com/amsterdan-dev/tucanuvem/blob/main/docs/publicacao.md) descreve as permissões de cada serviço. O [workflow do acervo](.github/workflows/acervo.yml) só valida por solicitação manual. A [manutenção de versões e contratos](docs/metodologia/modernidade/README.md) é semanal e também pode ser acionada manualmente ou por alterações nos arquivos da verificação. A cada execução, o [resolvedor](.github/revisao-leitor.mjs) identifica o commit da main oficial do leitor. A entrega fixa a revisão em produção nos testes e no envio. Se o SHA da Railway divergir da main, o resolvedor só aceita um ancestral da main com diferenças restritas a documentação e testes ignorados no deploy. Se o deploy estiver em andamento, aguarde e repita a entrega. Para consultar o SHA, rode `node .github/revisao-leitor.mjs`.

### Planejamento e escrita

**Antes de criar ou revisar um livro**, leia o [padrão de didática e profundidade](docs/didatica.md). Para C# e .NET consulte a [fila aprovada dos volumes 12 a 24](docs/colecao-dotnet.md), o [roteiro de validação](docs/validacao.md) e a [auditoria dos estudos de caso](docs/auditoria-estudos.md). A trilha de fundamentos começa por Sonda, seguida por Radar e Escala. Consulte o andamento em [Coleção de C# e .NET](docs/colecao-dotnet.md).

### Projetos de referência

[eShopOnWeb](books/csharp/eshop-on-web/project/) e [MyMeetings](books/csharp/mymeetings/project/) foram importados dos commits locais `8ad2c7e` e `195a276`, respectivamente. As licenças estão nas pastas dos projetos. Os clones de origem preservam as alterações locais externas a esses commits.

Execute os comandos de cada projeto na própria pasta. Mudanças em qualquer parte de um livro de C# com projeto, inclusive no texto e nos anexos, selecionam os testes daquele livro. A opção manual **Testar todos os projetos de C# e .NET** inclui toda a coleção. A execução manual só valida.
