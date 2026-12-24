# Resma · o que provar antes de avançar

[Plano](README.md) · [Roteiro](roteiro.md) · [Contratos](arquitetura.md) · [Bancada](bancada.md) · [40 mensagens e resultados](casos.csv)

## Evidências

**Estudo preparatório de 24/12/2026.** Os resultados deste bloco foram observados em laboratórios temporários. Eles reduzem incertezas de engenharia. A aplicação, os capítulos e os testes integrados do Resma ainda precisam ser construídos. As versões são as da pesquisa e devem ser conferidas ao iniciar a escrita.

### 1. Ler pedidos em português

Uma Minimal API em ASP.NET Core com alvo net10.0 recebeu as mensagens por HTTP. Foram ensaiadas duas regras em C# e duas chamadas tipadas via Microsoft.Extensions.AI 11.1.0, OllamaSharp 5.5.7 e Ollama 0.40.22. Modelo de texto `qwen3:0.6b`, identificador curto `7df6b6e09427`, Q4_K_M, CPU, temperatura 0, semente solicitada 42, limite de 120 tokens e raciocínio estendido desativado. Instrução direta para extrair quantidade de embalagens, unidade e gramatura, com ausência explícita. A segunda variante acrescentou três exemplos e orientações sobre correções e números irrelevantes. Mudaram duas coisas de uma vez. O resultado não isola o efeito dos exemplos.

| Método no arquivo | Lote A | Lote B | Exato | Quantidade | Unidade | Gramatura |
| --- | ---: | ---: | ---: | ---: | ---: | ---: |
| `regra` · primeira ocorrência numérica e unidade reconhecida | 13/20 | 9/20 | 22/40 | 24 | 37 | 39 |
| `dicionario` · números por extenso e correções | 19/20 | 12/20 | 31/40 | 33 | 38 | 39 |
| `direto` · instrução direta | 13/20 | 11/20 | 24/40 | 34 | 33 | 35 |
| `exemplos` · instrução ampliada | 13/20 | 9/20 | 22/40 | 28 | 34 | 38 |

Cada linha de `casos.csv` contém uma mensagem fictícia, o gabarito e quatro trios de valores. Arquivo UTF-8 separado por vírgula com campos entre aspas quando necessário. Célula vazia significa ausência de número. A unidade `incerta` indica embalagem não determinada. Uma gramatura de 75 significa 75 g/m². O gabarito mede a leitura do pedido, inclusive quantidade implícita, sem autorização para criar documento. Um resultado exato exige os três campos iguais, incluindo o singular da unidade.

A regra ampliada foi ajustada depois de ver A. No lote B, ela e a IA direta acertaram juntas em 6, só a regra em 6, só a IA em 5 e nenhuma em 3. Aceitar o plural do caso 38 leva a IA direta de 11 a 12 em B. A normalização foi decidida após a leitura do erro. Conservar as duas contagens. O caso 40 continuou errado em todos os métodos.

Na primeira rodada completa foram 160 respostas HTTP 200, 80 delas com inferência. Na repetição em outro SDK descartável sobre o mesmo servidor de modelo, todos os campos voltaram iguais. Isso não garante o mesmo resultado com outras versões, idiomas ou máquinas. A amostra foi construída para revelar falhas e não estima a frequência de erros em uma distribuidora.

### 2. Procurar candidatos em contêineres

Compose v5.8.1, SDK 10.0.405, EF Core e Relational 10.0.16, Npgsql.EntityFrameworkCore.PostgreSQL 10.0.4, Pgvector.EntityFrameworkCore 0.3.0, `pgvector/pgvector:1.0.0-pg18` com PostgreSQL 18.7 e extensão 1.0.0. Conferido em Linux x86-64. O gerador `qwen3-embedding:0.6b` retornou 1.024 dimensões. Identificador completo observado em Ollama 0.40.22 com o cliente da prova anterior.

```text
ac6da0dfba84a81fdbfbaf330198c33cd77c4cdfc53e8bc50eb581914a15621d
```

A tarefa de obtenção do modelo terminou antes do cliente. O teste temporário usou EF Core com `UseVector`, criou a extensão na base isolada, gerou cinco vetores em lote e ordenou por distância de cosseno, com ID como desempate. Foi usada uma tabela nova por conveniência de ensaio. Na montagem do livro, usar migrações, contas distintas e coluna com dimensão verificada.

| ID | Empresa | Texto enviado ao gerador |
| --- | --- | --- |
| 1 | A | Resma de papel A4 75 g |
| 2 | A | Caixa de papel A4 75 g |
| 3 | A | Resma de papel A4 90 g |
| 4 | A | Caneta azul |
| 5 | B | Mesmo vetor da consulta “sulfite para impressora”, inserido deliberadamente como controle |

O teste sem escopo retornou `5, 4, 1`. Cortar em três e descartar o registro B depois deixou `4, 1`. Filtrar A antes do limite produziu `4, 1, 3`. A contraprova verificou a perda de uma vaga e a recuperação de três itens autorizados. A caneta ficou antes do papel entre os resultados de A. Isso motiva duas aulas diferentes, uma sobre a qualidade da busca e outra sobre escopo. A ordem observada em uma consulta pequena não autoriza conclusões sobre todos os modelos. Nunca retirar o filtro de uma base real para repetir o controle.

A faixa automática de redes estava esgotada. O ensaio funcionou com a opção de sub-rede temporária da bancada oficial. Os volumes do banco e dos pesos e a rede do teste foram retirados ao terminar. Para repetição futura, escolher uma faixa livre no próprio ambiente se necessário. Não alterar redes alheias.

### 3. Separar SDK de execução

Em diretório descartável com espaços, uma composição de desenvolvimento gerou uma solução `.slnx` e um projeto web vazio, restaurou com trava de versões e publicou em Release. SDK e arquivo de saída usaram UID 1000. Outra composição montou apenas a publicação em leitura, iniciou `mcr.microsoft.com/dotnet/aspnet:10.0.16` como usuário `app` e consultou a aplicação pelo nome interno do serviço. A conexão inicial encontrou o processo ainda sem escuta e a repetição retornou `Hello World!`. A prova motiva a espera de prontidão no capítulo 37. Não foi construída uma imagem final do Resma nem exercitada uma entrega remota.

Os ensaios de SDK, runtime e vetores usaram a [bancada descartável da Tucanuvem](https://github.com/amsterdan-dev/tucanuvem/blob/37fe7e2d1772752eff90e693925fad13ca637c8a/docs/entrega-local.md). O SDK emitiu um aviso de verificação de workloads. As restaurações e execuções utilizadas concluíram com sucesso. O laboratório não dependeu de workload adicional.

## Como provar cada mudança

O [roteiro](roteiro.md) identifica a decisão, a montagem, a prova e a transferência de cada um dos 40 capítulos. Ao implementar, dar a cada ficha um registro em `project/README.md` com estado anterior, arquivos tocados, comando integral e atalho, entrada, saída, efeito persistido, defeito escolhido, retorno previsto, recuperação e limite. Em etapas sem banco, registrar o que a pessoa vê antes e depois de reiniciar. Acrescentar diagramas atualizáveis quando sequência ou estado forem decisivos.

Para cada parte, executar a montagem acumulada primeiro numa pasta vazia. Congelar a etapa que passou. Introduzir **um defeito reversível em uma cópia**, observar a asserção específica, corrigir e repetir. Falha de download, compilação ou conexão não serve como prova de erro comercial. Teste e aplicação não podem calcular o esperado pela mesma função. Preservar um exemplo positivo para impedir que uma solução que recusa tudo seja aprovada.

| Capítulos | Evidência na passagem | Defeito que precisa aparecer | O que continua válido |
| --- | --- | --- | --- |
| 01–05 | Resposta da API, preços em centavos, texto e modelo identificado | Tratar embalagem ausente como caixa | A prévia manual de duas resmas continua em R$ 60 |
| 06–10 | Entrada do cliente de teste, saída bruta, validação e gabarito | JSON válido com quantidade errada passa no teste de formato | A linha correta continua editável |
| 11–15 | Leitura SQL em outra conexão e duas revisões concorrentes | Resposta da revisão 2 reaparece após a 3 | Releitura correta da ficha 7 da outra empresa |
| 16–20 | Código, consulta, candidatos elegíveis e geração ativa | Filtrar após o limite, perder uma vaga ou misturar espaços vetoriais | O código exato continua disponível sem modelo |
| 21–25 | IDs e versões das fontes, consultas registradas e cálculo do prazo | Citar a política certa para garantir entrega indevida | A resposta condicional continua possível |
| 26–30 | Comprovante, evento, valor e jornada em dois contextos | Sucesso HTTP após repetição acompanhado de dois efeitos | Mesmo comprovante após reinício e saldo preservado |
| 31–35 | Consumo, duração, correções, falhas e decisão documentada | Uma média boa oculta erro de quantidade ou dados nos logs | O vendedor conclui a revisão manual |
| 36–40 | Identidade da imagem, teste pelo proxy, base restaurada e defesa final | Reverter a base apaga comprovante novo ou mascara a causa do valor | A revisão anterior compatível lê os documentos do turno |

### Três níveis de observação

**Software.** A suíte de regressão usa clientes controlados para produzir ausência, recusa, interrupção, objeto incorreto, resposta tardia e chamada de ferramenta. Vetores de controle garantem classificação reproduzível. PostgreSQL e o navegador das integrações são reais e rodam em contêineres. Verificar os efeitos por outra sessão. Nenhum teste de disponibilidade pode substituir uma asserção de negócio.

**IA real.** Identificar modelo, parâmetros, instrução, tamanho do contexto, geração do índice, lote, CPU, memória e estado de aquecimento. Mostrar no relatório quando o modelo não foi executado. Fixar a lista de perguntas antes da rodada. Repetir casos críticos três vezes por configuração e guardar divergências, duração e quantidades de tokens quando disponíveis. Para comparar instruções, variar uma coisa por vez. Avaliar uma ferramenta chamada pelo modelo separadamente de uma invocação simulada.

**Pessoas.** Uma simulação verifica o instrumento de medição. Só um piloto consentido com usuários permite falar de tempo poupado. Alternar a ordem de digitação, regras e IA, com mensagens de dificuldade equivalente. Contar propostas erradas aprovadas, desistências, tempo até revisão correta e correções por campo. Guardar dados mínimos, sem mensagens reais no material público.

### O lote C do capítulo 34

O arquivo de 40 mensagens já foi estudado. Não chamá-lo de amostra inédita. Antes de ajustar a versão candidata, preparar com outro revisor um terceiro conjunto autoral e guardar o gabarito separado do código que chama o modelo. Propor seis grupos com quatro pares cada, total de 48 mensagens. Cada par muda uma única condição relevante.

| Grupo | Mudar entre as duas metades do par | Evidência |
| --- | --- | --- |
| Unidade e conteúdo | Quantidade de embalagens ou itens por embalagem | Valor e unidade comercial |
| Tempo e correção | Referência histórica ou retificação atual | Linha vigente e trecho |
| Ausência e ambiguidade | Campo ausente ou explicitamente fornecido | Pergunta necessária e abstenção indevida |
| Vários produtos | Um segundo produto ou uma característica da primeira linha | Cobertura de itens e omissões |
| Catálogo e contratos | Identidade autorizada ou especificação compatível | Produto elegível e preço correto |
| Documento e prazo | Instante, bairro ou versão da fonte | Trecho aplicável e estimativa condicional |

Definir previamente quais saídas são aceitáveis e quais exigem esclarecimento. Para busca apresentar acertos entre os três primeiros por consultas com resposta possível. Medir separadamente quantas consultas sem resposta geraram um candidato indevido. Para RAG registrar presença do trecho, apoio nas afirmações e omissão de condições em colunas distintas. Não somar um erro de plural e uma aprovação indevida em uma única nota.

A regra para uma versão candidata é bloquear qualquer falha de isolamento ou gravação sem autorização. Nenhum erro conhecido pode alterar silenciosamente preço, unidade, valor ou quantidade confirmada. Uma sugestão ruim que foi interceptada entra no relatório de qualidade. Promover a IA somente nos cenários em que a comparação sustentar o ganho pretendido. Sem evidência humana, a economia de tempo continua sendo hipótese.

## Formatura

Entregar ao estudante o sintoma de R$ 720 e o pedido da manutenção. Reservar às respostas comentadas a decomposição dos dois caminhos. A análise deve distinguir as seguintes situações.

| O que a pessoa mostra | Como aceitar |
| --- | --- |
| Entendeu a intenção | Identifica a vistoria de oito e a limpeza de três. Mostra qual trecho originou a quantidade. |
| Localizou a primeira divergência | Distingue 8 × R$ 90 de 3 × R$ 240, verificando separadamente a origem da quantidade e a autorização do contrato. |
| Corrigiu e protegeu | Reproduz o defeito, obtém 3 × R$ 90 = R$ 270 e conserva o orçamento original da distribuidora. Um acesso alheio falha sem revelar o preço. |
| Consegue operar | Demonstra reinício, reenvio, recuperação do comprovante e atendimento sem o modelo. |
| Sabe escolher | Explica onde uma regra simples basta, quando a IA ajudou, como medir uma regressão e qual resultado a faria abandonar a solução. |

## Antes de publicar

1. Com autorização de redação, criar ficha local em `draft` e desenvolver o projeto e o texto de cada capítulo juntos. A cada etapa, concluir controle, falha e recuperação. Toda parte recomeça também de uma cópia limpa. Não exigir o CSV do planejamento, o clone de referência ou um arquivo privado. Ensinar a montar os dados necessários nas próprias páginas.
2. Confirmar a [seleção dos projetos](../../../.github/selecionar-livros.sh), o [executor](../../../.github/validar-livro.sh) e os [testes técnicos](../../validacao.md). Na revisão atual, `compose.editorial.yaml` conduz ao serviço `livro` e o caminho genérico encerra ali. Todas as verificações prometidas como automáticas devem estar cobertas por esse serviço e suas dependências ou por outra etapa explicitamente integrada e testada. Não montar o socket para orquestrar o Docker de dentro do serviço.
3. Com as páginas completas, aplicar [duas rodadas de reconstrução](../../metodologia/montagem.md#regra-permanente-de-reconstrução). Três leitores independentes recebem só páginas e Docker. Congelar tentativas, comparar, corrigir e entregar a outros três sem histórico. Registrar o que cada turma conseguiu, o que precisou inferir e quais partes ficaram sem prova. Este plano interno não constitui nenhuma dessas rodadas.
4. Rever acessibilidade, licenças, avisos editoriais, capa e identidade, links, dois temas e leitura sem sessão em cópia de prévia. Revisar versões oficiais e registrar o ambiente realmente utilizado. Na inclusão pública, inserir `Resma` na ordem do leitor após Balcão se o nível continuar compatível, regenerar a lista e executar as verificações dos dois clones. Distinguir implantação da aplicação de estudo de publicação do livro na Tucanuvem.
5. O plano original terminava nesta etapa local. A produção foi autorizada posteriormente. Consultar o [parecer da edição](../../metodologia/auditoria-resma-projeto-livro.md) antes de publicar.

## Leituras que sustentam as decisões

- A sequência de controle e contraprova segue [Tarifa 6](../../../books/csharp/tarifa/pt-br/06%20-%20O%20teto%20que%20esconde%20um%20erro.md) e [Expedição 16](../../../books/csharp/expedicao/pt-br/16%20-%20A%20linha%20executada%20e%20o%20erro%20invis%C3%ADvel.md). A separação por empresa e a recuperação do comprovante seguem as perguntas de [Arquivo 3](../../../books/csharp/arquivo/pt-br/03%20-%20Administradora%20de%20qual%20organiza%C3%A7%C3%A3o.md) e [Ingressos 7](../../../books/csharp/ingressos/pt-br/07%20-%20O%20recibo%20que%20n%C3%A3o%20chegou.md). O pacote final toma [Virada 5](../../../books/csharp/virada/pt-br/05%20-%20A%20imagem%20que%20vai%20para%20a%20rua.md) como referência.
- O fluxo comercial foi inspirado na [documentação do Business Central](https://learn.microsoft.com/en-us/dynamics365/business-central/sales-order-agent). O [assistente do eShopSupport](https://github.com/dotnet/eShopSupport/blob/1a772ff84f750167c020fc8b678b7433290ba783/src/Backend/Api/AssistantApi.cs) e o [catálogo do eShop](https://github.com/dotnet/eShop/blob/f75cb1d7f56b6a65dbe0eb578a3e8317a542d6bd/src/Catalog.API/Apis/CatalogApi.cs#L286-L340) servem para comparação. A implementação proposta é autoral.
- Para os capítulos 05 a 10, conferir [IChatClient](https://learn.microsoft.com/en-us/dotnet/ai/ichatclient), [retorno estruturado em C#](https://learn.microsoft.com/en-us/dotnet/api/microsoft.extensions.ai.chatclientstructuredoutputextensions.getresponseasync), [esquema no Ollama](https://docs.ollama.com/capabilities/structured-outputs) e [modelo de texto](https://ollama.com/library/qwen3:0.6b).
- Para 16 a 25, conferir [modelo de vetores](https://ollama.com/library/qwen3-embedding:0.6b), [API de embeddings](https://docs.ollama.com/api/embed), [pgvector](https://github.com/pgvector/pgvector), [integração com EF Core](https://github.com/pgvector/pgvector-dotnet) e [RAG no .NET](https://learn.microsoft.com/en-us/dotnet/ai/conceptual/rag).
- Para operação e evolução, rever [limites no ASP.NET Core](https://learn.microsoft.com/en-us/aspnet/core/performance/rate-limit?view=aspnetcore-10.0), [avaliação em .NET](https://learn.microsoft.com/en-us/dotnet/ai/evaluation/libraries) e [suporte oficial](https://dotnet.microsoft.com/en-us/platform/support/policy/dotnet-core).
