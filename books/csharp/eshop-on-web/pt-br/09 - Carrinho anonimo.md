# 9. Carrinho anônimo e estado no servidor

## Mapa do capítulo

- Dar um identificador a uma visita que ainda não tem conta.
- Gravar linhas de carrinho no PostgreSQL e decidir o que fazer com quantidade zero, disponibilidade e total.
- Fazer uma alteração pela vitrine na mesma origem, com cookie e proteção antiforgery.
- Verificar que recarregar conserva o carrinho e abrir outra sessão mantém os dois carrinhos separados.

## Defina o que significa adicionar

Ana encontra a última caneca e clica em **Adicionar ao carrinho**. Bruno ainda pode encontrar a mesma caneca. O carrinho guarda uma intenção, com produto e quantidade. Se a loja retirasse uma unidade do saldo a cada clique, alguém poderia retirar produtos da vitrine só por montar um carrinho e sair. No checkout, vamos voltar à pergunta do capítulo 1 e fazer uma operação própria para disputar a última unidade.

O carrinho precisa lembrar a escolha quando Ana recarregar a página. Como ela ainda não entrou na loja, a API emite um identificador aleatório e guarda esse identificador em `shop.guest`. As linhas ficam no PostgreSQL. O navegador envia o cookie em novas requisições e a aplicação usa o identificador para localizar as linhas. Um novo contexto de navegador começa sem aquele cookie e vê seu próprio carrinho.

Comece na pasta do capítulo 8. Use a base de demonstração com 12 produtos e mantenha o `.env` e o volume existentes. Se ainda não rodou a loja do capítulo 8 nessa pasta, faça isso antes de aplicar o anexo.

## Escreva a decisão antes de abrir o anexo

Ana colocou uma caneca no carrinho. Em seguida, digitou `3` no campo de quantidade e apertou **Atualizar**. Se o programa somasse três ao valor anterior, quantas canecas apareceriam? E se ela tivesse usado **Adicionar** mais uma vez na página do produto?

Abra um rascunho fora da pasta da loja. Escreva o corpo de `int Quantidade(int atual, int entrada, bool adicionar)`. A entrada é o valor digitado ou o número de unidades a mais. Use estes três exemplos para decidir.

| Atual | Ação | Entrada | Como conferir |
| --- | --- | --- | --- |
| 1 | Atualizar | 3 | A linha passa a 3 |
| 1 | Adicionar | 1 | A linha passa a 2 |
| 3 | Atualizar | 0 | A linha desaparece |

Se você escolheu somar sempre, rode o primeiro exemplo à mão. O carrinho mostraria quatro canecas. Só some quando a ação for acrescentar. Valide o limite de vinte depois da soma. Duas entradas individualmente válidas podem passar do limite juntas.

## Abra os arquivos desta etapa

Baixe o anexo e ajuste o caminho se o navegador salvá-lo em outra pasta. Os anexos dos próximos capítulos também são incrementais. Cada um inclui os arquivos novos ou substituídos daquela etapa. Os trechos abaixo identificam as partes para estudar. Extraia na raiz do laboratório depois de listar os caminhos. Você pode guardar seu estado anterior no Git para comparar as mudanças. [Arquivos do capítulo 9](arquivos/eshop-capitulo-09.tar.gz)

```bash
archive="$HOME/Downloads/eshop-capitulo-09.tar.gz"
./m listar "$archive"
./m aplicar "$archive"
```

| Arquivo ou pasta | Responsabilidade |
| --- | --- |
| `src/Shop.Domain/Ordering/Cart.cs` | Modela o carrinho, suas linhas e os limites de quantidade e de produtos distintos. |
| `src/Shop.Api/Persistence/ShopDb.cs` | Configura as tabelas, as chaves e a restrição de quantidade. |
| `src/Shop.Api/Ordering/` | Decide quem é o dono, consulta o carrinho e executa mudanças. |
| `src/Shop.Api/Persistence/TransactionLock.cs` | Serializa as escritas do mesmo carrinho no PostgreSQL. |
| `apps/storefront/src/routes/api/$.ts` e `src/api/backend.server.ts` no storefront | Recebem chamadas de mesma origem e encaminham para a API .NET. |
| `apps/storefront/src/components/AddToCart.tsx` e `src/routes/carrinho.tsx` no storefront | Ligam as ações dos componentes ao cliente gerado no capítulo 6. |

## Compare sua decisão com a loja

Em `src/Shop.Api/Ordering/Shopping.cs`, procure `SetQuantity`. Cubra a linha que começa por `if (increment)` e reescreva-a com sua decisão. O parâmetro `quantity` já contém a entrada. Para descobrir o valor anterior, procure o mesmo `ProductId` em `cart?.Items` e use zero se o carrinho ou a linha ainda não existir. Compare a sua versão com a do arquivo antes de continuar.

## Modele uma linha e sua identidade

Um carrinho tem um `OwnerKey`, por exemplo `guest:` seguido de um GUID formatado. O índice único nesse campo impede dois carrinhos para o mesmo dono. Uma linha tem a chave `(CartId, ProductId)` para que o mesmo produto apareça uma vez por carrinho. O `OwnsMany` do EF Core representa o fato de que a linha pertence ao carrinho. Remover o carrinho remove suas linhas. A chave estrangeira do produto impede que uma linha fique apontando para um item que foi apagado. Quando quisermos retirar um produto da vitrine, o caminho normal será desativá-lo.

Em `ShoppingSession.cs`, a primeira escrita pode criar a identidade da visita. `HttpOnly` deixa o transporte do cookie a cargo do navegador. `SameSite=Lax` limita quando o navegador o envia a partir de outro site. O método `RequireSecure` marca o cookie com `Secure` em homologação e produção. Nos ambientes locais `Development` e `Testing` ele acompanha o protocolo da requisição. Aqui usamos HTTP no laboratório. Aqui a loja roda no loopback para que possamos testar o fluxo por HTTP local. O tempo de vida de 14 dias vale para o cookie. Limpar carrinhos abandonados do banco será uma política de manutenção quando houver dados reais.

```csharp
if (Guest(context) is { } existing) return existing;
if (!create) return "";
var key = Guid.NewGuid();
context.Response.Cookies.Append(GuestCookie, key.ToString("N"), CookieOptions(context));
return $"guest:{key:N}";
```

`GET /api/cart` lê um carrinho. O `PUT /api/cart/items/{productId}` fixa a quantidade. Mandar o mesmo valor novamente preserva a mesma quantidade final. `POST /api/cart/items/{productId}/increment` acrescenta uma unidade a cada chamada bem-sucedida. Essa ação tem semântica diferente de fixar um valor. O cliente evita repetir automaticamente uma operação de incremento quando não sabe se a resposta anterior se perdeu.

| Pedido ao carrinho | Resultado esperado |
| --- | --- |
| Quantidade de `1` a `20`, com produto disponível | O servidor cria ou atualiza a linha. |
| Quantidade `0` | A linha sai do carrinho. |
| Quantidade menor que zero ou maior que `20` | O servidor retorna `400`. |
| Produto inativo ou ausente | Uma tentativa de acrescentá-lo retorna `404`. |
| Quantidade acima do saldo que a API leu | A tentativa retorna `409`. |

A consulta monta o total com `decimal` a partir dos preços atuais. Uma variação de preço será refletida no carrinho. O futuro pedido terá de guardar seu próprio preço. Na leitura do carrinho, a API também recalcula se cada linha ainda pode ser atendida, pois outro processo pode ter mudado o catálogo.

## Coordene as alterações de um carrinho

O bloqueio de `TransactionLock` usa `pg_advisory_xact_lock`. O servidor começa uma transação, bloqueia pelo identificador do dono e então carrega o carrinho. Essa ordem protege inclusive a primeira linha, quando o carrinho ainda não existe. Se duas requisições já conhecem o mesmo dono, a segunda espera a primeira terminar antes de ler e gravar. A API libera o bloqueio com o fim da transação. A chave única e as restrições continuam no banco como proteção do modelo. [Advisory locks no PostgreSQL](https://www.postgresql.org/docs/18/explicit-locking.html#ADVISORY-LOCKS)

```csharp
await using var tx = await db.Database.BeginTransactionAsync(ct);
await TransactionLock.Acquire(db, owner, ct);
var cart = await LoadCart(owner, ct);
```

Esse bloqueio tem alcance de carrinho, não de produto. Ele impede que duas escritas do mesmo dono se atrapalhem. Dois donos podem pedir a mesma unidade. O checkout cuidará da disputa pelo estoque. Sem um cookie inicial, duas primeiras requisições independentes também podem receber identificadores diferentes. Aqui a página de detalhe desabilita o botão enquanto espera a resposta. Experimente imaginar dois botões na mesma vitrine. Um por produto. Ana toca na caneca e logo em seguida na camiseta. Se ambos iniciarem a primeira escrita sem esperar o cookie, o navegador pode ficar com apenas um dos carrinhos.

Mesmo com um botão por detalhe, Ana pode trocar de produto antes de receber a resposta. Veja em `api/queries.ts` como `enqueueCartWrite` encadeia as gravações iniciadas na página. A próxima espera a anterior terminar. Cada botão recebe o próprio erro e uma falha libera a fila. A leitura em `loadCart` também espera as alterações que já entraram nela.

A fila vive na página. Um recarregamento a descarta e outra aba tem sua própria fila. Experimente a navegação rápida no primeiro exercício, depois de instalar o carrinho.

## Siga a requisição de escrita

O formulário chama a função gerada pelo Orval. Antes da escrita, `shopFetch` pede um token em `GET /api/account/csrf`. O ASP.NET Core emite o cookie antiforgery e devolve o token da requisição. A escrita carrega o cabeçalho `X-CSRF` e o navegador transporta os cookies. A API verifica a combinação antes de chamar a regra de negócio. `HttpOnly` protege o acesso ao valor do cookie pelo JavaScript. A verificação antiforgery responde a outra pergunta. Ela verifica que a escrita veio pelo fluxo que obteve o token. [Antiforgery no ASP.NET Core](https://learn.microsoft.com/en-us/aspnet/core/security/anti-request-forgery?view=aspnetcore-10.0)

O storefront expõe `/api/...` na mesma origem da página. O proxy escolhe a origem interna pelo ambiente, encaminha apenas os cabeçalhos que usa e preserva cada `Set-Cookie` da resposta. Nas escritas ele compara `Origin` com a origem esperada. A API continua verificando o token; isso mantém a regra no servidor que altera o estado. A leitura SSR do carrinho repassa o cookie da requisição recebida para o cliente interno do capítulo 7.

O volume `identity-keys` mantém as chaves de Data Protection quando o processo .NET reinicia. Neste capítulo ele serve ao antiforgery. Nos próximos, o mesmo mecanismo vai proteger os tickets de sessão e os tokens de e-mail. O `Dockerfile.api` cria `/keys` para o usuário da aplicação conseguir escrever sem rodar como root.

## Gere a migration e atualize o cliente

Gere `Carts` uma vez no histórico já iniciado com `Catalog`.

```bash
./m dotnet restore Shop.slnx --locked-mode
./m shell -ec 'dotnet tool restore
  dotnet ef migrations add Carts --project src/Shop.Api --output-dir Persistence/Migrations'
```

Abra a migration. `Up` cria `carts` e `cart_lines`, a chave estrangeira para os produtos e o check de quantidade de `1` a `20`. Zero é um comando para remover a linha e, por isso, fica fora dos valores persistidos. `Down` remove as duas tabelas. A tabela de produtos já vem de `Catalog`.

A API ganhou novas operações. O cliente ainda conhece a loja do capítulo 8. Se compilarmos a vitrine agora, de onde virão as funções de carrinho? Faça a sequência uma vez na raiz da loja. Se mudou as portas, ajuste `SHOP_API_BASE` e `SHOP_WEB_BASE` com a origem completa e exporte as variáveis antes de começar.

```bash
(
  set -e
  mkdir -p .local
  docker compose up --build -d api
  ./m curl -fsS --retry 20 --retry-all-errors --retry-delay 1 \
    "${SHOP_API_BASE:-http://127.0.0.1:5214}/openapi/v1.json" -o contracts/openapi.next.json
  mv contracts/openapi.next.json contracts/openapi.json
  ./m npm run generate:client
  docker compose up --build -d storefront
  ./m curl -fsS --retry 20 --retry-all-errors --retry-delay 1 \
    "${SHOP_WEB_BASE:-http://127.0.0.1:5115}/" -o .local/home.html
)
```

Se a exportação falhar, `set -e` interrompe o bloco antes do `mv` e o contrato anterior fica intacto. Acrescente a mesma sequência ao `m` antes de `*)`. A partir de agora, `./m refresh` reconstrói a API, gera o cliente e só então constrói a vitrine.

```bash
# Balcão · comando
  refresh)
    mkdir -p .local
    docker compose up --build -d api
    ./m curl -fsS --retry 20 --retry-all-errors --retry-delay 1 \
      "${SHOP_API_BASE:-http://127.0.0.1:5214}/openapi/v1.json" -o contracts/openapi.next.json
    mv contracts/openapi.next.json contracts/openapi.json
    ./m npm run generate:client
    docker compose up --build -d storefront
    ./m curl -fsS --retry 20 --retry-all-errors --retry-delay 1 \
      "${SHOP_WEB_BASE:-http://127.0.0.1:5115}/" -o .local/home.html ;;
```

## Exercícios

### 1. Adicione, altere e remova uma linha

Antes de testar, preveja qual quantidade aparecerá em outra aba comum e em uma janela privativa. O que cada uma pode enviar para a loja identificar o carrinho?

Abra a caneca em `http://127.0.0.1:5115/produto/2`. Adicione uma unidade, siga **Ver carrinho** e troque a quantidade para `3`. O preço unitário é `US$ 8,50` e o total fica em `US$ 25,50`. Atualize a página. Depois abra o carrinho numa janela privativa e veja que ela começa vazia. Na janela original, remova a linha e confirme que a lista fica vazia.

Abra outra janela privativa depois de fechar todas as anteriores, para começar sem o cookie de visita. Nas ferramentas de rede, simule uma conexão lenta. Adicione a caneca, navegue pelos links da loja até outro produto, adicione-o e abra o carrinho imediatamente. Confira a ordem das chamadas e procure as duas linhas antes de recarregar. Volte à velocidade normal e feche a janela privativa.

Antes de avançar, adicione novamente uma unidade da caneca na janela original. Anote o produto, a quantidade e o endereço da loja. Mantenha os cookies e o volume do banco. No próximo capítulo vamos mudar as tabelas e procurar essa mesma linha. Com um carrinho vazio, perder todas as linhas daria exatamente a mesma impressão de sucesso.

### 2. Observe a sessão e a proteção da escrita

Nas ferramentas do navegador, abra a rede e inspecione as chamadas feitas ao adicionar. Localize o `GET` para buscar o token e o `POST` para acrescentar. Observe os atributos do cookie nas ferramentas de armazenamento. O teste a seguir tenta escrever mantendo o cookie mas omitindo `X-CSRF`, no mesmo site. Depois da resposta `400`, o teste recarrega a página e exige três unidades. Só o código da resposta não provaria que o banco ficou intacto. Isso demonstra que a identidade da visita e a permissão para enviar uma escrita são verificações distintas.

### 3. Rode o exercício automatizado

```bash
docker compose -f compose.yaml -f compose.browser.yaml run --rm --no-deps browser \
  node node_modules/@playwright/test/cli.js test chapter09.spec.ts
```

O teste do anexo abre a loja num Chromium, altera a quantidade, recarrega, compara dois contextos e verifica a rejeição por antiforgery. Ao portar a ideia para outra aplicação, defina primeiro o que precisa sobreviver ao reload e qual identificador permite recuperar esse estado.

### 4. Provoque o erro da soma

Agora que o teste passou, tente fazê-lo falhar por um motivo que você consegue prever. Em `SetQuantity`, substitua `if (increment)` por `if (true)`. Reconstrua a API com `docker compose up --build -d api`, aguarde `/health/ready` e repita o teste anterior.

A linha já tinha uma unidade. Ao digitar três e escolher **Atualizar**, o carrinho passa a mostrar quatro, ou US$ 34,00. O teste procura US$ 25,50. Se ele parar antes desse ponto, investigue o primeiro erro antes de atribuí-lo à soma. Restaure a condição, reconstrua a API e repita a prova.

## Confira e guarde

Abra outro terminal e volte à pasta da loja. Execute `./m refresh`. Se aparecer “Comando desconhecido”, confira se inseriu o ramo `refresh)` antes de `*)`. O anexo entrega as mudanças da loja e preserva o atalho que você vem escrevendo desde a primeira aula.

Guarde a migration `Carts`, o contrato e o cliente regenerado. Preserve o banco para o capítulo seguinte. Vamos criar uma identidade que possa continuar existindo mesmo quando o cookie de visita for embora.

[Voltar ao capítulo 8](08%20-%20Busca%20e%20navegacao%20no%20catalogo.md) · [Sumário](Sum%C3%A1rio.md) · [Próximo capítulo · Conta e confirmação por e-mail](10%20-%20Conta%20e%20confirmacao%20por%20email.md)
