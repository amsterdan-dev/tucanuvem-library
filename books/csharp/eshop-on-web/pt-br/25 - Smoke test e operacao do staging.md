# 25. Verifique o staging depois do deploy

## Mapa do capítulo

- Transformar as verificações manuais de staging em um smoke test rápido e repetível.
- Validar HTTPS, prontidão, SSR, cookies e permissões pelo ambiente que acabou de subir.
- Confirmar uma conta de teste por e-mail e verificar se a sessão sobrevive à troca de processo.
- Localizar uma falha de deploy e repetir a verificação depois da correção.

## Pergunte se a versão está pronta para receber tráfego

O teste de integração do capítulo 20 cria o banco para testar regras e operações. O Playwright usa o navegador para seguir o comportamento de uma cliente. Depois do deploy, o **smoke test** faz uma pergunta mais curta. A versão que acabou de subir consegue completar algumas operações essenciais através da configuração instalada? A ideia é detectar rapidamente falhas como apontar para outro banco, esquecer uma migration, perder a chave de proteção da sessão ou deixar o cookie incompatível com HTTPS.

O [anexo do capítulo 25](arquivos/eshop-capitulo-25.tar.gz) acrescenta `scripts/staging-smoke.sh`. Ele usa a infraestrutura que você subiu no capítulo anterior.

```bash
archive="$HOME/Downloads/eshop-capitulo-25.tar.gz"
./m listar "$archive"
./m aplicar "$archive"
```

O script espera a prontidão com limite de tempo, copia a CA pública do Caddy para um diretório temporário e faz suas requisições com validação TLS. Uma das consultas usa o runtime do Node que já está dentro do container do storefront para interpretar JSON. A verificação básica usa portas locais do staging e deixa as contas intactas. O modo `--account` é reservado ao staging com captura de e-mail e cria uma conta identificada como sintética.

| Verificação | O que observamos |
| --- | --- |
| Prontidão pelo gateway | O processo atende e o health check do banco consegue responder. |
| Catálogo em SSR | O HTML do servidor contém o título do catálogo antes de executar JavaScript. |
| Afirmações de segurança | `shop.csrf` chega com `Secure` e `HttpOnly` e a sessão informa que o pagamento simulado está desligado. |
| Permissões no PostgreSQL | `shop_runtime` autentica por TCP, lê o histórico de migrations e não tem `CREATE` no esquema nem `UPDATE` no histórico. Essa consulta, sozinha, não verifica `INSERT` e `DELETE`. |
| Conta sintética | O frontend repassa antiforgery e cookies, o Mailpit recebe um link HTTPS e a sessão autenticada informa a conta esperada. |

Um cookie `Secure` só deve ser enviado em conexão segura no uso normal. `HttpOnly` impede o JavaScript da página de ler seu valor. Em uma requisição que muda dados, o cliente manda o cookie antiforgery e o token de requisição em `X-CSRF`. O token é lido novamente na sessão que o usa. O relay confere `Origin` antes de repassar a mudança. O modo de conta olha os headers recebidos pelo cliente e consulta a sessão depois do login para verificar o efeito da credencial, sem imprimir o token ou a senha. [Antiforgery no ASP.NET Core](https://learn.microsoft.com/aspnet/core/security/anti-request-forgery)

## Mantenha estado que precisa sobreviver ao processo

O ASP.NET Core Data Protection usa um conjunto de chaves para proteger o ticket de autenticação no cookie. Em staging, o volume `identity-keys` preserva esse conjunto. Se o processo reiniciar e ler as mesmas chaves com o mesmo nome de aplicação, um ticket ainda válido pode continuar sendo aberto. A mesma ideia se aplica ao volume `caddy-data`, onde o Caddy guarda a identidade da CA local. Em um deploy com várias réplicas de API, planeje como todas vão compartilhar e proteger as chaves. [Armazenamento de chaves do ASP.NET Core em containers](https://learn.microsoft.com/aspnet/core/security/data-protection/configuration/overview)

O schema e as chaves sobrevivem a um `down` comum do Compose. Por isso podemos desligar o staging entre sessões de estudo. Uma troca de processo também pode interromper requisições em andamento se houver apenas uma réplica. Aqui o teste espera a prontidão voltar antes de reutilizar o cookie. Ele nos diz que o estado esperado sobreviveu, enquanto tempo de indisponibilidade e estratégia de rollout são perguntas próprias.

## Exercícios

### 1. Execute o smoke test pela borda HTTPS

Se tiver parado o staging, execute `bash scripts/staging.sh deploy`. Use as mesmas variáveis de porta e de nome do projeto nos comandos seguintes.

```bash
bash scripts/staging-smoke.sh
```

Leia quais condições foram verificadas. Para investigar uma falha de prontidão, comece por `docker compose -f compose.staging.yaml ps` e `docker compose -f compose.staging.yaml logs --tail=80 api gateway database`. Se a prontidão passar mas o catálogo falhar, leia o log do storefront. Para a escrita no carrinho, compare duas tentativas. Sem a origem esperada, procure `403` e confira `Origin` no caminho até o relay. Com a origem correta, mas sem o par de cookie e token de requisição, espere `400` na validação antiforgery da API. Um `400` também pode indicar dados inválidos. Mantenha o corpo do pedido idêntico e varie uma coisa por vez.

### 2. Cadastre, autentique e reinicie a API

Faça a previsão antes de rodar. Qual resposta provaria que a sessão aberta antes do reinício sobreviveu à troca do processo? Repita a leitura da conta com o mesmo cliente, sem outro login. Registre apenas se a identidade coincidiu, se o catálogo voltou e se o banco ainda reconhece o cadastro. Nunca cole o cookie, a senha ou o link de confirmação nas anotações. Depois de recuperar a prontidão, o script chama `assert_catalog` para procurar de novo o título no HTML e `assert_session` para conferir a identidade com a sessão anterior. Uma página inicial que voltou a abrir só resolve a parte do catálogo.

Com o Mailpit do staging em execução, use o modo de conta para receber uma mensagem de confirmação sem enviar e-mail externo. A opção de reinício abaixo interrompe a API local e só deve ser usada nesse laboratório.

```bash
ESHOP_SMOKE_RESTART=1 bash scripts/staging-smoke.sh --account
```

Observe a confirmação do cadastro, o cookie da sessão e a verificação depois que a API volta. O mesmo cookie no cliente deve obter a mesma conta antes e depois do reinício. Para exercitar apenas o cadastro e o login, rode `bash scripts/staging-smoke.sh --account` sem a variável do reinício. Cada execução cria uma conta descartável no banco de staging.

### 3. Repita o deploy sobre o volume existente

```bash
bash scripts/staging.sh deploy
bash scripts/staging-smoke.sh
```

O segundo deploy reaplica o comando de migration sobre a mesma base. O EF Core lê o histórico e executa as migrations pendentes. Compare seu resultado com o primeiro deploy. O estado de checkout continua sob as regras que você verificou com integração, E2E e carga. O smoke em staging testa a inicialização e as fronteiras do ambiente. O envio de recibos e pagamentos com provedores externos fica fora deste exercício local.

## Confira e guarde

Volte à última caneca. Ana e Bruno puderam escolher o mesmo produto. Uma só pessoa conseguiu reservá-lo. Você viu a outra continuar com o carrinho, a reserva voltar ao estoque no cancelamento e a compra paga sobreviver à indisponibilidade do correio. Qual teste falharia se a loja aceitasse dois pedidos? Qual perceberia uma devolução em dobro? E qual detectaria um pagamento gravado sem a intenção de enviar o recibo?

Guarde com sua solução as evidências dos capítulos 14, 16 e 20. Os ensaios de hoje acrescentam outra evidência, a de que esta instalação preserva a sessão ao reiniciar a API. O pagamento continua simulado, o e-mail ficou no laboratório e a autoridade do certificado é local. Ligar uma adquirente e entregar mensagens a endereços reais exigiria novos testes.

Ao encerrar, inclua o perfil `mail-capture`. O Mailpit foi iniciado explicitamente e pode ficar de fora do encerramento sem o perfil. O comando abaixo conserva o banco, as chaves de sessão e os certificados. Com a mesma configuração, consulte `docker compose -f compose.staging.yaml --profile mail-capture ps` e confira que nenhum serviço ficou em execução.

```bash
docker compose -f compose.staging.yaml --profile mail-capture down
```

[Voltar ao capítulo 24](24%20-%20Staging%20com%20Docker%20e%20HTTPS.md) · [Sumário](Sum%C3%A1rio.md)
