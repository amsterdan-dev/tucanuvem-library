# Sonda · guia do projeto e reconstrução editorial

[Sumário em português](../pt-br/Sum%C3%A1rio.md) · [Padrão didático](../../../../docs/didatica.md) · [Validação do acervo](../../../../docs/validacao.md)

Os 15 capítulos estão implementados e validados localmente. O mapa ao fim do guia associa cada etapa a uma prova e a um exercício de transferência. Comece pelo capítulo 1 se quiser aprender a montar a bancada. Esta pasta guarda a referência e as provas privadas. O leitor encontra todos os arquivos de estudo nos próprios capítulos.

## Conferência manual em uma cópia de trabalho

O atalho `m` respeita `DEV_UID` e `DEV_GID` quando definidos. Depois de exportar os IDs e montar a imagem, confira a permissão com `docker compose run --rm -T dev sh -c 'id && ls -nd /work && test -w /work'`. No Docker rootless, se seu diretório aparecer como `0:0` dentro do contêiner e a escrita falhar, use `export DEV_UID=0 DEV_GID=0` no lugar da exportação abaixo, apenas nessa sessão rootless. Confira novamente. Para voltar aos valores automáticos, use `unset DEV_UID DEV_GID`.

Use um Bash sem privilégios na raiz de `project/`. Editor e Docker com Compose para Linux são suficientes. O primeiro build precisa de rede. As aplicações de estudo trabalham com dados fictícios. Nenhum contêiner usa o socket do Docker. A imagem reúne SDK, Chromium e ferramentas de rede. A bancada é de desenvolvimento. O servidor de nomes, a autoridade de laboratório e as rotas de diagnóstico foram desenhados para este ambiente isolado.

```bash
export COMPOSE_PROJECT_NAME=sonda-manual
export DEV_UID="${DEV_UID:-$(id -u)}" DEV_GID="${DEV_GID:-$(id -g)}"
docker compose build
docker compose run --rm -T dev dotnet --version
docker compose up -d --wait --force-recreate feira
docker compose port feira 8080
docker compose run --rm -T dev node testes/tela.cjs
docker compose run --rm -T dev dotnet run --project Sonda -- pontas
docker compose run --rm -T dev bash dns/prova.sh
docker compose run --rm -T dev dotnet run --project Sonda -- eco tcp
docker compose run --rm -T dev dotnet run --project Sonda -- eco udp
docker compose run --rm -T dev dotnet run --project Sonda -- tcp feira
docker compose run --rm -T dev dotnet run --project Sonda -- tcp pronta
docker compose run --rm -T dev dotnet run --project Sonda -- tls ok
docker compose run --rm -T dev dotnet run --project Sonda -- bytes ok
docker compose run --rm -T dev node testes/metodos.cjs
docker compose run --rm -T dev node testes/contrato.cjs
docker compose run --rm -T dev node testes/proxy.cjs
docker compose run --rm -T dev node testes/cache.cjs
docker compose run --rm -T dev dotnet run --project Sonda -- versoes
docker compose run --rm -T dev node testes/cors.cjs
docker compose run --rm -T dev dotnet run --project Sonda -- probe https://feira:8443/api/livros/42
docker compose run --rm -T dev node testes/plantao.cjs prova
docker compose logs feira
docker compose down
```

Se 5182 estiver ocupada, exporte `SONDA_PORT=15182` antes de subir. O servidor escuta em 8080 na rede do projeto. A porta publicada é vinculada ao loopback da máquina. Para investigar o ambiente, entre com `docker compose run --rm dev bash` e saia com `exit`. O capítulo 1 também mostra como usar `dotnet watch` com aliases de rede e retomar o serviço após a alteração.

Apenas a porta 8080 do serviço é publicada. Os quiosques em 8081 e 8082 e o HTTPS em 8443 permanecem na rede interna. A cada início da Feira, as chaves são geradas em memória. O cliente lê apenas o certificado público da raiz em `.cache/raiz.pem`. A folha vale um dia. Recrie o serviço ao retomar o estudo para renovar o certificado. A recriação também descarta interesses, versões do mural e turnos em memória. Deixe a raiz fora do repositório de confiança da máquina.

### Atalhos para repetir os casos

Na mesma pasta, escolha a forma extensa ou os atalhos. `./m dotnet` preserva a CLI. `./m shell` abre o Bash. A impressão de um 404 no caso 43 e o erro 7 no cache antigo são resultados esperados dentro de testes que exigem recuperação. Na tabela, os códigos são da operação completa.

| Capítulo | Comando curto | Resultado |
| --- | --- | --- |
| 1 | `./m build`, `./m up`, `./m tela` | 0. O documento responde 200 nas duas abas. A ficha responde 200 para 42 e 404 para 43. |
| 2 | `./m curl -fsS http://127.0.0.1:8080/conexao`, depois `./m pontas` | 7 no cliente isolado, 0 ao usar a rede do Compose. |
| 3 | `./m dns` | 0. Confere A, AAAA, CNAME, NXDOMAIN e resposta vazia com NOERROR. Compara autoridade e cache e lê o livro após descartar o cache local. |
| 4 | `./m eco curto`, `./m eco tcp` e `./m eco udp` | 1 por linhas incompletas, 0 para o eco com enquadramento e 0 para o datagrama sem resposta entre dois ecos bem-sucedidos. |
| 5 | `./m tcp feira`, `./m tcp recusada`, `./m tcp silencio`, `./m tcp fim` e `./m tcp pronta` | 0, 10, 12, 13 e 0. A troca de 2A por 2B só no emissor exige 14. |
| 6 | `./m tls cadeia`, `./m tls nome` e `./m tls ok` | 22 por autoridade desconhecida, 21 por nome incompatível e 0 com `ALPN=h2`. |
| 7 | `./m bytes corte` e `./m bytes ok` | 23 após um 200 com corpo incompleto e 0 após receber os seis bytes. |
| 8 | `./m metodos` | 0. Dois interesses com POST, um com PUT, estado e saldo conferidos antes e depois da repetição, sete recusas sem perder o aviso e saldo zero mesmo após tentar alterar o item excluído. |
| 9 | `./m contrato` | 0. Separa identidade de título ausente ou em branco. Detecta HTML após 302 e 200, verifica 404, 405, 406 e 415 e confirma o JSON esperado. |
| 10 | `./m proxy` | 0. Em seis visitas, separa dois 404, um corte com 502 e uma espera com 504. Confirma o 200 final. |
| 11 | `./m cache` | 0. Confere o reuso no Chromium, duas marcas distintas em `/local` pelo Node e as duas variantes públicas com status 200, corpo e marca por idioma. No segundo mural, só o português ficou em cache antes da edição. Na revalidação, 200 → 304 → 200. A etiqueta portuguesa exige 200 em inglês, a inglesa permite 304. |
| 12 | `./m versoes` | 0. Espere 409 no pedido isolado. Sete observações mostram reuso e renovação em HTTP/1.1 e dois pedidos simultâneos na mesma conexão HTTP/2. |
| 13 | `./m cors` | 0. Quatro trilhas associam o que o JavaScript leu aos métodos que chegaram ao serviço. |
| 14 | `./m probe https://feira:8443/api/livros/42` | 0. Registra duas leituras com a mesma conexão. Trocar 42 por 43 produz HTTP 404 e saída 24. |
| 15 | `./m plantao prova` | 0. Para cada causa, exige que a correção errada preserve o sintoma e que a certa recupere o título no Chromium e a ficha 42 com status 200 em JSON. |

Para um atendimento individual, execute `turno=$(./m plantao novo)`. Examine `./m plantao ver "$turno"`, que retorna 25 se o texto visível ou a resposta da API ainda não corresponder à ficha. A asserção de parágrafo oculto interrompe o teste com 1. Escolha um único campo entre `livro`, `rota` e `porta` a partir da trilha. Por exemplo, para um identificador incorreto, use `./m plantao ajustar "$turno" livro`. Repita a leitura na mesma URL e confirme o título e o código 0. Encerre com `./m plantao encerrar "$turno"`.

Desligue com `./m down`. A pasta do projeto guarda o código, `bin/`, `obj/` e `.cache/`. A zona alterada vive em `/tmp` do cliente descartável. Cada ensaio DNS parte de um cliente novo. Evite manter a bancada manual enquanto roda a reconstrução se o Docker estiver com poucas redes livres. Se aparecer `all predefined address pools have been fully subnetted`, encerre a sua própria bancada no terminal correspondente antes de repetir. Não apague recursos de outros projetos.

## Recuperar um capítulo

Na pasta de referência, escolha `01` a `15`. O comando a seguir monta o texto para leitura e cria `etapas/03` apenas se esse destino ainda não existir. Ele aplica os blocos de arquivo e substituição, sem copiar binários ou usar o projeto final como base. Os roteiros de validação pertencem aos originais. O ensaio opcional `scripts/http3.sh` aparece no capítulo 12. O aluno que só tem o leitor monta os arquivos pelo texto.

```bash
export DEV_UID="${DEV_UID:-$(id -u)}" DEV_GID="${DEV_GID:-$(id -g)}"
docker compose build dev
docker compose run --rm -T -v ../pt-br:/pt-br:ro dev python3 scripts/validar.py 03
docker compose down
```

Na mesma sessão, ou depois de repetir a exportação dos IDs em outro terminal, entre na pasta gerada, defina outro nome de projeto e outra porta e execute as provas válidas até aquela etapa. Não construa o próximo capítulo por cima de uma cópia onde um defeito ficou ativo.

```bash
cd etapas/03
export COMPOSE_PROJECT_NAME=sonda-etapa03 SONDA_PORT=15184
./m build
./m up
./m tela
./m pontas
./m dns
./m down
```

## Prova editorial isolada

A partir da raiz de `tucanuvem-library`, execute em uma cópia revisada.

```bash
bash .github/validar-livro.sh sonda
```

O executor existente detecta `compose.editorial.yaml`. O serviço `livro` lê a edição e a referência em modo somente leitura. `scripts/validar.py` usa uma lista de arquivos por etapa e exige que cada trecho substituído ocorra uma vez. A montagem começa vazia. Uma cópia publicada localmente pelo SDK fica no volume efêmero do ensaio. O segundo serviço, `feira`, executa esse binário na própria rede. Não há mapeamento de portas na prova editorial. O executor remove o volume ao final.

O teste de documento e ficha no navegador roda nas 15 etapas. A observação das pontas começa na segunda. A comparação entre autoridade e cache roda na terceira. Os ecos rodam na quarta, na quinta e no encerramento. Da sexta à décima quarta, cada etapa acrescenta uma investigação. A última repete as nove investigações e verifica os três incidentes do plantão. As falhas da tela e do byte trocado são produzidas e revertidas dentro da montagem. A última conferência exige igualdade byte a byte dos arquivos que o estudante produziu. Os comandos da máquina não são interpretados a partir do Markdown. Os atalhos com acesso ao Docker são exercitados à parte na conferência manual.

Para conferir o detector em outra cópia, mude a URL do `fetch` na aula 1 para fixar o número 43. Preserve a referência. Espere saída diferente de zero, `Capítulo 01` e `AssertionError` com `par documento/ficha`. Desfaça a edição na cópia e repita o ensaio. Um erro de build invalida esse teste.

### Exercícios complementares

Na raiz de `project/`, use a imagem de desenvolvimento para conferir as nove alterações deliberadas dos capítulos 6 a 14. O script recompõe os arquivos da edição em uma pasta temporária. Em cada capítulo, troca um trecho, verifica o sintoma específico, restaura o arquivo e confere a resposta prevista. O teste de truncamento volta a acusar a interrupção que deveria detectar. O teste da telemetria identifica uma lacuna mesmo quando a requisição continua respondendo 200.

```bash
docker build -t sonda-exercicios:local dev
docker run --rm --init --network none --add-host feira:127.0.0.1 --ulimit core=0 \
  -e DOTNET_PROCESSOR_COUNT=2 -e PYTHONDONTWRITEBYTECODE=1 \
  -v "$PWD:/work:ro" -v "$PWD/../pt-br:/pt-br:ro" \
  sonda-exercicios:local python3 scripts/exercicios.py
```

A rede externa fica desabilitada e `feira` resolve para o loopback dentro do contêiner. Essa variação permite subir uma origem nova a cada alteração sem expor portas. A prova editorial anterior continua necessária para testar os processos em contêineres distintos. O limite de arquivos de despejo evita gravá-los quando a chamada serializada do capítulo 12 termina com a exceção esperada.

Para reproduzir a captura do capítulo 12, execute a prova independente abaixo em `project/`. A construção baixa Caddy, curl e OpenSSL. A execução usa apenas loopback, uma chave temporária e duas portas internas no mesmo contêiner. O curl usa HTTP/1.1 na entrada. A origem informa HTTP/3.0 no trecho seguinte. O cliente .NET da bancada principal testa HTTP/1.1 e HTTP/2.

```bash
bash scripts/http3.sh
```

Para repetir, use `./m http3`. A prova principal confere o conteúdo e a sintaxe do script. Somente o ensaio complementar inicia o Caddy. Para o controle, em uma cópia troque `versions 3` por `versions 1.1`, confira a saída 1 e restaure o arquivo.

## Registro local de 17 de dezembro de 2026

- Docker Engine 29.10.2, Compose 5.8.1, Linux x64. Imagens do SDK 10.0.405 e Playwright 1.66.0 Noble. ASP.NET Core 10.0.16, Chromium 160.0.8195.19, Node 26.15.0, curl 8.5.0 e BIND 9.18.39. As versões observadas dos pacotes do Ubuntu podem mudar ao refazer o build. O SDK avisou que encontrou um problema ao verificar workloads opcionais, inclusive na imagem original. A compilação e as provas passaram.
- Reconstrução progressiva 01 a 05, comandos completos e atalhos, navegador sem janela, publicação local de porta alternativa, reinício, modo de observação, retorno do curl e passagem de argumentos com espaços. O ensaio com o texto adulterado falhou no par documento/ficha. Os cinco estados foram recuperados separadamente. O último confere com o projeto. Com o buffer de um byte foram necessárias dez leituras. Com 32 bytes, uma leitura bastou nesta execução.
- A troca de IP é feita no BIND da bancada. O curl usa a resolução fornecida explicitamente. O ensaio não mede a expiração natural do TTL. O silêncio do UDP é induzido no servidor. O teste TCP força prazo de leitura após o aceite. Não houve descarte de SYN nem prova de timeout de conexão (código 11). Não há medição de desempenho, interceptação de pacotes ou leitura-piloto humana.
- Na etapa 03 recuperada, as duas consultas negativas exibiram TTL de 60 após a edição do SOA e de 90 após a restauração. O seletor do acervo identificou apenas `sonda` no ensaio em um Git descartável.
- Leitor fixado em `e68a6a07b54abd9d4ecb593531bfae75e02f7d6f`, Node 26.14.0 e Git dentro do Docker. O `npm run check` passou nos 14 testes, com `TEST_R2` desativado. O catálogo local contém uma edição em português, um sumário e cinco capítulos da Sonda. No Chromium, a entrada pelo sumário e a volta de cada capítulo funcionaram em larguras de 390 e 1366 pixels. O conteúdo dos 71 blocos de código conferiu com o Markdown. O teste copiou o primeiro bloco de cada capítulo. Sem publicação.

## Registro local de 18 de dezembro de 2026

- Continuação dos capítulos 6 a 15 com o mesmo SDK 10.0.405 e Playwright 1.66.0 em Docker. Conferidos os comandos extensos e os atalhos. A porta publicada na prova manual foi 25186. A aplicação permaneceu local, sem contas ou certificados externos.
- A recuperação independente em pasta vazia produziu os 15 estados. Verificados o Bash e os programas Node em cada um. Os 39 arquivos presentes no último capítulo coincidiram byte a byte com a referência. A prova editorial também remontou e executou a sequência completa com dois serviços.
- Os nove exercícios de alteração dos capítulos 6 a 14 exibiram os sintomas esperados e passaram novamente após a restauração. Na versão serializada do capítulo 12 o primeiro pedido recebeu 409. No 14, omitir a fonte de eventos ocultou a medição de DNS, mesmo com sucesso HTTP. No plantão, os três diagnósticos foram confirmados com uma intervenção equivocada e a correção na mesma URL.
- O `HttpClient` demonstrou renovação e reutilização em HTTP/1.1 e sobreposição em HTTP/2. No ensaio separado, o Caddy 2.11.9 registrou `origem HTTP/3.0 GET /etiqueta 42`, a alteração para 1.1 foi detectada e a restauração recuperou a resposta original. O atalho funcionou também na cópia reconstruída da etapa 12. O ensaio de QUIC ficou restrito ao loopback.
- Leitor na revisão fixa `e68a6a07b54abd9d4ecb593531bfae75e02f7d6f`, Node 26.14.0 em Docker e `TEST_R2` desligado. A suíte local passou nos 14 testes. A sessão autenticada abriu o sumário e os 15 capítulos. No Chromium com 390 e 1366 pixels de largura, foram conferidos os links de ida e volta, a largura da página, o texto dos 183 blocos e a cópia do primeiro bloco de cada capítulo. A referência ficou fora do catálogo.
- O relógio da Sonda acompanha duas requisições sequenciais com destinos restritos à bancada. Os resultados não estimam o desempenho em produção. As simulações de proxy, cache e CORS usam serviços controlados e dados fictícios. Não houve leitura-piloto humana nem publicação.

## Mapa de provas

Cada linha descreve o que se pode observar naquela etapa do livro. Para os resultados de execução e seus limites, consulte os registros acima.

| Etapa e estado inicial | Pergunta | Evidência | Falha deliberada | Transferência |
| --- | --- | --- | --- | --- |
| 01 · monitor do HTML verde | A ficha chegou? | Alvo recebido pelo Kestrel, duas respostas e texto visível no Chromium | Ficha 42 apontando para 43 | Acompanhar um boletim escolar carregado em outra chamada |
| 02 · dois serviços no Compose | Quem escuta nessa porta? | Endereços local e remoto de um socket, publicação no host, cliente isolado | Trocar o serviço por loopback no cliente | Conectar a um banco em outro contêiner |
| 03 · host alcançável | Um nome existente aponta para o lugar certo? | Comparar respostas autoritativas, cache e conexão ao IP resolvido | Registro antigo e nome ausente | Planejar uma troca de endereço com TTL |
| 04 · dois serviços de eco | Onde acaba uma mensagem? | Leituras fracionadas e datagramas separados | Confundir leitura com mensagem | Enquadrar uma linha de telemetria |
| 05 · endpoint publicado | A espera ocorreu na conexão ou depois? | Registro das fases no TcpClient | Manter em silêncio um servidor que já aceitou a conexão | Investigar uma fila de impressão |
| 06 · porta aceita | Em quem confiar? | Conferência de cadeia e nome pelo SslStream | Nome e autoridade incorretos | Validar outro subdomínio |
| 07 · canal ativo | O corpo chegou inteiro? | Bytes e leitura pelo HttpClient | Truncar a resposta | Conferir download |
| 08 · ficha válida | O que repetir? | Efeito de duas tentativas | Adicionar interesse em duplicidade | Atualizar uma inscrição |
| 09 · resposta 200 | O conteúdo é o prometido? | Tipo, corpo, código e negociação | Receber HTML em lugar de JSON | Detectar redirecionamento de sessão |
| 10 · proxy na frente | Quem gerou a resposta? | Correlacionar registros | Interromper a origem | Distinguir espera e recusa |
| 11 · retorno da visitante | Qual versão foi usada? | ETag e revalidação | Manter validador antigo | Atualizar programação |
| 12 · conexão aberta | O que foi reutilizado? | Protocolo negociado e identidade da conexão | Serializar duas leituras que precisam se encontrar | Explicar a troca de servidor |
| 13 · duas origens | Quem pode ler o corpo? | Script, preflight e curl | Origem não permitida | Investigar um painel incorporado |
| 14 · cliente .NET | Onde o tempo passou? | Eventos e lacunas por requisição | Omitir eventos de resolução e examinar a lacuna | Comparar primeira e segunda navegação |
| 15 · plantão | Como provar a recuperação? | Hipótese, incidente oculto e contraprova | Ajustar primeiro o campo errado | Investigar o portal escolar |

## O endereço faz parte da evidência

Siga [as duas viagens](diagramas/cartaz.mmd). No plantão, a regra deve rejeitar o ícone ausente, o redirecionamento sem desfecho e o sucesso sem falha observada na porta alternativa. A mensagem da tela continua igual no controle. Compare também a trilha antes de concluir que o defeito se manteve.

## Revisão de 20/12/2026

ASP.NET Core 10, aula 9. O teste `contrato.cjs` contrasta resposta JSON fixa e [formatação de objetos de MVC](https://learn.microsoft.com/en-us/aspnet/core/web-api/advanced/formatting?view=aspnetcore-10.0). No POST, o exercício desliga a exigência do identificador e deve encontrar 404 em vez de 400. A prova não adiciona um formatador XML.
