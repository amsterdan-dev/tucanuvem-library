# 10. Conta e confirmação por e-mail

## Mapa do capítulo

- Separar o identificador permanente da conta do cookie temporário de visita.
- Guardar usuários e hashes de senha com ASP.NET Core Identity no PostgreSQL.
- Gerar, enviar e consumir um token de confirmação no laboratório com Mailpit.
- Distinguir uma conta criada, um e-mail confirmado e uma sessão autenticada.

## Decida o que prova que a conta existe

Ana pode digitar qualquer endereço no cadastro. Digitar o endereço informa para onde o sistema enviará a confirmação. Mostrar que consegue abrir a mensagem é uma prova diferente. A loja cria um registro com `EmailConfirmed` falso e só altera esse estado quando recebe um token válido para aquele usuário. Entrar com a senha será uma operação do capítulo 11.

O ASP.NET Core Identity fornece `UserManager`, serviços de senha, tokens e armazenamento. O código da loja decide as políticas, integra o e-mail e descreve os casos de uso HTTP. A chave do usuário é um GUID que vive com a conta. O e-mail é usado como nome de usuário para o cadastro. Se ele vier a mudar, o GUID continua sendo a referência para carrinhos e pedidos. [Identity no ASP.NET Core](https://learn.microsoft.com/en-us/aspnet/core/security/authentication/identity?view=aspnetcore-10.0)

## Instale a etapa de contas

Baixe o anexo para a mesma pasta dos anteriores e extraia na raiz da loja construída no capítulo 9. Este anexo prepara o cadastro, a confirmação e o reenvio. Ele conserva o carrinho anônimo como uma fatia já utilizável. [Arquivos do capítulo 10](arquivos/eshop-capitulo-10.tar.gz)

```bash
archive="$HOME/Downloads/eshop-capitulo-10.tar.gz"
./m listar "$archive"
./m aplicar "$archive"
```

| Arquivo | O que você deve localizar |
| --- | --- |
| `src/Shop.Api/Program.cs` | Políticas de senha, confirmação obrigatória, provedor de tokens e rate limiting local. |
| `src/Shop.Api/Persistence/ShopDb.cs` | `IdentityDbContext` e `base.OnModelCreating(models)` antes do nosso mapeamento. |
| `src/Shop.Api/Accounts/AccountsEndpoints.cs` | Escreve o usuário, valida tokens e distingue reenvio de confirmação. |
| `src/Shop.Api/Accounts/AccountMailer.cs` | Monta a URL com uma origem explícita e envia o e-mail via SMTP. |
| `apps/storefront/src/routes/conta.tsx` | Apresenta o formulário e só consome o token quando a pessoa confirma. |
| `compose.yaml` | Acrescenta o Mailpit, com SMTP interno e interface local. |

`AddIdentityCore` registra os serviços de identidade sem trazer uma interface pronta. `AddEntityFrameworkStores<ShopDb>()` conecta esses serviços às tabelas que o EF Core vai criar. A política exige um e-mail único e confirmação antes do login. A senha passa pelos validadores do Identity e vai ao banco como hash com salt. A aplicação usa as funções do Identity de criar e verificar senha, em vez de extrair a senha do banco.

O limite de requisições de conta deste laboratório usa o endereço da conexão. Pelo proxy, várias visitas podem chegar ao backend pelo mesmo endereço. Essa configuração basta para observar o comportamento local. Num ambiente compartilhado, a equipe precisaria decidir quais endereços encaminhados são confiáveis, como contar tentativas por usuário e como aplicar os limites quando houver várias réplicas.

## Siga o link da tabela até a pessoa

Em `AccountsEndpoints.cs`, `Register` cria um usuário e chama a rotina de confirmação. A resposta de cadastro é genérica tanto para um e-mail novo quanto para uma duplicação reconhecida. O reenvio só envia mensagem para uma conta existente que ainda precisa confirmar. O link contém a ação, o endereço e um token protegido. O trecho abaixo é o núcleo da confirmação.

```csharp
var user = await users.FindByEmailAsync(Email(input.Email)) ?? throw InvalidToken();
Check(await users.ConfirmEmailAsync(user, Decode(input.Token)));
return new("E-mail confirmado. Você já pode entrar.");
```

`GenerateEmailConfirmationTokenAsync` cria uma prova vinculada ao usuário e ao propósito de confirmar a conta. O laboratório configura a validade do provedor em duas horas. `Base64UrlEncode` permite transportar o token na URL. A codificação é reversível. A proteção criptográfica pertence ao Identity e ao Data Protection. O volume de chaves criado no capítulo 9 permite que uma reinicialização da API continue entendendo tokens emitidos antes dela. [Confirmação de conta e recuperação de senha](https://learn.microsoft.com/en-us/aspnet/core/security/authentication/accconfirm?view=aspnetcore-10.0)

Abrir o link carrega a página. Clicar no botão envia um `POST` protegido por antiforgery. Essa separação é importante porque clientes de e-mail e seus verificadores podem abrir URLs automaticamente. Depois de confirmar, a página substitui a URL para retirar o token do endereço visível. A origem usada no link vem da configuração do backend. No storefront a política `strict-origin` limita o referrer à origem, sem o caminho nem os parâmetros. Isso conserva um sinal de origem que a proteção das server functions pode usar quando os outros cabeçalhos de origem estiverem ausentes. [Referrer-Policy](https://developer.mozilla.org/en-US/docs/Web/HTTP/Reference/Headers/Referrer-Policy)

O backend fala SMTP com `mail:1025`. O Mailpit recebe a mensagem e a mostra em `http://127.0.0.1:8026`. Endereços `@example.test` bastam no laboratório. A chamada a SMTP tem um prazo. Se o envio falhar após criar o usuário, a conta pode continuar registrada e pendente. Esse é o motivo para existir reenvio como ação própria. Mais adiante no livro, a outbox vai tratar a recuperação de outro fluxo de e-mail. [Documentação do Mailpit](https://mailpit.axllent.org/docs/)

Se `8026` já estiver ocupada no seu computador, defina outra porta local antes de subir, por exemplo `export ESHOP_MAIL_PORT=48026`. Abra o Mailpit pelo novo número. O SMTP entre os containers continua em `mail:1025`.

## Gere a migration das contas

Atualize os lockfiles do NuGet porque a aplicação ganhou o pacote de integração do Identity com EF Core. A nova migration estende a base existente com as tabelas de identidade. Gere-a uma vez, depois da migration `Carts`.

```bash
./m dotnet restore Shop.slnx --force-evaluate
./m dotnet restore Shop.slnx --locked-mode
./m shell -ec 'dotnet tool restore
  dotnet ef migrations add Accounts --project src/Shop.Api --output-dir Persistence/Migrations'
./m refresh
```

`base.OnModelCreating(models)` registra o modelo do Identity. Sem essa etapa, o EF Core deixaria de ter a configuração que descreve as tabelas de usuários, papéis e seus relacionamentos. Leia `Up` e procure `AspNetUsers` e `AspNetRoles`. As linhas em `products` e `cart_lines` ficam onde já estavam. Como o banco já contém carrinhos, esta mudança precisa preservar as linhas da visita anônima. Antes de entrar na conta, abra o carrinho no mesmo navegador e endereço do exercício anterior. Espere uma caneca, com quantidade 1. Se a lista estiver vazia, confira a origem, o cookie da visita e o volume em uso antes de atribuir a perda à mudança de esquema.

## Exercícios

### 1. Confirme uma conta por e-mail

Abra **Conta** em `http://127.0.0.1:5115/conta`. Cadastre um endereço novo em `@example.test` e uma senha de laboratório com ao menos 12 caracteres. Abra o Mailpit em `http://127.0.0.1:8026` e encontre a mensagem. Pare antes de abrir o link.

A caixa recebeu o e-mail. A loja já tem como saber se quem fez o cadastro consegue lê-lo? Faça uma previsão e procure o endereço na consulta abaixo. Anote o valor de `EmailConfirmed`.

```bash
docker compose exec -T database psql -U shop -d eshop -v ON_ERROR_STOP=1 \
  -c 'SELECT "Email", "EmailConfirmed" FROM "AspNetUsers" ORDER BY "Email";'
```

Agora abra o link e clique em **Confirmar e-mail**. Confira a mensagem de sucesso e observe o token sair da URL. Repita a consulta. Para o mesmo endereço, o valor que era `f` deve passar a `t`. Se você abriu a loja em `127.0.0.1`, mantenha esse endereço no link. O navegador guarda os cookies de `localhost` e `127.0.0.1` separadamente.

### 2. Teste a fronteira com o token inválido

O cenário automatizado tenta confirmar com um token inválido no mesmo fluxo HTTP, recebe `400` e, em seguida, abre o link real lido do Mailpit. O segundo passo muda o estado da conta. Assim o teste verifica tanto a rejeição quanto o caminho aceito.

```bash
docker compose -f compose.yaml -f compose.browser.yaml run --rm --no-deps browser \
  node node_modules/@playwright/test/cli.js test chapter10.spec.ts
```

### 3. Desenhe os estados de uma identidade

Para um sistema de inscrições, anote o que o sistema pode permitir a uma pessoa cujo endereço foi informado, validado ou autenticado por um login recente. As três situações têm evidências diferentes. Um cadastro recebido pode pedir reenvio. Um endereço confirmado pode receber comunicações da inscrição. Uma sessão autenticada pode abrir os próprios dados. Mantenha cada transição ligada à prova que o servidor realmente observou.

## Confira e guarde

Guarde a migration, os lockfiles e o cliente atualizado. Sua conta confirmada está pronta para entrar. No próximo capítulo vamos emitir a sessão, escolher o dono autenticado e transferir o carrinho que já existia.

[Voltar ao capítulo 9](09%20-%20Carrinho%20anonimo.md) · [Sumário](Sum%C3%A1rio.md) · [Próximo capítulo · Login e fusão do carrinho](11%20-%20Login%20e%20fusao%20do%20carrinho.md)
