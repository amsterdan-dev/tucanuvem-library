# Grade Onze · reconstrução da primeira amostra

**23 de dezembro de 2026 · Parte 1 de 8 · Capítulos 01 e 02 de 48 · Rascunho local**

[Aprovação do plano](aprovacao-v004.md) · [Roteiro aprovado](versoes/v004/roteiro.md#cap-01) · Sumário da amostra (`books/architecture/grade-onze/pt-br/Sumário.md`) · Receita do laboratório (`books/architecture/grade-onze/project/README.md`)

## O que a leitora já consegue provar

| Oficina | Antes de rodar | Como conferir e retomar |
| --- | --- | --- |
| 01 · Quem ficou sem camisa? (`books/architecture/grade-onze/pt-br/01 - Quem ficou sem camisa.md`) | Prever o efeito de três devoluções de R$ 100. Localizar o erro de liberar uma proposta contando apenas o total. | O mínimo distingue 15/9 de 14/10. Um desconto preserva 15/10. Guardar a ficha, explicar por que um meião não repõe um calção e abrir a bancada. O primeiro estado contém a ficha e o atalho. |
| 02 · Uma pasta vazia e um nome na vitrine (`books/architecture/grade-onze/pt-br/02 - Uma pasta vazia e um nome na vitrine.md`) | Prever o nome visível, a recusa de um nome vazio, o limite de 80 caracteres e o efeito de uma tabulação na borda. | Montar o ambiente em Docker, fazer os testes falharem, corrigir a regra e repetir em outro contêiner. Conferir o estado de nove arquivos pela etiqueta `cap-02`. |

Para revisar a didática, experimente resolver as fichas antes de abrir o segundo capítulo. Aponte a primeira passagem em que uma decisão, uma saída ou um comando parecer depender de informação externa. A conferência mecânica de arquivos não mede a autonomia de uma pessoa.

## O que foi executado

1. **Reconstrução.** O ensaio leu 14 blocos com caminho e operação, comparou os estados intermediários à referência e montou nove arquivos em diretório vazio. Os blocos de terminal do texto não são executados automaticamente. O ensaio paralelo da bancada usou uma pasta com espaço no nome, Git local em Docker, a base vazia, o ramo `codex/parte-01` e as duas etiquetas de estudo. Nenhum desses commits pertence aos repositórios de trabalho.
2. **Falhas discriminantes.** A coleta sem o módulo terminou com status 2. Com a função que só apara as bordas, um teste falhou e um passou. Ao acrescentar o limite apareceram duas falhas e um acerto. O primeiro conserto fez três casos passarem. Os quatro novos casos de Unicode falharam. A regra final passou nos sete. A implementação de `public_name` confere com a da [revisão aprovada](https://github.com/caranguejo-mg/grade-onze/blob/f3c154eccfc90185f6447f68099c81029f7f4c8e/api/src/marketplace/modules/platform/domain/store.py).
3. **Dois defeitos controlados.** Na cópia do capítulo, trocar `<= 80` por `< 80` fez a conferência parar no bloco 12 com indicação do arquivo. Na implementação reconstruída, consultar o texto já aparado deixou passar a tabulação e fez um dos sete casos falhar. Restaurar a entrada correta recuperou o resultado. Encerrar e recriar o ambiente manteve os sete casos verdes.
4. **Correção do laboratório.** A pasta temporária do contêiner editorial impediu executar o atalho diretamente. O ensaio chama o Bash e confere as permissões do arquivo em separado. A oficina de uso real executou `./m` diretamente na pasta de estudo. A imagem usa Python 3.15.3, uv 0.14.0 e pytest 9.2.0. A primeira construção requer acesso às imagens e aos pacotes. O teste editorial trabalha sem rede.
5. **Leitor e acervo.** A seleção passou a reconhecer Arquitetura, manteve a seleção dos livros de C# e recusou nomes ambíguos. O acervo conferiu 35 projetos com sumário, dos quais 34 estão no catálogo público. O leitor local passou nos 46 testes de `./m validar --livro grade-onze`, inclusive o novo teste de seleção. A revisão fixa `f5b809f` passou nos 42 testes próprios de `npm run check`. O primeiro ensaio da suíte em ambiente restrito bloqueou subprocessos e o servidor local. A repetição com permissão para esses processos passou.
6. **Navegação.** As duas revisões do leitor omitiram o rascunho e seus arquivos. Uma cópia descartável exibiu o sumário e as duas aulas, com seis links internos conferidos. A inclusão na ordem de leitura foi ensaiada apenas na cópia. O leitor exibe Mermaid como código, por isso a edição usa a figura renderizada (`books/architecture/grade-onze/pt-br/imagens/minimo.png`) e conserva a fonte editável (`books/architecture/grade-onze/project/diagramas/minimo.mmd`). A prova visual isolada em 320 pixels usou fundos claro e escuro. A figura foi incluída após a suíte geral. Conferimos novamente a navegação, o recurso e o laboratório da amostra ilustrada.

## Limites e próxima oficina

O ensaio cobre Linux com Bash e Docker Compose. A experiência de uma leitora, o percurso nativo no Windows, a reconstrução independente dos 48 capítulos e a revisão do livro completo no celular continuam em aberto. Antes da entrega pública, conferir capa, licenças, anexos, data, ordem de leitura e a compatibilidade dos controles de publicação com Arquitetura. Nenhuma ativação, publicação, compra real ou abertura de PR foi realizada.

No [capítulo 03](versoes/v004/roteiro.md#cap-03), duas editoras começam da mesma revisão da Aurora. A próxima prova precisa recusar a segunda gravação desatualizada e uma etiqueta de outra loja, preservando o primeiro estado. Só então a sequência seguirá para a persistência. A revisão da parte 1 reúne os capítulos 01 a 09, conforme o plano aprovado.
