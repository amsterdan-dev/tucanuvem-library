# Acervo da Margem

Este repositório é privado. Contém os arquivos de leitura e os projetos de referência. O [leitor da Margem](https://github.com/caranguejo-mg/books) fica em outro repositório privado.

## Estudar e editar

Em `books/`, cada categoria tem sua ordem de leitura e cada livro tem uma pasta. Por exemplo, abra [MyMeetings](books/csharp/mymeetings/) no Zed.

- `book.json` define nome, edição e data. Juntos, esses campos formam a URL do livro. Mantenha-os ao corrigir uma edição existente.
- `pt-br/` e `en/` contêm `Sumário.md`, os capítulos e suas respectivas pastas `imagens/` e `arquivos/`. Preserve os nomes dos Markdown para manter links salvos. Use links relativos entre arquivos.
- `project/` contém código de trabalho, quando disponível. A versão que o leitor reproduz capítulo a capítulo continua nos anexos. Só atualize um anexo quando o texto e os exercícios também estiverem prontos.

Os projetos de referência foram importados dos commits locais [eShopOnWeb](books/csharp/eshop-on-web/project/) (`8ad2c7e`) e [MyMeetings](books/csharp/mymeetings/project/) (`195a276`). As licenças originais estão nas respectivas pastas. Execute os comandos de cada projeto dentro da sua própria pasta. As alterações locais fora desses commits continuam nos clones de origem.

## Conferir uma edição

Mantenha o leitor e `margem-library` em pastas vizinhas. Na pasta do leitor, com Node 26, instale as dependências com `npm ci` e execute `npm run check`. Para pré-visualizar, configure a senha e a chave de sessão no leitor e rode `npm run dev`. Cada edição precisa de sumário e ao menos um capítulo.

## Publicar

Faça push na `main` deste repositório. A ação **Validar e publicar acervo** testa as páginas com uma revisão fixa do leitor. Ao atualizar o formato do catálogo ou o validador, atualize também `READER_REVISION` em [acervo.yml](.github/workflows/acervo.yml). Alterações no código de trabalho executam os testes dos projetos correspondentes. A execução manual também pode testar ambos. Pull requests só validam.

A CI usa `READER_READ_KEY` para o checkout de leitura do site. A publicação usa as variáveis `R2_ENDPOINT` e `R2_BUCKET` e o secret `R2_GATEWAY_TOKEN` de publicação. O endereço aponta para o Worker autenticado que acessa o bucket privado. O Worker aceita apenas os caminhos de leitura e publicação do catálogo e recusa exclusões. Configure `R2_BUCKET` por último. Sem essa variável, o workflow apenas valida. A Vercel tem um valor independente para `R2_GATEWAY_TOKEN`, só de leitura. O Worker mantém apenas os hashes das duas chaves.

A publicação envia arquivos novos por hash e atualiza o índice ativo no fim. As pastas de trabalho dos projetos ficam apenas no Git. Se o conteúdo do catálogo for idêntico, a publicação não regrava nada. Em uma instância ativa, aguarde até 15 segundos e recarregue a página. Para restaurar o conteúdo, reverta o commit na main. A CI publica a versão corrigida sem novo deploy do leitor.
