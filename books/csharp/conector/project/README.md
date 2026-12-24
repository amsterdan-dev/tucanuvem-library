# Conector · decisão de publicação

Duas redes recebem o total confirmado do caixa. A primeira continua com o programa em Go da semana passada. A outra precisa representar um valor maior do que o campo antigo comporta e já consegue instalar uma atualização. A operadora só pode liberar a mudança se as duas enxergarem o valor acordado e um aviso reenviado não causar uma segunda ação. O nome vem do trabalho de ligar sistemas com ritmos diferentes. Ponte sugeriria uma única passagem durante a migração. Aqui os dois lados continuam operando.

O aluno já trabalha com C#, SQL básico e requisições HTTP. Pauta ensina rotas e controle de concorrência. Avisos aprofunda mensageria. Neste projeto os contratos com parceiros, o processo de migração e a reação do consumidor decidem o que vale a pena manter. As lojas, os pedidos, os horários e os pagamentos são fictícios. A progressão parte de uma previsão em papel e termina em um ensaio com clientes gerados de verdade. O portal ensina em ambiente local. Não ofereça este laboratório como serviço de internet.

## Mapa da construção

Cada etapa usa a anterior. O modo de erro altera uma hipótese e o modo de aula restaura o comportamento. O último teste retoma os efeitos em outra conexão.

| Capítulo | Estado, mudança e previsão | Onde a prova falha e como volta | Outra decisão |
| --- | --- | --- | --- |
| 01 | Fechamento manual, contrato de consulta em centavos | Ausência da unidade. Exigi-la no documento | Peso de uma encomenda |
| 02 | O contrato ganha rota no Kestrel | Relatório inexistente retorna sucesso. Distinguir 404 | Conta vazia |
| 03 | Um programa em Go lê o fechamento | Renomear o campo obrigatório quebra a leitura. Manter o formato | Cadastro antigo |
| 04 | Um valor passa a incluir pendências | O esquema aceita, o caixa discorda. Comparar com o recibo | Prazo de entrega |
| 05 | Consultas paginadas em ordem estável | Um empate esconde uma venda. Guardar critério e desempate | Mensagens |
| 06 | Versão nova em TypeScript com unidade explícita | Arredondar perde um centavo. Preservar inteiro decimal | Medidas |
| 07 | Comunicar depreciação e retirada separadamente | Uma chamada antiga deixa de funcionar cedo. Manter até a migração | Bibliotecas |
| 08 | Criar exportação por parceiro e chave | Mesma chave com outro corpo. Confrontar o significado | Inscrições |
| 09 | Aceitar linhas independentes em lote | Só o status do lote esconde a recusa. Anotar posição | Importação |
| 10 | Progresso e endereço de consulta antes do resultado | Relatar sucesso cedo. Inspecionar o estado persistido | Transcodificação |
| 11 | Recuperar o trabalho após abandonar uma concessão | Processo atrasado grava no lugar do sucessor. Conferir a geração | Impressão |
| 12 | Autenticar um aviso com hora e corpo | Um byte trocado precisa ser detectado antes do efeito | Notificação escolar |
| 13 | Responder após gravar o recebimento | Um segundo envio duplica o alerta. Unificar registro e efeito | Entregas |
| 14 | Controlar a taxa por parceiro | Um cliente barulhento bloqueia o vizinho. Particionar | Buscas caras |
| 15 | Publicar um portal que usa o contrato | O link antigo chama uma versão inválida. Testar a chamada | Documentação interna |
| 16 | Repetir a entrega durante a mudança | Uma resposta perdida mascara dois efeitos. Comparar os dois caixas e o banco | Bilhetagem |

## Reconstrução e material

Leia o [sumário](../pt-br/Sum%C3%A1rio.md) e extraia o pacote em uma pasta vazia. Mantenha o mesmo terminal e anote o nome de projeto exibido. Para retomar, exporte o nome anotado. Gere outro para uma cópia nova. Duas cópias com o mesmo nome compartilham o banco que as aulas reinicializam. O script de validação compara os arquivos e todos os blocos C# com o que o estudante recebe. Também confronta os trechos integrais do contrato, Dockerfile, clientes e portal. O laboratório usa imagens públicas, dados sintéticos, autenticação simulada e PostgreSQL em rede interna de confiança. A preparação limpa apenas as tabelas descartáveis deste exercício. O portal não recebe acesso ao banco. Não conecte o laboratório a serviços reais.

```bash
sufixo=$(docker run --rm --network none --entrypoint cat mcr.microsoft.com/dotnet/sdk:10.0.405 /proc/sys/kernel/random/uuid) || exit 1
export COMPOSE_PROJECT_NAME="conector-${sufixo:?}"
echo "$COMPOSE_PROJECT_NAME"
docker compose build dev
docker compose up -d --wait db
docker compose run --rm -T dev bash montar 01 aula
docker compose run --rm -T dev bash validar
docker compose -f compose.portal.yaml run --rm -T -p 127.0.0.1:5081:5081 portal bash montar 15 aula portal
```

Encerre o portal com Ctrl+C. A versão abreviada preserva `./m dotnet`, `./m shell`, `./m portal`, `./m aula NN`, `./m erro NN` e `./m sql`. Na raiz do acervo execute `bash .github/validar-livro.sh conector`. Para remontar o pacote a partir da referência, execute em `project` a lista positiva. O código gerado de terceiros permanece no ambiente de construção, fora do pacote.

```bash
docker run --rm --network none --user "$(id -u):$(id -g)" \
  -v "$PWD:/livro:ro" -v "$PWD/../pt-br/arquivos:/saida" -w /livro \
  mcr.microsoft.com/dotnet/sdk:10.0.405 bash -eco pipefail \
  'bash scripts/arquivos | tar --mtime=@0 --owner=0 --group=0 --numeric-owner -T - -cf - | gzip -n > /saida/conector.tar.gz'
```

## Parecer técnico e pedagógico de 19/12/2026

- **Contratos.** SDK .NET 10.0.405, PostgreSQL 18.7, Npgsql 10.0.4, OpenAPI Generator 7.18.0, Go 1.27.5, TypeScript 5.9.3 e Node 26.15.1. As duas descrições OpenAPI cobrem a consulta do fechamento. Os demais recursos são experiências adjacentes com descrição no texto. Uma resposta incompatível falhou no leitor Go. A mesma estrutura com 1.090 centavos foi aceita pelo leitor e recusada pela regra independente de 790. O valor de fronteira em v2 separou intenção e arredondamento. As referências técnicas estão vinculadas às decisões no texto.
- **Persistência.** Um ensaio em volume reaproveitado expôs ausência da coluna de resultado. A preparação passou a usar adição condicional e o teste lê o CSV antes e depois do estado final. Repetidos os capítulos 08 a 11 com a tabela anterior. Os 16 percursos passaram também na reconstrução do pacote em rede e volume novos, incluindo as 16 falhas específicas e a volta ao estado esperado.
- **Avisos.** Um byte trocado foi recusado. Uma entrega legítima perdeu a resposta após o primeiro efeito. Um erro na loja produziu um evento e dois alertas. Uma identidade nova por tentativa no emissor produziu dois eventos e dois alertas. A correção produziu duas chamadas, uma entrada e um alerta, também com ambos os clientes interpretando o mesmo valor. Os testes simulam turnos no mesmo processo com Kestrel e conexões próprias. Não cobrem hospedagem pública do parceiro, segredo persistente, rotação entre processos, coordenação de cotas globais ou disponibilidade remota.
- **Leitura e autoria.** A introdução começa pelos quatro papéis. O exercício da versão antiga oferece uma falha de forma diferente da troca de significado. As respostas vêm após as tentativas e o último exercício transfere a decisão para bilhetagem. Revisão assistida por IA, sem leitura-piloto humana. Foram inspecionados os quatro diagramas autorais e o camaleão em fundo #004A45.
- **Navegador.** Chromium em Docker conferiu o portal em 360 px escuro e 1.150 px claro, incluindo Enter, as duas versões e 404. Na prévia da biblioteca foram verificadas 17 páginas e seis recursos, 45 blocos de código, 96 destinos internos com repetições e cópia pelo teclado nos 16 capítulos, tanto em 360 px claro quanto em 1.280 px escuro. Busca sem acento por camaleão e desenho em 1.250 e 369 px, hover e saída rápida, foco, Enter, pausa, redução de movimento, toque, estante sem imagem e sem JavaScript.

## Aula 05 · continuação e destino

A prova local distingue indicação JSON e HTTP 302, rejeita a troca de rota antes da visita e exige a consulta válida completa. O padrão de [AllowAutoRedirect](https://learn.microsoft.com/dotnet/api/system.net.http.httpclienthandler.allowautoredirect?view=net-10.0) é alterado no cliente de laboratório. O limite é deliberado para este diário e não cobre autorização do parceiro nem a política dos clientes gerados.
