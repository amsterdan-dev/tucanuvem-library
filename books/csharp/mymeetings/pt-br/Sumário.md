# MyMeetings — Arquitetura de um monólito modular com DDD

- **Edição** · 1ª edição, 15 de dezembro de 2026
- **Idioma** · Português do Brasil
- **Projeto de referência** · MyMeetings, de Kamil Grzybek

No Circula, duas pessoas podiam pedir o mesmo exemplar. Na loja, dois compradores podiam querer a última unidade de um produto. No MyMeetings, uma pessoa pode propor um grupo, e outra precisa decidir se ele entra no catálogo. A pergunta continua a mesma. Quem pode mudar o estado e qual parte do sistema garante que a regra seja cumprida?

## O projeto que vamos construir

Vamos reconstruir o MyMeetings atualizado a partir de uma pasta vazia. O primeiro fluxo completo começa com o cadastro e a confirmação da conta. Depois de entrar, um membro propõe um grupo. Administration recebe a proposta para moderação. Uma pessoa com a permissão necessária aprova, e Meetings aplica a decisão e publica o grupo no catálogo. O ambiente usa .NET 10 LTS, PostgreSQL 18 e Docker Compose desde o primeiro exercício.

O backend é um monólito modular. Registrations cuida do cadastro e da confirmação. UserAccess cuida da conta, da sessão e das permissões. Meetings é dono da proposta e do grupo. Administration é dono da decisão de moderação. O PostgreSQL separa os dados de Meetings, Administration e Payments em schemas próprios. Registrations e UserAccess usam o armazenamento de contas do Identity. A API encaminha comandos e consultas às fachadas, e os módulos trocam eventos para comunicar fatos. Vamos acompanhar a outbox e a inbox pelo ID da proposta e testar o que acontece quando uma entrega é repetida. [Domínio e arquitetura no README original](https://github.com/kgrzybek/modular-monolith-with-ddd/blob/91c8ef24b4cb6ef558c95d8267fa07d68c7059f8/README.md#2-domain)

## Roteiro da reconstrução

1. [Da proposta ao primeiro ambiente](01%20-%20Da%20proposta%20ao%20primeiro%20ambiente.md)
2. [Modele a proposta com Event Storming](02%20-%20Modele%20a%20proposta%20com%20Event%20Storming.md)
3. [Desenhe as fronteiras do monólito modular](03%20-%20Desenhe%20as%20fronteiras%20do%20mon%C3%B3lito%20modular.md)
4. [Abra a primeira entrada HTTP de Meetings](04%20-%20Abra%20a%20primeira%20entrada%20HTTP%20de%20Meetings.md)
5. [Modele a proposta como um agregado](05%20-%20Modele%20a%20proposta%20como%20um%20agregado.md)
6. [Separe escrita e leitura com CQRS](06%20-%20Separe%20escrita%20e%20leitura%20com%20CQRS.md)
7. [Atravesse o pipeline do comando](07%20-%20Atravesse%20o%20pipeline%20do%20comando.md)
8. [Leve a proposta de Meetings até Administration](08%20-%20Leve%20a%20proposta%20de%20Meetings%20at%C3%A9%20Administration.md)
9. [Autorize e aplique a aprovação](09%20-%20Autorize%20e%20aplique%20a%20aprova%C3%A7%C3%A3o.md)
10. [Cadastre, confirme e autentique uma conta](10%20-%20Cadastre%2C%20confirme%20e%20autentique%20uma%20conta.md)
11. [Publique o grupo no catálogo](11%20-%20Publique%20o%20grupo%20no%20cat%C3%A1logo.md)
12. [Organize o primeiro encontro do grupo](12%20-%20Organize%20o%20primeiro%20encontro%20do%20grupo.md)
13. [Abra as inscrições e proteja a última vaga](13%20-%20Abra%20as%20inscri%C3%A7%C3%B5es%20e%20proteja%20a%20%C3%BAltima%20vaga.md)
14. [Cancele inscrições e promova a lista de espera](14%20-%20Cancele%20inscri%C3%A7%C3%B5es%20e%20promova%20a%20lista%20de%20espera.md)
15. [Da cobrança à assinatura ativa](15%20-%20Da%20cobran%C3%A7a%20%C3%A0%20assinatura%20ativa.md)
16. [Projete e reconstrua a consulta de cobranças](16%20-%20Projete%20e%20reconstrua%20a%20consulta%20de%20cobran%C3%A7as.md)
17. [Renove a assinatura e respeite o vencimento](17%20-%20Renove%20a%20assinatura%20e%20respeite%20o%20vencimento.md)
18. [Formalize o contrato HTTP com OpenAPI](18%20-%20Formalize%20o%20contrato%20HTTP%20com%20OpenAPI.md)
19. [Gere o cliente TypeScript e renderize a primeira interface](19%20-%20Gere%20o%20cliente%20TypeScript%20e%20renderize%20a%20primeira%20interface.md)
20. [Cadastre, confirme e aprove pelo navegador](20%20-%20Cadastre%2C%20confirme%20e%20aprove%20pelo%20navegador.md)
21. [Edite no Zed com hot reload no Docker](21%20-%20Edite%20no%20Zed%20com%20hot%20reload%20no%20Docker.md)
22. [Teste as fronteiras com PostgreSQL em Release](22%20-%20Teste%20as%20fronteiras%20com%20PostgreSQL%20em%20Release.md)
23. [Verifique o OpenAPI e o fluxo no Chromium](23%20-%20Verifique%20o%20OpenAPI%20e%20o%20fluxo%20no%20Chromium.md)
24. [Leve as verificações para a CI](24%20-%20Leve%20as%20verifica%C3%A7%C3%B5es%20para%20a%20CI.md)
25. [Acompanhe a proposta com OpenTelemetry](25%20-%20Acompanhe%20a%20proposta%20com%20OpenTelemetry.md)
26. [Faça staging com HTTPS e restaure o PostgreSQL](26%20-%20Fa%C3%A7a%20staging%20com%20HTTPS%20e%20restaure%20o%20PostgreSQL.md)

| Etapa | O que você vai construir e verificar |
| --- | --- |
| Fundação | Desenhar o fluxo com Event Storming e C4, criar a solução .NET 10 em uma pasta vazia e subir a API e o PostgreSQL 18 no Docker. Aplicar a primeira migration com DbUp e conferir o ambiente. |
| Propostas | Modelar o agregado e suas regras, separar comando e consulta com CQRS e proteger o domínio com Clean Architecture na escrita. Testar o comportamento do agregado e a gravação no banco real. |
| Identidade e moderação | Confirmar a conta, entrar com ASP.NET Core Identity e verificar permissões. Implementar a aprovação e acompanhar a publicação do grupo pela outbox e pela inbox. Testar a recusa de um membro sem permissão e duas decisões simultâneas. |
| Encontros e Payments | Evoluir o grupo para encontros, inscrições e lista de espera. Estudar Event Sourcing no contexto de pagamentos e verificar como as projeções são reconstruídas. |
| Interface e desenvolvimento | Expor OpenAPI, gerar o cliente com Orval e construir a interface SSR com TanStack Start e SolidJS. Automatizar o ambiente Docker com hot reload e testar o fluxo no navegador com Playwright. |
| Verificação | Automatizar as fronteiras entre módulos e testar transações, rollback e reentrega em Release com PostgreSQL. Conferir o contrato HTTP e o fluxo no navegador e reunir as suítes no pipeline de CI. |
| Operação | Seguir uma proposta com OpenTelemetry no Grafana. Publicar em staging com HTTPS e testar rollback e restauração do PostgreSQL. |

## Como vamos estudar as decisões

Os diagramas de Event Storming e C4 e os registros de decisão de Kamil Grzybek acompanham os capítulos em que ajudam a entender uma escolha. Quando um desenho refletir a stack da época, a legenda explica esse contexto e um desenho atualizado mostra o que você vai executar. Na proposta, por exemplo, vamos ligar a figura de integração à transação que grava a outbox, acompanhar o processamento em outro módulo e verificar por que uma reentrega não pode publicar dois grupos. [Event Storming e C4 no projeto original](https://github.com/kgrzybek/modular-monolith-with-ddd/blob/91c8ef24b4cb6ef558c95d8267fa07d68c7059f8/README.md#23-event-storming) · [Registros de decisão do autor](https://github.com/kgrzybek/modular-monolith-with-ddd/tree/91c8ef24b4cb6ef558c95d8267fa07d68c7059f8/docs/architecture-decision-log)

Comece em uma pasta vazia. O capítulo 1 cria `mymeetings-livro` e os capítulos 4 a 7 constroem o código pela primeira vez com os arquivos mostrados no texto. Os capítulos 2 e 3 usam o ambiente inicial para praticar as decisões. A partir do capítulo 8, baixe e extraia cada anexo na mesma pasta, na ordem do sumário. As migrations e os exercícios de cada etapa dependem dos arquivos anteriores.

Cada capítulo reúne mapa, decisões de arquitetura e exercícios com um resultado esperado. Quando o exercício pedir outro projeto Compose, mantenha a pasta de código e use o novo nome de projeto para isolar o banco e os containers. A partir do capítulo 21, o Make oferece atalhos para o desenvolvimento, testes e staging.

## Créditos e licença

O código-base e as figuras identificadas como originais vêm de *Modular Monolith with DDD*, de Kamil Grzybek, no commit `91c8ef24b4cb6ef558c95d8267fa07d68c7059f8`. Os exemplos comentados e os laboratórios desta edição indicam o checkpoint usado em cada etapa. [Repositório original](https://github.com/kgrzybek/modular-monolith-with-ddd/tree/91c8ef24b4cb6ef558c95d8267fa07d68c7059f8) · [Licença original](https://github.com/kgrzybek/modular-monolith-with-ddd/blob/91c8ef24b4cb6ef558c95d8267fa07d68c7059f8/LICENSE)

> MIT License
>
> Copyright (c) 2019 Kamil Grzybek
>
> Permission is hereby granted, free of charge, to any person obtaining a copy
> of this software and associated documentation files (the "Software"), to deal
> in the Software without restriction, including without limitation the rights
> to use, copy, modify, merge, publish, distribute, sublicense, and/or sell
> copies of the Software, and to permit persons to whom the Software is
> furnished to do so, subject to the following conditions:
>
> The above copyright notice and this permission notice shall be included in all
> copies or substantial portions of the Software.
>
> THE SOFTWARE IS PROVIDED "AS IS", WITHOUT WARRANTY OF ANY KIND, EXPRESS OR
> IMPLIED, INCLUDING BUT NOT LIMITED TO THE WARRANTIES OF MERCHANTABILITY,
> FITNESS FOR A PARTICULAR PURPOSE AND NONINFRINGEMENT. IN NO EVENT SHALL THE
> AUTHORS OR COPYRIGHT HOLDERS BE LIABLE FOR ANY CLAIM, DAMAGES OR OTHER
> LIABILITY, WHETHER IN AN ACTION OF CONTRACT, TORT OR OTHERWISE, ARISING FROM,
> OUT OF OR IN CONNECTION WITH THE SOFTWARE OR THE USE OR OTHER DEALINGS IN THE
> SOFTWARE.

O capítulo 14 retoma a última vaga do encontro para mostrar quem entra primeiro na lista de espera.
