# 2. Quem voltou com o cookie

Ana atualizou a página e o balcão disse “Olá, Ana”. Ela havia digitado a senha uma única vez. Onde estava a prova de identidade na segunda conversa? Se a sua resposta é “na senha salva pelo navegador”, faça a próxima previsão. Qual segredo o servidor precisa receber em `GET /quem`?

## Três objetos que não se substituem

Abra `aulas/02/Identidade.cs`. Em `Cadastrar`, a bancada gera 24 bytes aleatórios e entrega a senha à pessoa fictícia. A conta conserva o resultado de `HashPassword`. O método inclui os dados de que o verificador precisa para repetir a derivação, inclusive um sal. O sal permite que duas ocorrências da mesma senha produzam registros diferentes. O custo da derivação torna cada conferência mais cara. É uma despesa útil que também precisamos orçar no capítulo 8.

Com duas contas e uma só execução, cabe um dicionário. Ele será recriado ao iniciar outra aula. Para contas reais precisaríamos de persistência, recuperação segura de acesso, segundo fator e gestão de tentativas. Avalie um provedor de identidade ou o ASP.NET Core Identity completo. Aqui usamos apenas seu [PasswordHasher](https://learn.microsoft.com/en-us/dotnet/api/microsoft.aspnetcore.identity.passwordhasher-1?view=aspnetcore-10.0).

No arquivo `Program.cs`, siga a ordem das chamadas. O login recebe usuário, senha e uma prova de origem que vamos abrir no capítulo seguinte. A senha candidata passa por `VerifyHashedPassword`. Mesmo quando falta a conta, o laboratório compara com um registro de referência e recusa a entrada. Isso evita um atalho grosseiro de processamento. Não medimos equivalência de tempo. Em uma base duradoura trataríamos também `SuccessRehashNeeded` para atualizar registros antigos depois de uma autenticação bem-sucedida.

O segundo objeto é o **bilhete**. Depois da conferência, o servidor cria uma identidade com um nome e um esquema. Procure estas linhas na implementação.

```csharp
var identidade = new ClaimsIdentity([new Claim(ClaimTypes.Name, dados.Nome)], "sessao");
await c.SignInAsync("sessao", new ClaimsPrincipal(identidade));
```

Uma declaração, ou `claim`, é uma informação que a aplicação aceita sobre a pessoa. O nome aqui vem da chave de uma conta comparada por igualdade exata. Em um sistema no qual Ana pode trocar o apelido, prefira um identificador estável. Uma mudança de nome não deveria deixar recibos sem dona.

O terceiro objeto é o **cookie**. O esquema protege o bilhete com Data Protection e o envia em `Set-Cookie`. O cliente guarda o cookie e o reapresenta. Em `/quem`, `UseAuthentication` tenta reconstituir a identidade e `RequireAuthorization` exige que ela exista. A [documentação de cookies do ASP.NET Core 10](https://learn.microsoft.com/en-us/aspnet/core/security/authentication/cookie?view=aspnetcore-10.0) descreve esse percurso.

## Decida quanto vale uma cópia

Configure como em `Identidade.Configurar`. `Secure` restringe o envio a HTTPS. `HttpOnly` impede leitura direta do cookie por scripts da página. `SameSite.Strict` restringe o trânsito entre sites, inclusive em certos retornos legítimos. O prefixo `__Host-` exige em navegadores compatíveis um cookie seguro, de caminho raiz e sem domínio compartilhado. Nosso teste usa `HttpClient`. Ele verifica o protocolo e a continuidade das sessões, com alcance diferente de um navegador.

Escolhemos trinta minutos sem renovação deslizante. Uma pessoa ativa pode precisar se identificar de novo no meio do trabalho. Em compensação, uma cópia do bilhete tem um prazo previsível. Uma sessão mantida em banco facilitaria revogação imediata, com uma consulta adicional ou uma estratégia de cache. Guarde essa diferença para o plantão de troca de senha.

## Oficina de identidade

Na sua cópia da aula 02, acrescente uma verificação logo depois de obter `ta` e antes de obter `tb`. Nesse instante Ana acabou de entrar. Bia já tentou entrar com uma senha incorreta. Escreva a chamada completa que prova que a segunda pessoa continua fora, mesmo que a primeira esteja dentro. A seguir, compare com esta linha.

```csharp
await Http(bia, "GET", "/quem", 401, "bia ainda fora");
```

A posição importa. Depois do login de Bia, o mesmo resultado seria um defeito. Também não troque `bia` por um cliente recém-criado. O cliente que tentou a senha errada precisa ser o observado. O código do pacote verifica a resposta de recusa. Sua extensão verifica também o estado que ela deixou.

## Siga as duas caixas de correio

Em `Program.cs` crie mentalmente uma coluna por cliente. `lab.Cliente()` dá a cada um seu próprio manipulador HTTP. Antes de executar, escreva onde se espera 401 e onde se espera o nome.

```bash
docker compose run --rm -T dev bash montar 02 aula
```

Pelo atalho, `./m aula 02` executa a mesma prova. Procure `OK 02 · 401, credencial recusada e duas sessões` e saída zero.

Bia começa anônima. `/quem` devolve 401, sem redirecionar para uma tela de login. A senha incorreta também recebe 401. Os logins válidos respondem 204. A leitura seguinte de cada cliente deve recuperar seu próprio nome. Só o cookie acompanha a leitura. Se o controle válido também recebe 401, confira primeiro se o mesmo cliente reapresentou o cookie e se a conexão usou HTTPS.

`./m erro 02` troca no observador a expectativa sobre Ana. Procure `regra sessao` e código 42. Volte a `./m aula 02`. A falha mostra que conferimos a identidade devolvida, além do status. Ainda não tentamos abrir um recibo.

## Mude uma coisa

Como provar que houve continuidade, se os dois clientes puderem compartilhar o mesmo manipulador por engano? Primeiro pense no efeito do segundo login sobre o primeiro. Depois imagine um tablet de atendimento que passa de mão em mão.

**Comentário.** Leia Ana de novo depois da entrada de Bia. Um único recipiente de cookies pode substituir o bilhete da primeira pessoa e ainda produzir dois status 200. No tablet, a troca de operador exige encerramento de sessão e limpeza do estado visível. Guardar a tela de Ana enquanto se troca o cookie já expõe informação. Na próxima conversa o navegador terá outro papel delicado. Ele sabe quando enviar um cookie, mas isso não diz quem quis fazer o pedido.

---

[A porta que responde](01%20-%20A%20porta%20que%20responde.md) · [Sumário](Sum%C3%A1rio.md) · [Um pedido feito em meu nome](03%20-%20Um%20pedido%20feito%20em%20meu%20nome.md)
