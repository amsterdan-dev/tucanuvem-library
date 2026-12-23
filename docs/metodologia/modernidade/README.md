# Modernidade técnica da coleção de C# e .NET

Revisão de 20/12/2026, a partir de `8b91253`. O [ciclo anterior](../auditoria-32/README.md) continua como histórico. A nova passagem reaplica reconstrução, conferência do projeto, revisão técnica e pedagógica, recuperação e publicação. Acrescenta suporte, migração, compatibilidade, casos de fronteira e a possibilidade de o próprio teste esconder uma falha.

## O que ensinamos agora e o que rever em 2027

Na [política da Microsoft](https://dotnet.microsoft.com/en-us/platform/support/policy/dotnet-core), .NET 10 LTS e .NET 11 STS têm fim de suporte previsto para 14/11/2028. O horizonte comum é útil para experimentar uma atualização com um plano de volta. Manter suporte exige acompanhar os patches. A bancada principal usa .NET 10, SDK 10.0.405 e runtime 10.0.16. O laboratório comparativo inclui SDK 11.0.101 e runtime 11.0.1. A prova do 11 cobre dois programas independentes. Não é uma certificação das soluções completas nessa versão.

Para uma nova [API HTTP com ASP.NET Core](https://learn.microsoft.com/en-us/aspnet/core/fundamentals/apis?view=aspnetcore-11.0), comece por Minimal APIs. Mapeie as rotas por assunto, declare os resultados, passe o cancelamento até a operação que pode parar e mantenha as decisões do negócio testáveis fora do HTTP. Em uma aplicação existente, identifique model binding, filtros, formatadores, autorização e respostas de erro antes de propor a troca. Em Pauta, compare o mesmo parâmetro repetido nos dois modos. Em Sonda, compare a negociação de conteúdo. Encontros mantém o contexto do monólito e permite experimentar o caminho novo. Em Balcão, compare metadados com a resposta que efetivamente chega à tela.

Use esses critérios também fora do HTTP. Uma restauração que perdeu a restrição de unicidade, um consumidor que confirma dados ambíguos e uma troca de versão que apaga uma configuração podem passar por um teste de disponibilidade. Procure a primeira observação que separa a execução correta da incorreta. Mostre o custo e uma alternativa antes de apresentar o nome da técnica.

## Como repetir

Comece pela [skill](../../../.agents/skills/tucanuvem-modernidade/SKILL.md) e pelo [roteiro de validação](../../validacao.md). Na raiz do acervo, faça primeiro a conferência sem rede com a imagem disponível e execute os casos HTTP.

```bash
docker run --rm --network none --user "$(id -u):$(id -g)" -v "$PWD:/acervo:ro" -w /acervo node:26.14.0-alpine node .github/modernidade.mjs
bash .github/contratos.sh
```

Para conferir patches e datas, permita acesso apenas à informação pública necessária. A consulta lê o [índice de versões](https://builds.dotnet.microsoft.com/dotnet/release-metadata/releases-index.json). O programa não envia os nomes dos livros ou o conteúdo do acervo.

```bash
docker run --rm --user "$(id -u):$(id -g)" -v "$PWD:/acervo:ro" -w /acervo node:26.14.0-alpine node .github/modernidade.mjs --consultar
```

O [workflow de manutenção](../../../.github/workflows/modernidade.yml) executa os contratos HTTP e a consulta às quartas-feiras, às 10h17 UTC. Também aceita disparo manual e roda em pushes na `main` que alterem o próprio YAML, `.github/modernidade.mjs` ou `.github/contratos.sh`. Só tem permissão de leitura. Para repetir localmente, rode `../tucanuvem/m validar --consultar` na raiz do acervo. A validação geral no [workflow do acervo](../../../.github/workflows/acervo.yml) é manual. Nenhum dos dois ativa livros na Railway.

### Como reagir a um alerta

- Se a consulta falhar, confirme a origem e repita. Uma falha de rede deixa a atualidade em aberto.
- Se houver patch, confira as notas e o suporte. Teste em cópia, atualize SDK, runtime, imagens, travas, comandos e materiais de estudo afetados. Atualize a matriz e a prova de regressão juntas. Se o alerta for de prazo, planeje a mudança ainda com as duas versões disponíveis.
- O verificador lê declarações literais em projetos, imagens e lançadores selecionados. Não resolve variáveis de build nem detecta toda etiqueta implícita ou dependência vulnerável. O Cofre tem uma exceção limitada ao segundo restore offline. Confira [NuGet Audit](https://learn.microsoft.com/en-us/nuget/concepts/auditing-packages), dependências transitivas, npm, imagens e avisos dos fornecedores antes de trocar componentes. Registre a evidência e a parte que não foi medida. Mantenha dados reais e chaves fora da bancada.
- No ano de 2027, consulte de novo as fontes antes de recomendar uma versão. Evite tratar prévias ou previsões como versões estáveis.

Consulte a [entrega verificada por livro](entrega.md).

## Cobertura da rodada

A leitura inicial usou texto e materiais do aluno. Alguns volumes ensinam a editar um projeto fornecido. Distinguiu-se esse exercício da criação em pasta vazia. As segundas leituras independentes registram o estado encontrado durante a revisão em [fundamentos](segunda-bases.md), [arquitetura](segunda-arquitetura.md), [APIs](segunda-apis.md) e [laboratórios](segunda-laboratorios.md). São pareceres de leitura. Os registros individuais abaixo já incorporam as decisões posteriores. O teste dos projetos usa as receitas da obra em Docker e pode incluir etapas adicionais específicas. Os pareceres não equivalem a trinta e duas transcrições manuais feitas do zero. A leitura humana dos dois estudos de caso permanece útil.

| Parecer por projeto | Livro | Páginas alteradas |
| --- | --- | --- |
| [Circula](circula.md) | C# para Backends | 14, 15 |
| [Pauta](pauta.md) | APIs REST com ASP.NET Core | 08, 11, 15, 16 |
| [Almoxarifado](almoxarifado.md) | EF Core e PostgreSQL | 12, 16 |
| [Expedição](expedicao.md) | Testes de APIs em .NET | 12, 17 |
| [Arquivo](arquivo.md) | Identidade e autorização com ASP.NET Core | 12 |
| [Tarifa](tarifa.md) | TDD e refatoração em C# | 12 |
| [Cotador](cotador.md) | Padrões de projeto para backends em C# | 03, 04, 05, 06, 07, 08, 09, 10, 11, 12 |
| [Oficina](oficina.md) | DDD aplicado com C# | 02, 12, 13 |
| [Reembolsos](reembolsos.md) | Clean Architecture em ASP.NET Core | 13, Sumário |
| [Avisos](avisos.md) | Integrações, filas e processamento assíncrono | 06, 07, 08, 09, 10, 11, 12, 13, Sumário |
| [Vitrine](vitrine.md) | Desempenho, observabilidade e operação de APIs | 03, Sumário |
| [Ingressos](ingressos.md) | CQRS e Event Sourcing com C# e PostgreSQL | 13, Sumário |
| [Sonda](sonda.md) | Redes de computadores e HTTP para quem desenvolve APIs | 09, Sumário |
| [Radar](radar.md) | Processadores, concorrência e paralelismo com C# | 10, Sumário |
| [Escala](escala.md) | Transações, ACID e concorrência com PostgreSQL e C# | 03, Sumário |
| [Virada](virada.md) | Publicação, CI/CD e infraestrutura de APIs .NET | 07, 15, Sumário |
| [Cofre](cofre.md) | Segurança de APIs com ASP.NET Core | 04 |
| [Esteira](esteira.md) | Programação assíncrona, concorrência e internals do .NET | 01, 10, 12 |
| [Conector](conector.md) | Design avançado de APIs e integrações públicas | 05 |
| [Condomínio](condominio.md) | Aplicações SaaS e Multi-tenancy com ASP.NET Core | 14, 15, 16 |
| [Viagem](viagem.md) | Sistemas distribuídos e microsserviços com .NET | 07 |
| [Central](central.md) | Comunicação em tempo real com SignalR, WebSockets e SSE | 04 |
| [Placar](placar.md) | Redis avançado e sistemas de cache distribuído | 08 |
| [Acervo](acervo.md) | Busca e indexação com OpenSearch | 08, 12 |
| [Galeria](galeria.md) | GraphQL com ASP.NET Core | 04 |
| [Frota](frota.md) | Kubernetes para aplicações .NET | 12 |
| [Razão](razao.md) | Processamento financeiro e consistência de dados | 03 |
| [Legado](legado.md) | Arquitetura evolutiva e modernização de sistemas legados | 04 |
| [Balcão](eshop-on-web.md) | Do catálogo ao checkout com ASP.NET Core | 06 |
| [Encontros](mymeetings.md) | MyMeetings — Arquitetura de um monólito modular com DDD | 04 |
| [Pátio](patio.md) | Minha primeira VPS em produção | 06 |
| [Travessa](travessa.md) | Infraestrutura distribuída no meu Linux | 03, 04, 06 |
