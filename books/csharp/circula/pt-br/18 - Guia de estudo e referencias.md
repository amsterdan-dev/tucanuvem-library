# Acompanhamento do projeto e referências

## Verifique o que você construiu

| Ao terminar | Faça este teste |
| --- | --- |
| [Instalação e fundamentos](01%20-%20Ferramentas%20e%20primeiro%20programa.md) | Gere o primeiro build, acompanhe as mudanças de saldo e explique por que o código de saída depende da entrada. |
| [Domínio](04%20-%20Exemplares%20e%20emprestimos.md) | Crie dois exemplares com o mesmo título, empreste um e devolva o mesmo registro duas vezes. |
| [CLI e testes](07%20-%20Testes%20de%20dominio.md) | Importe títulos de um arquivo e obtenha cinco testes de domínio aprovados. |
| [Cadastro HTTP](09%20-%20Contrato%20HTTP%20e%20modulos.md) | Crie um exemplar e consulte a URL indicada em `Location`. Explique onde o título foi validado. |
| [Empréstimos e módulos](09b%20-%20Emprestimos%20e%20contrato%20HTTP.md) | Empreste e devolva por HTTP. Aponte de qual projeto cada decisão depende. |
| [Banco relacional](11%20-%20EF%20Core%20e%20migrations.md) | Gere as duas migrations com o CLI, suba o banco em branco e aplique as duas. Reinicie o processo Web e recupere o mesmo ID. |
| [Integração](15%20-%20Integracao%20de%20ponta%20a%20ponta.md) | Obtenha sete testes xUnit aprovados e um `201` e um `409` disputando o mesmo exemplar de duas instâncias. |
| [Operação](16%20-%20Publicacao%20e%20operacao.md) | Empacote a API, teste a prontidão e confira `401` para uma chamada anônima ao catálogo. |

## Respostas comentadas aos exercícios

**Argumentos da CLI.** No capítulo 2B, `" 1 "` é aceito porque `NumberStyles.Integer` aceita espaços externos. `"1,0"` é recusado pelo formato. Trocar `||` por `&&` deixa o zero passar pela validação, pois a conversão dá certo e a expressão da esquerda já é falsa. Confira também no capítulo 2A que 255 cabe em `byte` e 256, em `unchecked`, vira 0.

**Saldo retornado de um método.** No capítulo 3, `RemainingAfterLend` pode retornar `available - quantity`. Chame com `available = RemainingAfterLend(available, quantity)`. Se a atribuição for esquecida, o método calcula e o código descarta o resultado. O próximo loop ainda vê o saldo anterior, mesmo que uma mensagem tenha indicado sucesso.

**Exemplares e títulos.** No capítulo 4, o recibo precisa do ID do exemplar. No capítulo 5, contar por título agrupa cópias físicas distintas. Quando todos os exemplares de um título estão emprestados, o título desaparece do agrupamento da lista de disponíveis. Se a tela precisar mostrar `0`, inicialize a lista de totais a partir de todos os livros e junte aos disponíveis.

**Importação.** No capítulo 6, incremente o contador antes de aparar a linha, inclusive para linhas vazias. Se a escolha for rejeitar o lote, valide antes de publicar o resultado. O método só devolve a lista ao terminar. Se você escrevesse linhas conforme lê, algumas já poderiam ter sido impressas quando o erro chegasse.

**Concorrência e resposta.** No capítulo 13, a API pode informar criação quando o PostgreSQL confirmou a escrita. Confirmar cedo abriria espaço para prometer um empréstimo que depois falhou. A competição pelos registros é resolvida no índice único. A perda de resposta depois do commit é possível e dá motivo para discutir chaves idempotentes.

## Diagnóstico das etapas de backend

| Sintoma | Onde olhar primeiro |
| --- | --- |
| `Connection refused` antes de haver status HTTP | Confirme a porta e se o host Kestrel iniciou. Leia a linha `Now listening on`. |
| `404` usando um ID | Confira se o valor é GUID, se você consultou a instância certa e se o exemplar foi criado no banco atual. No capítulo 8, o log do handler distingue rota rejeitada de exemplar ausente. |
| O POST cria o exemplar, mas o GET depois de reiniciar dá `404` | Confira se ainda está no capítulo em memória ou se o host foi ligado ao adaptador PostgreSQL. |
| `relation "books" does not exist` | Compare a string de conexão da API com a das migrations. Confira o histórico no mesmo banco. |
| `401` com token | Verifique a origem do token, o ambiente, a audiência e o vencimento. No laboratório do provedor, consulte o discovery e o certificado. |
| `403` com token | O acesso ao endpoint exigiu uma autorização adicional. Compare a claim de role do token com a policy `circulation-write`. |
| Smoke test recebe `201` nos dois servidores | Confira se ambos apontam ao mesmo PostgreSQL e se o índice único parcial existe nesse banco. |
| `/health/live` dá `200` e `/health/ready` dá `503` | O processo atende. Confira a conexão e as tabelas usadas pelo teste de prontidão. |

**Consulta e ordem.** No capítulo 12, inserir um item antes da posição que o offset pula pode deslocar um item da primeira página para a segunda. O cursor usa a última chave da página anterior e continua a partir dela.

**Commit ou rollback.** No capítulo 13, a tentativa B pode aguardar a decisão de A. Com o commit de A, o índice rejeita a escrita de B. Com o rollback de A, a escrita de B pode prosseguir. Essa observação pertence ao experimento de banco. O smoke do capítulo 15 verifica o resultado visto pelo cliente.

**Migração e prontidão.** No capítulo 16, repetir a aplicação do SQL não repete a criação do schema porque a migration já está no histórico. Um processo vivo com schema ausente deve continuar retornando `200` no liveness, enquanto o readiness falha ao consultar as tabelas.

## Glossário de consulta

| Termo | Neste projeto |
| --- | --- |
| Assembly | Artefato com IL e metadados que o runtime carrega. |
| Binding | Conversão dos dados HTTP para parâmetros e modelos do handler. |
| DTO | Representação de dados na fronteira, como o recibo entregue à API. |
| Port | Contrato de que a aplicação depende, implementado por um adaptador. |
| Scope | Unidade de ciclo de vida dos serviços injetados, normalmente a requisição Web. |
| Materialização | Conversão das linhas de resultado em valores, entidades ou DTOs C#. |
| Migration | Mudança de schema versionada junto com as alterações de código. |
| Constraint | Regra que o banco impõe sempre que alguém altera os dados. |
| Idempotência | Repetir o mesmo comando tem o mesmo efeito observável sobre o estado final. |
| Readiness | Indicação de que a instância tem acesso aos recursos para receber tráfego. |

## Fontes e como foram usadas

Este livro usa um projeto e exemplos próprios. As referências ajudam na sequência didática, na terminologia e na verificação de APIs e ferramentas. As versões do laboratório foram escolhidas para dezembro de 2026.

- **C# Tutorial.** Referência para a progressão de decisões e métodos até coleções, LINQ e código assíncrono. [C# Tutorial](https://www.csharptutorial.net/)
- **Guia do C# da Microsoft.** Referência de sintaxe, semântica, configuração de versão e uso atual do SDK. O repositório permite localizar os Markdown e acompanhar correções. [Guia do C#](https://learn.microsoft.com/pt-br/dotnet/csharp/) · [dotnet/docs](https://github.com/dotnet/docs/tree/main/docs/csharp)
- **C# Programming Yellow Book, de Rob Miles.** Referência para apresentar programas pequenos no início e observar dados, decisões e objetos antes de construir sobre uma infraestrutura Web. [C# Yellow Book](https://www.robmiles.com/c-yellow-book)
- **.NET: From Zero to Hero.** Referência para a passagem dos fundamentos a HTTP, persistência, testes e publicação. [From Zero to Hero](https://dotnetz2h.com/)
- **Essential C# 12.0, de Mark Michaelis.** Referência para tratar tipos, generics, delegates, LINQ e operações assíncronas também como mecanismos, com detalhes além da sintaxe inicial. As versões e APIs atuais são checadas na documentação da Microsoft. [Essential C#](https://essentialcsharp.com/)

Para as escolhas de infraestrutura, consulte também a documentação da versão instalada. Os capítulos indicam páginas específicas onde o recurso é usado. [Política de suporte do .NET](https://dotnet.microsoft.com/en-us/platform/support/policy/dotnet-core) · [C# no Zed](https://zed.dev/docs/languages/csharp) · [PostgreSQL 18](https://www.postgresql.org/docs/18/)
