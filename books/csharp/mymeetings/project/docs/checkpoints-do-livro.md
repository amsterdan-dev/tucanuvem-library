# Encontros · referências históricas e retomada das aulas

Para estudar, use o [sumário do Encontros](../../pt-br/Sum%C3%A1rio.md). Os três arquivos da edição são [encontros-retomada-07.tar.gz](../../pt-br/arquivos/encontros-retomada-07.tar.gz), [após o 14](../../pt-br/arquivos/encontros-retomada-14.tar.gz) e [após o 20](../../pt-br/arquivos/encontros-retomada-20.tar.gz). Cada um reconstitui a pasta do estudante sem exigir este clone. A lista abaixo registra a origem das decisões na referência. As tabelas e o código das aulas evoluem separadamente.

Estes marcos são históricos do clone de modernização. As retomadas do leitor ficam no [sumário de Encontros](../../pt-br/Sum%C3%A1rio.md) e usam a solução das aulas.

Os marcos locais acompanham a evolução do MyMeetings a partir do projeto
original, no commit `91c8ef2`. A sequência parte de um monólito modular
funcional. Cada marco registra uma mudança que os capítulos podem explicar,
reproduzir e testar.

| Marco | Commit | Mudança | Verificação |
| --- | --- | --- | --- |
| `codex/mymeetings-cp01` | `4aaa970` | Autorização em Release, caixa de e-mails protegida e remoção de dados sensíveis dos logs. | Cadastre um membro e confirme que só o administrador aprova a proposta. |
| `codex/mymeetings-cp02` | `74b6787` | .NET 10 LTS e ASP.NET Core Identity com SQL Server. | Faça login com cookie de sessão, use o token CSRF e verifique o bloqueio após tentativas inválidas. |
| `codex/mymeetings-cp03` | `6d9a11c` | PostgreSQL 18, migrations DbUp e adaptação das consultas e do event store de Payments. | Suba o banco vazio, aplique as migrations e rode o fluxo de proposta e aprovação pela API. |
| `codex/mymeetings-cp04` | `ad021bc` | TanStack Start, SolidJS, SSR, cliente Orval e Mailpit. | Cadastre, confirme por e-mail, proponha e aprove um grupo pelo navegador. |
| `codex/mymeetings-cp05` | `773985d` | Docker Compose Watch e `make dev`. | Salve uma alteração SolidJS e outra em C# com os processos rodando no Docker. |
| `codex/mymeetings-cp06` | `9448aba` | Testes de domínio, arquitetura e integração em Release. Playwright e comparação do OpenAPI no Docker. | Rode `make test-web` e as suítes .NET descritas no README. |
| `codex/mymeetings-cp07` | `ac4b1c0` | OpenTelemetry, Grafana e contexto de trace persistido nas filas de Meetings e Administration. | Rode `make observe`. Encontre os traces do envio e da aprovação pelo ID da proposta. |

O marco `codex/mymeetings-cp08` acrescenta [staging com HTTPS](staging.md) para praticar o deploy,
o rollback das imagens e a restauração do PostgreSQL.

## Trabalhar em uma cópia

Na raiz do clone local do MyMeetings, use as refs acima para criar uma cópia do
projeto. O exemplo começa pelo primeiro checkpoint.

```bash
git clone --no-hardlinks . ../mymeetings-livro
cd ../mymeetings-livro
git switch --detach origin/codex/mymeetings-cp01
```

Leia o README do marco que estiver usando. Defina `MYMEETINGS_DB_PASSWORD` no
`.env`. Para os dois primeiros marcos, escolha uma senha que atenda à política
do SQL Server. Use um nome de projeto Compose próprio para cada ambiente.
Encerre o ambiente pelo mesmo arquivo Compose e nome de projeto com que o iniciou
antes de trocar de marco. No terceiro, comece com um volume PostgreSQL vazio.

## Usar os marcos para escrever o livro

Comece pela proposta de um grupo e pelas responsabilidades de Meetings e
Administration. Mostre onde entra a regra de negócio e como a decisão da
administração retorna para Meetings pela outbox, pela inbox e pelos comandos
internos. Use o código do marco para conferir o resultado.

Em seguida, use os demais marcos para explicar por que cada mudança existe.
Relacione Identity e CSRF ao fluxo de cadastro, PostgreSQL e DbUp à persistência,
SSR e OpenAPI ao navegador, Compose Watch ao ciclo de desenvolvimento e os
testes à verificação das fronteiras entre módulos. Termine acompanhando a
proposta no Grafana e relacione cada span à fila que deu continuidade ao fluxo.

## Validação da versão de referência

A revisão executou o código do CP07 em cópias limpas com projetos Docker
e volumes separados.

- Em Release, passaram 129 testes unitários, 118 de arquitetura e 38 de
  integração com PostgreSQL 18. As suítes .NET rodaram dentro do container do SDK.
- O Playwright em Docker passou nos dois cenários. O OpenAPI da API em
  execução correspondeu ao contrato versionado e o Orval reproduziu o cliente
  TypeScript.
- O smoke test aplicou as sete migrations e conferiu cadastro, login, proteção
  da aprovação, publicação no catálogo e encerramento da sessão.
- O navegador atualizou o componente SolidJS sem recarregar a página.
  O `dotnet watch` aplicou a edição em C# no mesmo processo da API.
- O Grafana retornou os dois traces da mesma proposta e os quatro painéis
  retornaram dados do Prometheus.
