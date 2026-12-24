# 11. Login, sessão e fusão do carrinho

## Mapa do capítulo

- Validar a senha de uma conta confirmada e emitir um cookie de sessão.
- Distinguir a identidade autenticada do identificador de visitante.
- Somar as quantidades dos dois carrinhos numa única transação e limpar a origem depois de gravar.
- Conferir o login, a persistência do carrinho da conta e o que ocorre ao sair.

## Escolha o dono com uma evidência do servidor

Ana tem duas canecas numa sessão anterior da conta. Em outra visita, ainda anônima, ela põe mais duas antes de entrar. A pergunta é qual estado deve aparecer depois do login. Vamos combinar as quantidades e guardar quatro canecas no carrinho da conta. Se ela sair, a conta conserva esse estado no PostgreSQL. O navegador sem sessão volta a ler como visitante.

O cookie `shop.guest` só aponta para uma visita. `shop.session` contém um ticket protegido pelo Data Protection. O middleware de autenticação lê esse ticket, valida sua vida útil e disponibiliza um `ClaimsPrincipal` à requisição. A aplicação tira o identificador do comprador de `NameIdentifier` e dá prioridade a ele ao escolher o carrinho. Uma requisição não precisa enviar o ID da conta no corpo. Essa escolha evita confiar num identificador de dono fornecido pelo formulário. [Autenticação por cookie no ASP.NET Core](https://learn.microsoft.com/en-us/aspnet/core/security/authentication/cookie?view=aspnetcore-10.0)

## Instale o login e acompanhe o ciclo da sessão

Continue na loja do capítulo 10 e baixe o próximo anexo. A estrutura de armazenamento dos dois carrinhos e a conta já existem. Neste capítulo as mudanças ficam nas operações de sessão e de transferência. [Arquivos do capítulo 11](arquivos/eshop-capitulo-11.tar.gz)

```bash
archive="$HOME/Downloads/eshop-capitulo-11.tar.gz"
./m listar "$archive"
./m aplicar "$archive"
./m refresh
```

No `Program.cs`, `AddSignInManager` liga o fluxo de verificação de senha ao Identity. `AddAuthentication` configura o esquema de aplicação. Na pipeline, `UseAuthentication` identifica a pessoa antes de `UseAuthorization` decidir se ela pode entrar numa rota. `AddIdentityCookies` registra os esquemas que o `SignInManager` usa.

`PasswordSignInAsync` pode falhar por conta indisponível, senha incorreta, e-mail não confirmado ou bloqueio por tentativas. O formulário dá uma mensagem genérica de login inválido. A implementação também verifica a senha contra um hash fictício quando não encontra a conta. Isso aproxima o custo de verificar uma senha nas duas situações. O limite de tentativas por conta e o limite de requisições no servidor têm alcances diferentes.

O ticket da sessão tem janela de oito horas e renovação deslizante. Quando chega uma requisição elegível, o middleware pode renovar a janela. Como o login deste laboratório usa `isPersistent: false`, o cookie de aplicação fica como cookie de sessão do navegador. O banco conserva o carrinho independentemente da duração do cookie. O `SecurityStamp` representa um estado que pode invalidar tickets e é revalidado periodicamente. Sair apaga o cookie deste navegador. Alterar a senha pelo fluxo de recuperação deixa o Identity cuidar da invalidação de tickets pela política do stamp.

O formulário também pode pedir recuperação de senha. Assim como na confirmação, a loja envia um link com um token próprio para aquele fim. Abrir o link mostra o formulário da nova senha. Confirmar o formulário consome o token. A sessão deve ser aberta com a nova senha numa operação de login separada.

## Defina a política de fusão

Em `ShoppingSession.cs`, a ordem de preferência fica explícita.

```csharp
if (Buyer(context) is { } id) return Account(id);
if (Guest(context) is { } existing) return existing;
```

`Shopping.MergeGuest` começa a transação e bloqueia as duas chaves, primeiro a da conta e depois a do visitante. Então carrega os carrinhos. Para cada produto em comum, soma a quantidade até o limite de `20`. Para um produto presente só no visitante, copia a linha enquanto o destino tiver menos de 50 produtos distintos. A ordem pelo ID torna a preferência previsível quando não há espaço para tudo.

E se Ana entrar enquanto a primeira adição ainda está a caminho? A loja pode identificar a visita apenas depois de receber o cookie na resposta. Em `conta.tsx`, localize `waitForCartWrites` antes de enviar o login. Ele espera as gravações iniciadas nesta página para que a fusão encontre o carrinho. Se uma adição falhar, confira o que de fato entrou na conta.

```csharp
await TransactionLock.Acquire(db, owner, ct);
await TransactionLock.Acquire(db, guestOwner, ct);
var guest = await LoadCart(guestOwner, ct);
if (guest is null) return;
```

| Antes do login | Depois da fusão |
| --- | --- |
| Duas canecas na conta e duas no visitante | Quatro canecas na conta. |
| Dezoito unidades na conta e cinco no visitante | Vinte unidades na conta, conforme o limite da linha. |
| Produto só no visitante, com espaço no destino | O produto é acrescentado ao destino. |
| A linha resultante supera o saldo atual | A próxima leitura marca a quantidade como indisponível. Nenhuma reserva é gravada nessa etapa. |

O serviço grava o resultado e remove o carrinho de origem na mesma transação. Se a escrita falhar, uma parte não fica gravada sozinha. Se outra tentativa da mesma fusão chegar depois de a origem ser removida, ela já não tem linhas para acrescentar. Isso é o efeito que queremos preservar nas repetições da mesma transferência. Após o commit, `CompleteLogin` limpa o cookie de visitante. Se a fusão falhar, o handler cancela a sessão que estava abrindo e propaga a falha, preservando a possibilidade de tentar de novo.

Compare com uma agenda que permite salvar rascunhos sem conta. Seria possível copiar só o rascunho mais recente, manter ambos ou pedir que a pessoa escolha. A transação protege a decisão escolhida. A regra de como dois estados viram um continua sendo da aplicação.

## Exercícios

### 1. Conte o que foi fundido

Imagine duas canecas na conta e duas na visita anônima. Escreva o total depois do primeiro login e depois de sair e entrar novamente. Que informação teria de sobreviver indevidamente para aparecerem seis canecas? Em `Shopping.MergeGuest`, acompanhe `db.Carts.Remove(guest)` até a confirmação da transação. Somar as linhas e consumir a origem precisam ter o mesmo destino. Caso contrário, repetir a entrada poderia somar a mesma visita duas vezes.

1. Entre com a conta confirmada do capítulo 10. Adicione a caneca e deixe a quantidade em `2`.
2. Saia e, como visitante, adicione a mesma caneca duas vezes.
3. Entre novamente. Abra **Carrinho** e confira a quantidade `4`. Recarregue e confira mais uma vez.
4. Saia da conta. A janela passa a mostrar o carrinho anônimo vazio. Entre de novo e confira que o carrinho da conta ainda existe.

Essa sequência usa primeiro a sessão autenticada, depois o cookie visitante e por fim as duas informações durante o login. Se a quantidade virar `6` depois de repetir o login sem novas compras anônimas, a origem foi reaproveitada indevidamente. O servidor precisa consumir a origem uma vez.

### 2. Compare o estado antes e depois de confirmar

O cenário automatizado cria uma conta nova, tenta entrar cedo e espera `401`. Ele abre o link no Mailpit, entra, monta os dois carrinhos e verifica que o antigo cookie de visitante agora aponta para um carrinho vazio. Também confere que o cookie de sessão tem `HttpOnly`.

```bash
docker compose -f compose.yaml -f compose.browser.yaml run --rm --no-deps browser \
  node node_modules/@playwright/test/cli.js test chapter11.spec.ts
```

### 3. Distinga as duas falhas de login mais comuns

Explique como você investigaria estes relatos. Na primeira tentativa, o formulário retorna erro e `GET /api/account/session` mostra `signedIn: false`. Na segunda, a conta entra, mas o catálogo continua indicando falta de estoque. A primeira investigação começa na confirmação, nas credenciais e no bloqueio. A segunda começa nas quantidades do carrinho e no saldo atual. Uma sessão válida responde apenas à pergunta sobre a identidade.

## Confira e guarde

A sessão e o carrinho da conta já funcionam por cookie. Guarde os arquivos e o contrato atualizado. O próximo capítulo acrescenta uma autorização que exige duas evidências na mesma requisição, o papel de administração e a verificação por segundo fator.

[Voltar ao capítulo 10](10%20-%20Conta%20e%20confirmacao%20por%20email.md) · [Sumário](Sum%C3%A1rio.md) · [Próximo capítulo · Administração com MFA](12%20-%20Administracao%20com%20MFA.md)
