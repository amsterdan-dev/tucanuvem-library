# 3. Um pedido feito em meu nome

Bia abre o painel em uma aba e uma página de treinamento em outra. O navegador sabe anexar credenciais. Como o balcão distingue uma ação iniciada pelo seu formulário de um pedido que chegou com um cookie válido por conveniência do navegador?

Antes de procurar uma opção de configuração, separe duas perguntas. A primeira é se o servidor deve realizar a ação. A segunda é se um script em outra origem poderá ler a resposta. O erro mais caro é dar à segunda resposta o poder de decidir a primeira.

## Uma ficha antes da alteração

CSRF é a falsificação de uma requisição entre sites aproveitando credenciais que o navegador pode anexar automaticamente. As condições variam com o método, o tipo de conteúdo, a origem e as regras de cookies. Em nosso caso o JSON e `SameSite.Strict` já restringem cenários. Vamos impor ainda uma regra explícita a cada operação que muda o estado.

Releia `aulas/02/Identidade.cs`, agora em `Login` e `Origem`. Em `aulas/03/Program.cs` acrescente a ação de confirmação conforme o arquivo desta etapa.

```csharp
app.MapPost("/confirmar", () => Results.NoContent())
    .RequireAuthorization().AddEndpointFilter(Identidade.Origem);
```

Percorra o trajeto.

1. O cliente pede `GET /ficha`. `GetAndStoreTokens` cuida do cookie de antifalsificação e devolve um token de requisição. Guardamos esse valor só na memória do cliente.
2. O login envia o token no cabeçalho `X-Cofre`. O filtro chama `IsRequestValidAsync` antes de seguir até o manipulador. Uma combinação inválida termina em 400. A senha correta sozinha não corrige uma ficha ausente.
3. A entrada altera a identidade. O cliente busca outra ficha. Um token emitido para a sessão anônima pode deixar de servir depois da autenticação.
4. Em `/confirmar` o servidor deve reconhecer a pessoa e validar a combinação. A ação responde 204 e não grava documentos. Assim investigamos a defesa sem ter de apagar dados a cada tentativa.

O [guia de antifalsificação](https://learn.microsoft.com/en-us/aspnet/core/security/anti-request-forgery?view=aspnetcore-10.0) explica essa associação. Se uma API aceitar apenas credenciais adicionadas explicitamente pelo cliente, reavalie o caminho das credenciais antes de copiar o mecanismo. Scripts já executados na própria origem continuam uma preocupação. O filtro também não garante que uma ação só será executada uma vez.

## O que o navegador tem licença para ler

Duas páginas na mesma máquina podem ter origens diferentes. Esquema, nome do host e porta contam. Em `AddCors` permitimos apenas `https://painel.exemplo.test`, leitura por GET e credenciais. O painel e o endereço de teste são fictícios. Escolha origens confiáveis com cuidado. Autorizar leitura com credenciais pode abrir a uma origem inclusive uma resposta que carrega dados da sessão.

`UseCors` vem antes de autenticação e autorização no encadeamento desta etapa. O mecanismo CORS acrescenta cabeçalhos que o navegador interpreta. Em certos pedidos o navegador consulta antes o servidor com `OPTIONS`, a negociação conhecida como preflight. Em outros, ele pode enviar a requisição diretamente e só depois impedir a leitura da resposta. Consulte a [política de origens do ASP.NET Core](https://learn.microsoft.com/en-us/aspnet/core/security/cors?view=aspnetcore-10.0).

Preveja os dois resultados abaixo antes da execução.

| Chamada de Ana | Estado esperado no servidor | Informação a conferir |
| --- | --- | --- |
| Confirmar com a ficha de Bia | Recusa | O filtro não prossegue |
| Ler seu nome com origem diferente | A sessão continua válida | O cabeçalho de permissão falta |

```bash
docker compose run --rm -T dev bash montar 03 aula
```

Pelo atalho, `./m aula 03` executa a mesma prova. Procure `OK 03 · CSRF e duas origens` e saída zero.

O cliente de bancada vê o corpo das duas leituras. Ele envia `Origin` e inspeciona `Access-Control-Allow-Origin` sem impor regras de navegador. Para a origem permitida, confira o valor exato. Para a outra, confira a ausência. Isso prova a configuração de resposta no GET. Faltam a política efetiva de um navegador, o envio real entre sites e a negociação de outros métodos.

## Oficina de origem

No `Program.cs` da aula 03, implemente mais uma linha da matriz. Reutilize o cliente de Bia com sua ficha autenticada para chamar `/confirmar`. Só depois troque a ficha pela de Ana. Preserve o cliente, o verbo e o endereço. Antes de escrever os dois resultados esperados, preveja em qual chamada o servidor deve aceitar a confirmação. Dê nomes diferentes aos casos para conseguir distingui-los quando um falhar. Coloque estas linhas depois da chamada “confirmacao” e confira sua versão.

```csharp
await Http(bia, "POST", "/confirmar", 204, "bia confirma", token: tb);
await Http(bia, "POST", "/confirmar", 400, "bia com outra ficha", token: ta);
```

Repita a prova. O novo controle impede uma explicação alternativa para os resultados anteriores. Uma configuração que rejeitasse todas as fichas de Bia teria passado pelo caso em que só Ana confirma.

## Quando o nome do caso mente

Execute `./m erro 03`. O caso chamado “ficha trocada” passa a usar a ficha da própria Ana. A asserção deve relatar `regra ficha trocada esperado 400 obtido 204`. Compare os argumentos `ta` e `tb`. Refaça com `./m aula 03`. Um nome convincente no teste não garante que os clientes tenham sido separados.

Um parceiro pede permissão para mostrar o saldo dos próprios usuários e para confirmar uma transferência. Você abriria as duas operações com a mesma regra de origem? Pense primeiro no que um integrador de servidor consegue fazer sem navegador.

**Comentário.** Defina credenciais e escopos da integração, autorize a conta de destino e mantenha cada mudança de estado protegida conforme o modo de autenticação. Para o navegador, configure só as origens necessárias. Um integrador direto nunca precisou da permissão do navegador para enviar HTTP. Agora que a origem do pedido está mais bem definida, resta saber quais palavras o pedido pode trazer.

---

[Quem voltou com o cookie](02%20-%20Quem%20voltou%20com%20o%20cookie.md) · [Sumário](Sum%C3%A1rio.md) · [Um recibo de mil e vinte e quatro bytes](04%20-%20Um%20recibo%20de%20mil%20e%20vinte%20e%20quatro%20bytes.md)
