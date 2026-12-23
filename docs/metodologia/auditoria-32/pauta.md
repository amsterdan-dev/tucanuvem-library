# Pauta · APIs REST com ASP.NET Core

## O que mudou ao seguir o livro

No controle de `bacbdbf` um estudante independente partiu de pasta vazia e percorreu os 16 capítulos. A criação do chamado e os testes passaram em memória nas duas implementações. A edição de Ana se perdeu antes da precondição. Depois, o mesmo roteiro produziu um sucesso, um conflito de versão e uma leitura que preservou o vencedor. Os **31 arquivos ensinados coincidiram byte a byte** com os da referência antes da correção. Os sete arquivos privados restantes são documentação, licença e ferramentas editoriais.

Mesmo assim, o capítulo 16 falhou. O SDK do ambiente de desenvolvimento gravou os caminhos do próprio cache em `obj/project.assets.json`. A imagem fez a restauração em outro diretório. Quando a cópia de `src` trouxe `obj` de volta, o projeto passou a procurar o pacote OpenAPI no lugar anterior. Resultado observado em `publish --no-restore`, `NETSDK1064`. O diretório limpo da automação não tinha essa saída intermediária. No controle, excluir `bin` e `obj` bastou para a imagem funcionar e a edição sobreviver ao reinício.

No texto revisto, o contexto aceita só os arquivos necessários e `COPY` seleciona os fontes do projeto. Mantivemos os artefatos de compilação e publicamos a imagem de teste local. A segunda reconstrução voltou temporariamente aos dois arquivos Docker antigos e reproduziu o erro sem mudar um fonte C#.

## A mesma entrada em quatro combinações

Usamos as duas implementações dos endpoints, primeiro em memória e depois com PostgreSQL. Empregamos uma etiqueta válida para editar. O JSON continha o caractere de código zero entre duas letras.

| Configuração | Antes no POST e no PUT | Depois |
| --- | --- | --- |
| Minimal e MVC em memória | 201 e 204 | 422 nos dois |
| Minimal e MVC com banco | 500 e 500, com 22021 no banco | 422 nos dois |

O capítulo 5 situa o problema no momento em que o cliente ainda pode corrigir o título. A conferência exige que só o campo de título seja apontado. Com banco, verificamos também a ausência de ficha adicional e a preservação da edição e da etiqueta. O teste do capítulo 14 ligou o `500` observado pelo cliente ao `200` registrado pelo servidor antes de o manipulador de exceção atuar. A mensagem agora explicita o instante da observação.

## Contraprovas

- Em uma cópia temporária de `PgTickets`, comparamos apenas o título. Reapresentar a chave com outra prioridade devolveu `201` em vez do `409` exigido. Restaurada a comparação de ambos os campos, a segunda rodada passou. O SQL mostrou uma ficha inicial, duas criações, duas chaves distintas e uma ficha fechada ao fim das duas rodadas. As duas instâncias concordaram sobre o vencedor da edição. Após conflitos e repetições, o recibo continuou sendo o inicial e a ficha manteve a edição.
- O acesso anônimo ao encerramento é recusado nas duas instâncias em `Production`. Só o processo temporário dentro do container de testes em `Development` emite a identidade de laboratório. O encerramento autorizado respondeu `204` duas vezes, com uma única troca de etiqueta. A validação usa o mesmo PostgreSQL descartável. Não representa uma integração com emissor externo. A contraprova independente removeu apenas a condição `AND NOT closed` de `Close`. A chamada repetida devolveu sucesso e a prova parou exatamente na segunda troca de versão. A implementação correta foi reposta.

## Alcance

Na segunda montagem, os 31 arquivos ensinados coincidiram com a edição corrigida. A execução partiu dos capítulos, com substituições aplicadas em ordem. O teste com NUL apontou só o título. O valor `A0B` com um algarismo foi aceito. O diagnóstico do `500` com o mesmo identificador e a recusa de quem tentou repetir a chave com dados diferentes foram reproduzidos nos capítulos correspondentes.

A referência passou na montagem e nos testes das 16 etapas em Docker. Depois da correção do contexto, repetimos a compilação da imagem com os artefatos da bancada, a disputa, os conflitos de chave e os encerramentos no banco. O leitor passou nos 32 testes. Na prévia abrimos as 17 páginas e verificamos dois recursos, 232 blocos, 62 links internos e 16 cópias por teclado em cada apresentação. A revisão é assistida por agentes e não mede a compreensão de um aluno humano.

**Entrega confirmada.** [Acervo 07440d7](https://github.com/caranguejo-mg/tucanuvem-library/actions/runs/50561795350) · [Leitura pública](https://tucanuvem.up.railway.app/livros/apis-rest-com-asp-net-core-1-edicao-2026-12-17/pt-br/sumario). 17 páginas 2 recursos e 2 rotas 404 confirmados. Catálogo `c5997d80bd5fcef9db51f5b003703a1664c8d9c30b1e2b597101963293b2b94d`. 7 objetos enviados, 6 páginas indexadas, 31 edições reutilizadas.
