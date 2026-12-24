# Resma · decisões do produto e da aplicação

[Plano](README.md) · [Capítulos](roteiro.md) · [Bancada](bancada.md) · [Avaliação](provas.md)

Estas são escolhas propostas para a primeira edição. Os nomes de código servem para manter a montagem consistente. Alterar uma regra pede revisão das previsões, dos dados e das provas posteriores.

## O turno de Clara

A empresa **Aurora** vende papelaria. Clara e Davi podem revisar e aprovar orçamentos na Aurora. Nara pode apenas consultar. Bia trabalha na **Maré**, outra distribuidora. Escola Ipê e Clínica Cedro são compradores da Aurora, com tabelas próprias. A Maré usa os mesmos números de ficha e alguns códigos de produto. Empresa do vendedor e cliente que compra são duas decisões diferentes.

| Código na Aurora | Descrição comercial | Preço Ipê v1 | Preço Ipê v2 | Saldo inicial em unidades de venda |
| --- | --- | ---: | ---: | ---: |
| P75-R | Papel A4 75 g/m², uma resma de 500 folhas | R$ 30 | R$ 31 | 15 resmas avulsas |
| P75-C | Papel A4 75 g/m², caixa fechada com 10 resmas | R$ 300 | R$ 300 | 4 caixas |
| P90-R | Papel A4 90 g/m², uma resma de 500 folhas | R$ 39 | R$ 39 | 5 resmas avulsas |
| AZ-C | Caneta azul, caixa com 12 unidades | R$ 24 | R$ 24 | 8 caixas |

A Clínica Cedro paga R$ 32 pela P75-R. A Maré tem sua própria P75-R, por R$ 47 para a Loja Sol. A prova de manutenção do capítulo 40 usa outras empresas, outros contratos e um banco descartável independente. Caixas fechadas e avulsas têm saldos separados. Não abrimos caixas neste exercício. A troca para a tabela v2 ilustra por que o preço de uma caixa não pode ser deduzido do avulso. Não há frete cobrado, tributos adicionais ou desconto no turno. Guardar dinheiro em centavos inteiros, verificar multiplicação e soma e exibir em pt-BR.

| Momento da história | Ação e estado a observar |
| --- | --- |
| Quarta, 10/03/2027, 11h40 | A ficha 7 da Aurora recebe a compra anterior de nove caixas, o pedido atual e a pergunta sobre sexta. A ficha 7 da Maré continua independente. |
| 11h45 | Clara confirma P75-R × 3 e AZ-C × 2. A prévia é 3 × 3.000 + 2 × 2.400 = 13.800 centavos. Ainda falta o bairro. |
| 11h49 | A escola responde “Centro”. O sistema recupera a política 2 e Clara revisa a resposta. A referência a duas caixas de canetas não pode alterar a unidade do papel. |
| 11h50 | Uma alteração autorizada troca a tabela Ipê para v2. Uma tentativa baseada na prévia antiga deve parar mesmo que a revisão digitada por Clara não tenha mudado. |
| 11h52 | Nova prévia de 3 × 3.100 + 2 × 2.400 = 14.100 centavos. O detalhe destaca o acréscimo de R$ 3. Clara aceita a diferença. |
| 11h55 | Aprovação interna e emissão de um comprovante. A resposta se perde depois da transação. Repetir a operação recupera o mesmo resultado. Saldo, registros da Maré e quantidade de envios externos não mudam. |

O relógio das provas é controlado em `America/Sao_Paulo`. A política 1 vale até o início de março. A 2 começa em 01/03/2027 às 00h locais. Usar intervalos com início incluído e fim excluído. A política 2 estima entrega no Centro em dois dias úteis **após a entrada do pedido confirmado na janela**, antes das 12h. A partir das 12h a entrada passa para o próximo dia útil. Sábado e domingo ficam fora. O conjunto fictício não tem feriados na semana estudada.

Na quarta 10/03, uma confirmação hipotética às 11h59 dá sexta 12/03. Ao meio-dia a entrada vai para quinta e o resultado é segunda 15/03. A aprovação interna da cotação não é a confirmação da compra. O texto precisa usar uma condição como “Se o pedido for confirmado antes de meio-dia de hoje, a previsão para o Centro é sexta”. Mostrar o instante de referência e retirar a estimativa vencida.

## Uma tela e um processo web

Utilizar ASP.NET Core com Razor Pages e Minimal APIs no mesmo projeto. O formulário funciona com envio convencional. Uma melhoria progressiva atualiza a sugestão sem limpar a edição. Os dois caminhos usam os mesmos serviços de aplicação. Evitar uma chamada HTTP do processo para si próprio. Separar por assunto dentro de um projeto antes de extrair bibliotecas ou serviços.

```mermaid
flowchart LR
    V["Clara no navegador"] --> P["Razor Pages ou API"]
    P --> A["Identidade, empresa e autorização"]
    A --> R["Rascunho e revisão"]
    R --> L["Leitura assistida"]
    L --> M["Ollama local"]
    R --> C["Catálogo, preço e políticas"]
    C --> D[("PostgreSQL e pgvector")]
    C --> E["Gerador de vetores"]
    E --> M
    A --> F["Aprovação explícita"]
    F --> D
    R --> D
```

Ler o desenho seguindo o 10 do caso 39. O modelo pode propor a quantidade. O revisor associa 10 ao conteúdo da caixa. A aplicação consulta o preço de uma caixa. A aprovação recebe o identificador da revisão confirmada e usa o banco. O processo do modelo não recebe credenciais do banco, funções de escrita nem acesso à sessão.

| Área na árvore futura | Responsabilidade que o leitor introduz |
| --- | --- |
| `src/Resma.Web/Pages` e `wwwroot` | Mensagem original, tabela editável, trecho por campo, pergunta, fontes, comparação de versões, confirmação e comprovante. Um botão por ação. |
| `Comercial` e `Dados` | Dinheiro e embalagem, aplicação das correções, EF Core, migrações, transação e histórico. A unidade de venda identifica o preço. |
| `Leitura` | Estratégias manual, regras e modelo. Transporte tipado, validação de saída, evidências e limites. Aceitar uma sugestão é uma edição revisável. |
| `Catalogo` e `Politicas` | Busca de candidatos, verificação de escopo, versionamento e recuperação de trechos. O saldo inclui a hora da consulta. |
| `Acesso` e `Operacao` | Sessão, permissões, telemetria, limites, verificação de saúde e comandos de manutenção. |
| `tests/Resma.Tests`, `Resma.Avaliacao` e `Resma.Browser` sob `tests/` | Regras, contratos HTTP e banco real, comparação de saídas e jornadas da tela. Começar com um projeto de testes e criar os outros apenas no primeiro uso. |

### Contrato da sugestão

Evoluir em três passos. No 07 o leitor lê um objeto simples. No 08 cada valor ganha uma origem verificável. No 14 a saída separa itens, trechos e perguntas. Exemplo esperado de **uma parte** do caso 39, após interpretar a relação comercial.

```json
{
  "itens": [
    {
      "descricao": "papel A4",
      "quantidade": 1,
      "unidade": "caixa",
      "conteudoInformado": 10,
      "gramatura": null,
      "trecho": "Uma caixa com dez resmas de A4"
    }
  ]
}
```

O exemplo mostra a informação que queremos recuperar. O modelo do ensaio sugeriu dez caixas. O servidor conhece a mensagem original e a revisão de origem. A camada de domínio associa o trecho à ocorrência real e valida a unidade, a especificação, o conteúdo cadastrado e o comprador. Duplicidades ou evidência insuficiente pedem revisão. Não desserializar diretamente em entidades de banco. Preço, empresa, comprador, permissão, desconto e aprovação ficam fora do contrato da IA.

Planejar limites explícitos para os primeiros testes, com mensagens de até 4.000 caracteres, até 10 itens e 1 a 999 embalagens por linha. Testar o valor máximo e o primeiro além dele. Tratar saída truncada como incompleta. Dimensionar o limite de tokens de novo ao passar a várias linhas. O teto de 120 tokens usado na pesquisa só foi ensaiado com uma linha.

### Estado e persistência

```mermaid
stateDiagram-v2
    [*] --> Rascunho
    Rascunho --> Pendente: falta informação
    Pendente --> Rascunho: chega uma correção
    Rascunho --> Revisado: vendedor confere linhas e pendências
    Revisado --> Rascunho: edição ou condições alteradas
    Revisado --> Aprovado: confirmação e transação
    Aprovado --> [*]
```

Permitir salvar uma ficha incompleta. Uma sugestão nunca promove o estado comercial. Alterar o comprador ou uma linha invalida a prévia. Um conflito externo torna a revisão anterior inapta para aprovação. A resposta apresenta a diferença e a próxima revisão só nasce com nova leitura e confirmação. Um documento aprovado é imutável. Uma nova negociação ganha outro identificador.

| Registros | Vínculo que precisa sobreviver |
| --- | --- |
| Empresa, vínculo de usuário, comprador | O servidor resolve a empresa de trabalho e confirma o vínculo em cada ação protegida. Relacionamentos incluem empresa para impedir referência cruzada. |
| Rascunho, mensagem, linha | Chave por empresa e ficha, número estável de linha e ordem da conversa. Cada edição aceita incrementa a revisão uma vez. |
| Tentativa e sugestão | Revisão de origem, estratégia, modelo, versão da instrução, campos propostos e decisão. Resposta inválida não substitui a última revisão salva. |
| Produto, embalagem, tabela, saldo | Preço por comprador, unidade e vigência. A versão da tabela muda na mesma transação que altera as regras. A consulta não reserva estoque. |
| Documento, trecho e geração de vetor | Empresa, fonte, versão, intervalo, seção e conteúdo. Modelo e versão da preparação identificam o espaço vetorial. Guardar a geração anterior até validar a troca. |
| Revisão comercial, aprovação, comprovante e histórico | Retrato dos itens, versões utilizadas, autor, data, valor, decisão e uma chave por intenção. Unicidade por empresa, ficha e revisão aprovada. |

## Operações observáveis

As rotas são metas de construção. Os testes chamam a API diretamente e também passam pela página. Respostas de erro incluem um código estável de negócio, a pendência relevante e um identificador de acompanhamento, sem reproduzir o texto do cliente nos logs.

| Introdução | Contrato de chegada | Sinal que distingue a falha |
| --- | --- | --- |
| 01–03 | `GET /turno`, `POST /previas`, `GET /mesa` | O cálculo completo traz centavos. A prévia pendente traz total nulo e motivo. Entrada estruturalmente inválida recebe 400. |
| 06–10 | `POST /sugestoes` sobre texto avulso no laboratório | 200 com proposta ou pendência. Falha do provedor preserva o texto da página. Ao introduzir fichas, substituir o caminho avulso pelo autorizado e provar a retirada da rota anterior. |
| 11–15 | `POST /orcamentos`, `GET` e `PUT /orcamentos/{id}`, `POST /orcamentos/{id}/sugestoes` | 201 ao criar. A partir do 15, edição com `If-Match` ausente recebe 428, revisão antiga recebe 412. A página traduz a revisão do formulário na mesma precondição de aplicação. |
| 16–20 | `GET /catalogo?q=…` com comprador autorizado e filtros | 200 com candidatos ou lista vazia. Redigir os logs sem o termo da consulta. Não devolver dados descartados de outra empresa. |
| 21–25 | `POST /orcamentos/{id}/respostas` | Referências elegíveis ou motivo da abstenção. Resposta não muda o preço e não envia mensagens. |
| 26–28 | `POST /orcamentos/{id}/revisoes` e `POST /orcamentos/{id}/aprovacoes` | Pendência impede aceite com 422. Condição comercial alterada dá 409. Aprovação cria com 201 e repetição idêntica retorna 200 com o mesmo comprovante. |
| 29–35 | `GET /orcamentos/{id}/historico` e limites das rotas assistidas | 401 sem autenticação na API, 403 sem papel suficiente dentro da empresa, 404 para recurso alheio. Saturação da cota dá 429. Modelo indisponível dá 503 na função assistida. |
| 36–39 | `GET /saude/vida` e `GET /saude/pronta` | A aplicação pode estar viva com banco indisponível. A prontidão exige esquema utilizável. A falta do modelo degrada a sugestão e preserva a mesa manual. |

Aplicar o controle de acesso a todas as operações comerciais a partir do 12. Exigir proteção contra falsificação de requisições nas mutações com cookie, incluindo as originadas por JavaScript. Renderizar texto de IA sem executar marcação recebida. A identidade didática selecionável fica restrita à bancada inicial. A configuração de entrega deve rejeitá-la e usar autenticação por cookie do ASP.NET Core Identity com contas fictícias provisionadas para o ensaio. Validar as combinações com duas sessões. [Autorização por recurso](https://learn.microsoft.com/en-us/aspnet/core/security/authorization/resourcebased?view=aspnetcore-10.0) e [proteção de formulários](https://learn.microsoft.com/en-us/aspnet/core/security/anti-request-forgery?view=aspnetcore-10.0).

## O instante que decide a aprovação

1. A página cria uma chave antes de confirmar e a conserva na repetição. O servidor revalida o usuário e o acesso à ficha. Restringir a chave à empresa, identidade e operação. Comparar também o conteúdo da intenção, incluindo ficha e revisão.
2. Iniciar a transação e serializar a decisão da ficha. Consultar a intenção já concluída **antes** de rejeitar uma nova gravação por estado aprovado. Uma repetição idêntica devolve o comprovante anterior. Reutilizar a chave com outro conteúdo gera conflito.
3. Para uma intenção nova, exigir revisão corrente, estado adequado e nenhuma dúvida comercial aberta. Reler a tabela de preços, a política e as versões de referência no instante da decisão. Definir uma ordem de bloqueio compartilhada com os escritores, inclusive na troca de uma tabela inteira. Uma linha de controle por empresa e tabela evita depender de bloquear uma versão futura que ainda não existe.
4. Se houver divergência, devolver o motivo sem comprovante. Caso contrário, inserir o registro único, o retrato comercial e o evento e confirmar juntos. Uma colisão de unicidade exige desfazer a transação e reler o resultado autorizado em contexto limpo. Preservar a chave enquanto o comprovante fizer parte do histórico deste exercício.
5. Interromper a resposta **depois** da confirmação para testar o caso de recuperação. Conferir que a contagem, o identificador e os valores permanecem corretos em outra conexão. A leitura narrativa deve separar perda da resposta de falha anterior à gravação.

A comparação da revisão usa [concorrência otimista do EF Core](https://learn.microsoft.com/en-us/ef/core/saving/concurrency). A coordenação entre escritores exige ensaio com duas conexões e exame dos [bloqueios do PostgreSQL](https://www.postgresql.org/docs/18/explicit-locking.html). O experimento vetorial não exercitou essas garantias.

## Fronteiras do livro

O ensino de funções começa por uma chamada direta. Uma ferramenta de consulta só entra para comparar o comportamento. A fonte de autorização continua no servidor. Tratar texto de usuário, documento recuperado e resultado de modelo como dados não confiáveis. Usar chamadas pequenas, com acesso mínimo e escopo de leitura. [Ferramentas no cliente .NET](https://learn.microsoft.com/en-us/dotnet/ai/ichatclient) e [recomendações da OWASP](https://genai.owasp.org/llmrisk/llm062025-excessive-agency/).

Como extensão após a prova final, discutir outro provedor, extração de anexos ou compartilhamento de ferramentas via MCP. Treinamento de modelos, automação autônoma de vendas, integrações comerciais reais, faturamento e Kubernetes ficam fora da montagem principal. A primeira pergunta para uma nova tecnologia será qual falha concreta a aplicação já não resolve.
