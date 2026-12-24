# 12. Administração do catálogo com MFA

## Mapa do capítulo

- Distinguir um login, um papel administrativo e a evidência de segundo fator na sessão atual.
- Configurar um autenticador TOTP e completar o login com um código.
- Proteger as rotas administrativas no backend e conferir `401` e `403` na prática.
- Detectar uma edição com revisão antiga e pedir que a pessoa carregue o produto atualizado.

## Escreva a regra de acesso em termos verificáveis

Agora alguém precisa ajustar o preço ou saldo de um produto. Entrar com uma conta comum permite comprar. Para administrar a vitrine exigimos o papel `CatalogAdmin` e a confirmação por MFA na sessão atual. Uma pessoa pode configurar o autenticador hoje. A próxima requisição que chegar com uma sessão criada só com senha continua sem a prova de segundo fator.

O backend verifica as duas condições na política `ManageCatalog`. `RequireAuthorization("ManageCatalog")` é aplicado ao grupo `/api/admin/catalog`, que inclui consulta e edição. A página do storefront usa o resultado dessa API para mostrar a tela adequada. A proteção continua válida se alguém chamar a URL HTTP diretamente, porque a decisão fica na API que guarda os produtos. [MFA no ASP.NET Core](https://learn.microsoft.com/en-us/aspnet/core/security/authentication/mfa?view=aspnetcore-10.0)

```csharp
builder.Services.AddAuthorization(options => options.AddPolicy("ManageCatalog",
    policy => policy.RequireRole("CatalogAdmin").RequireClaim("amr", "mfa")));
```

| Situação | Resposta esperada em `GET /api/admin/catalog` |
| --- | --- |
| Ainda sem sessão completa | `401` |
| Conta comum, mesmo com sessão válida | `403` |
| Administrador em sessão aberta só com senha | `403` |
| Administrador em sessão que completou MFA | `200` |

## Instale a etapa e promova uma conta do laboratório

Extraia o anexo na raiz da loja do capítulo 11. A tarefa de preparação promove uma conta já confirmada apenas no ambiente de desenvolvimento. Ela usa um comando local e não expõe uma rota pública de concessão de papéis. A configuração do catálogo e a estrutura de identidade do capítulo 10 já suportam esta etapa. [Arquivos do capítulo 12](arquivos/eshop-capitulo-12.tar.gz)

```bash
archive="$HOME/Downloads/eshop-capitulo-12.tar.gz"
./m listar "$archive"
./m aplicar "$archive"
./m refresh
```

| Arquivo | Responsabilidade no fluxo |
| --- | --- |
| `src/Shop.Api/Accounts/AccountMfa.cs` | Entrega e confirma a configuração TOTP, completa o login e aceita um código de recuperação válido. |
| `src/Shop.Api/Persistence/DatabaseTasks.cs` | Confirma o pré-requisito da conta, cria o papel e atribui a permissão. |
| `src/Shop.Api/Program.cs` | Configura a política e preserva a prova de MFA ao renovar o principal da sessão. |
| `src/Shop.Api/Catalog/CatalogEndpoints.cs` | Lista produtos para administração e valida escritas com uma revisão. |
| `apps/storefront/src/routes/conta.tsx` e `admin.tsx` no storefront | Apresentam o fator adicional, os códigos e o formulário de administração. |

Para o exercício manual, use uma conta de laboratório já confirmada e ajuste o e-mail do comando. Se havia uma sessão aberta, saia e entre depois da mudança do papel. A tarefa atualiza o `SecurityStamp` quando a promoção é feita, e os claims do novo ticket refletem o papel atual.

```bash
admin_email=admin@example.test
docker compose exec -T -e Bootstrap__AdminEmail="$admin_email" api \
  dotnet Shop.Api.dll bootstrap-admin
```

## Siga os estados do segundo fator

A configuração de MFA começa numa sessão válida. A API pede a senha mais uma vez antes de mostrar a chave do autenticador. A chave é um segredo compartilhado. Ela pode ser representada no formato Base32 e usada numa URI `otpauth://totp/...`. No autenticador, a hora atual e o segredo produzem um código temporário. Esse método é o TOTP, sigla para Time-Based One-Time Password. Servidor e autenticador precisam estar com relógios próximos. A aplicação usa o provedor do Identity para verificar o código. Ela não precisa inventar um algoritmo de autenticação.

Quando o primeiro código é verificado, a conta é marcada como habilitada para dois fatores. O servidor devolve dez códigos de recuperação para guardar fora do navegador. Eles são usados quando a pessoa não consegue acessar o autenticador, e o Identity consome cada código aceito uma vez. Ativar o fator ainda deixa a sessão atual sem a prova de um novo login com MFA.

| Passo | O que o servidor observa |
| --- | --- |
| Senha válida de uma conta com MFA | `RequiresTwoFactor` neste login. O cookie intermediário `shop.mfa` identifica a tentativa pendente. |
| Código TOTP válido ou código de recuperação aceito | A sessão de aplicação pode ser aberta, agora com a evidência `amr=mfa`. |
| Renovação periódica do principal | O processo conserva a evidência de MFA que já existia na sessão. |
| Logout | O navegador perde os cookies de sessão correspondentes. |

Depois de completar o login, a mesma rotina do capítulo 11 pode fundir o carrinho. Fazer essa fusão no passo que só verificou a senha permitiria transferir estado antes de completar a autenticação. No frontend, a tela decide se deve pedir um código ao ler `requiresTwoFactor`. Quem toma a decisão de abrir a sessão é o backend.

Neste laboratório, os formulários de MFA e os cookies trafegam em loopback. O ambiente de implantação terá HTTPS com cookies `Secure`, chaves de proteção persistidas e seus próprios controles de acesso ao bootstrap. O armazenamento do segredo é parte da confiança do autenticador. O código de teste no anexo gera TOTP só para sua conta descartável e mantém a chave em memória.

## Evite salvar por cima de uma edição mais recente

Ana e Bruno são administradores. Cada um abre a tela quando a caneca tem revisão `R1`. Ana muda o saldo e salva. O produto fica com uma revisão nova, `R2`. Quando Bruno envia o formulário antigo, a API compara a revisão enviada com a que acabou de consultar.

Use perfis de navegador separados para testar duas contas. Duas abas do mesmo perfil compartilham a sessão. Para simular duas edições da mesma conta, duas abas bastam.

O formulário permite informar até 1.000.000 de unidades. Imagine que a loja chegue a esse limite enquanto ainda há uma reserva. A devolução de uma unidade no capítulo 16 leva o saldo a 1.000.001. O administrador pode corrigir o nome mantendo esse saldo ou reduzi-lo. Tentar aumentá-lo de novo pela edição falha. Compare o máximo no formulário com `Math.Max` na API.

```csharp
else if (product.Revision != input.Revision)
    throw HttpErrors.Conflict("O produto mudou. Recarregue antes de salvar.");
```

Entre essa comparação e o `SaveChangesAsync`, a linha ainda poderia mudar no banco. A propriedade `Revision` foi configurada como token de concorrência no capítulo 4. O EF Core usa o valor original ao preparar o `UPDATE`. Se outra escrita vencer a corrida, o comando não encontra a versão que esperava e o EF lança `DbUpdateConcurrencyException`. O handler devolve `409` também para esse caso. A interface pede que a pessoa recarregue e decida novamente sobre os dados atuais. [Concorrência otimista no EF Core](https://learn.microsoft.com/en-us/ef/core/saving/concurrency)

Essa proteção se aplica a editar disponibilidade, catálogo de cursos ou dados de uma agenda. Um usuário autorizado também pode estar com uma visão desatualizada. Permissão para escrever e compatibilidade com a versão atual são perguntas independentes.

## Exercícios

### 1. Passe da senha para uma sessão administrativa

Entre em **Conta** com o usuário promovido. Abra **Administração** e confirme que o acesso está restrito. Na conta, confirme a senha e configure um autenticador com a chave exibida. Digite o código, guarde os códigos de recuperação do laboratório e observe que ativar o fator ainda deixa a administração restrita. Saia, entre com a senha e complete o segundo passo. Agora deve aparecer **Administração do catálogo** com os produtos.

### 2. Reproduza a revisão antiga e a recuperação da conta

Os testes do anexo criam uma conta descartável em dois passos. O primeiro registra e confirma pelo Mailpit. A tarefa local então atribui o papel. O segundo teste ativa MFA, compara o acesso com e sem o segundo fator, edita um produto, envia uma revisão anterior e espera `409`. Ele restaura o saldo inicial e também verifica que um código de recuperação é aceito uma vez e rejeitado na repetição. Execute todos os comandos no mesmo terminal para que as variáveis geradas continuem disponíveis.

```bash
LAB_ADMIN_EMAIL="admin-$(./m node -p "require('node:crypto').randomBytes(6).toString('hex')")@example.test"
LAB_ADMIN_PASSWORD=$(./m node -p "require('node:crypto').randomBytes(20).toString('hex')")
export LAB_ADMIN_EMAIL LAB_ADMIN_PASSWORD

docker compose -f compose.yaml -f compose.browser.yaml run --rm --no-deps \
  -e LAB_ADMIN_EMAIL -e LAB_ADMIN_PASSWORD browser \
  node node_modules/@playwright/test/cli.js test chapter12.spec.ts --grep 'prepara'

docker compose exec -T -e Bootstrap__AdminEmail="$LAB_ADMIN_EMAIL" api \
  dotnet Shop.Api.dll bootstrap-admin

docker compose -f compose.yaml -f compose.browser.yaml run --rm --no-deps \
  -e LAB_ADMIN_EMAIL -e LAB_ADMIN_PASSWORD browser \
  node node_modules/@playwright/test/cli.js test chapter12.spec.ts --grep 'exige'
unset LAB_ADMIN_EMAIL LAB_ADMIN_PASSWORD
```

### 3. Separe autenticação, autorização e concorrência

Compare a mesma edição de um produto fictício. Comece com a linha de controle e mude uma condição de cada vez. Use o mesmo caminho de escrita com o token de proteção válido. Para testar uma revisão antiga, abra duas abas e salve uma mudança pequena na primeira antes de enviar a segunda.

| O que muda em relação ao controle | O que conferir |
| --- | --- |
| Administrador com segundo fator e versão atual | A alteração aparece ao recarregar |
| A sessão terminou | A API precisa identificar quem pediu a alteração |
| A conta não tem o papel administrativo | A identidade é conhecida, mas falta permissão |
| O administrador entrou só com a senha | A sessão ainda não tem a prova do segundo fator |
| A outra aba já gravou uma versão | A edição antiga é recusada e a primeira permanece |

Para desfazer, leia a versão mais recente e restaure o valor original com a revisão que acabou de receber. Reenviar a revisão antiga só reproduziria o conflito.

Imagine que alguém tentou editar uma sala. Em três tentativas, recebeu `401`, `403` e `409`. Identifique qual evidência falta em cada caso. O primeiro aponta para uma sessão ausente ou inválida. O segundo indica que a sessão existe, mas não cumpre a regra da operação. O terceiro indica que a pessoa passou pela autorização e precisa reconciliar a versão que tentou salvar com a versão atual.

## Confira e guarde

Encerre o laboratório com `docker compose down` para preservar o volume. Você já pode cadastrar uma conta, confirmar o e-mail, entrar, fundir o carrinho e administrar produtos com MFA. No próximo capítulo, vamos modelar o que muda quando uma intenção no carrinho vira um pedido com preço próprio.

[Voltar ao capítulo 11](11%20-%20Login%20e%20fusao%20do%20carrinho.md) · [Sumário](Sum%C3%A1rio.md) · [Próximo capítulo · O pedido guarda o preço da compra](13%20-%20Pedido%20e%20preco%20da%20compra.md)
