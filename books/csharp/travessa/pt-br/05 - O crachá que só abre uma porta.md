# 5. O crachá que só abre uma porta

Bia volta do intervalo e encontra a lista certa. Ao abrir seus dados de sessão, aparece como visitante desconhecida. Atualiza a página e o nome reaparece. A primeira hipótese é que o cookie venceu. Como um prazo vencido voltaria a valer alguns segundos depois?

## Três objetos que costumam receber o mesmo nome

Um cookie é um dado que o navegador guarda e envia segundo regras de domínio, caminho e segurança. Pode transportar um identificador opaco ou um bilhete protegido contendo declarações sobre a pessoa. Uma sessão é o estado associado à visita. Um token é uma credencial ou representação de uma autorização. Pode ser opaco ou verificável por assinatura. Um token também pode viajar em um cookie. Mudar o formato não move automaticamente o estado que ficou na memória.

`api/Sessoes.cs` cria um **visitante fictício**, sempre Bia. Não verifica identidade nem aceita senha. O objetivo é separar dois motivos para um login sumir sem pedir uma conta real. No POST, o servidor sorteia um identificador, guarda por cinco minutos a associação com o nome e protege o identificador usando ASP.NET Core Data Protection. O cookie `oficina` é Secure, HttpOnly, SameSite Strict e limitado a `/api`. Isso restringe transporte, leitura por scripts e envio entre sites. O endpoint de demonstração não deve ser utilizado para autenticar um produto.

![Para reconhecer Bia, uma réplica precisa abrir o selo e encontrar o registro da sessão.](imagens/desenho-05.png)

O primeiro teste requer chaves compatíveis. O segundo requer que a associação ainda exista. O corpo diz em qual etapa falhou **só no laboratório**. Em produção prefira registrar o detalhe internamente e devolver um erro uniforme ao cliente.

## Faça o erro parar de parecer aleatório

As duas aplicações já estão saudáveis com a configuração anterior. O cache inicial usa `AddDistributedMemoryCache`. Apesar da interface `IDistributedCache`, essa implementação mantém dados dentro de um processo. Vamos escolher explicitamente qual nó recebe cada pedido. O arquivo de cookies fica no cliente descartável, fora da pasta compartilhada.

```bash
# A, antes de ativar Redis
bash ops/lab rota app02 drain
bash ops/lab http /api/sessao -X POST -c /tmp/ficha -o /dev/null -w '%{http_code}\n'
./m lab http /api/sessao -b /tmp/ficha -w ' %{http_code}\n'
./m lab rota app02 ready
./m lab rota app01 drain
./m lab http /api/sessao -b /tmp/ficha -w ' %{http_code}\n'
./m lab rota app01 ready
```

`-c` grava cookies da resposta, `-b` reapresenta os mesmos bytes. Não imprima o arquivo. Espere 204 na criação, `Bia 200` no emissor e `registro 401` na outra réplica. Um `selo 401` indicaria outra investigação. Verifique o propósito `visita-v1`, o nome compartilhado `Travessa`, as permissões do repositório de chaves e o certificado que protege esse repositório. Se aparecer 503, reponha as rotas em `ready` e confira a saúde antes de continuar. Nenhuma dessas três respostas tem a mesma causa.

Data Protection usa um *key ring*, conjunto de chaves que inclui versões antigas necessárias para abrir bilhetes ainda válidos. Em `api/Program.cs`, `PersistKeysToFileSystem` guarda o conjunto e `ProtectKeysWithCertificate` cifra o material sensível. Nessa experiência o arquivo PFX é descartável e não tem senha de exportação. Só os processos autorizados deveriam lê-lo. A pasta externa fica restrita ao dono e o subdiretório do anel permite escrita pelos usuários internos. Administradores do Docker têm acesso. Uma cópia do PFX junto de um anel cifrado elimina a proteção contra o roubo conjunto. Em produção separe o material de abertura, controle permissões, planeje rotação com sobreposição e preserve as chaves antigas até os bilhetes expirarem.

## Mude uma variável por vez

Em alguns blocos daqui em diante, os parênteses abrem um Bash separado. Com `set -euo pipefail` uma falha na sequência interrompe aquele bloco. Isso evita que uma consulta posterior esconda um erro do roteiro. A janela original permanece disponível para investigar. A expansão `${LAB:?defina a bancada principal}` interrompe o bloco antes de alterar qualquer coisa se a janela estiver sem o nome da bancada. Confirme que exportou o nome anotado no capítulo 1.

Abra `ops/sessao`. Ele repete o percurso anterior, sobe o serviço de cache, altera `REDIS` em `.estado/oficina/versoes` para `127.0.0.1:6379` e recria apenas as APIs. Agora a implementação da mesma interface guarda o estado no Redis. Essa troca provoca uma pausa. Faça o ensaio uma vez, ainda com o cache inicial, depois da prova manual.

```bash
(
  set -euo pipefail
  : "${LAB:?defina a bancada principal}"
  # A
  bash ops/sessao
  ./m lab dc exec -T cache redis-cli DBSIZE
)
```

O script exige os dois resultados e restaura a rotação. Antes da mudança app02 recusou por falta de registro. Depois as duas devolveram `Bia 200`. Criamos **outra** sessão após a troca. Não transferimos sessões antigas. `DBSIZE` conta chaves sem vazar valores. O Redis local escuta só no loopback isolado e não persiste os dados. Ao reiniciar a instância você pode perder visitas, mesmo com as tarefas intactas.

Adicione `sessao) exec bash ops/sessao "$@" ;;` ao despacho de `caderno/m` e `sessao` à ajuda. `./m sessao` pressupõe a condição inicial. Para reproduzir em outro dia use a recuperação até 04 do README. Reexecutá-lo com Redis já ativo deve falhar na contraprova, justamente porque o defeito desapareceu.

## E nas VMs?

Montagens chamadas `anel` em máquinas distintas são pastas distintas. Use o perfil padrão e prepare duas novas VMs de aplicação com os demais nós e pacotes da mesma geração, sem os processos do capítulo 4 ocupando os endereços. Em R de cada aplicação repita a verificação de UID do capítulo 3 e a criação de `anel` com `install -d -m 700 -o 1654 -g 1654 anel`, ajustando os números ao UID e GID conferidos. Suba `api web` somente em app01 e faça um POST em `/api/sessao` pela entrada para gerar o anel. Antes de abrir app02, replique uma fotografia das chaves por um canal autorizado. Mantenha app02 fora de rotação durante a troca. Mantenha API e web de app02 paradas até a cópia terminar. Use só visitas fictícias que possam ser descartadas.

```bash
# H, perfil padrão, autenticação e sudo previamente conferidos nos dois convidados
set -o pipefail
ssh -i ~/.ssh/travessa oficina@10.77.40.21 'sudo -n tar -C /srv/travessa/anel -cf - .' |
  ssh -i ~/.ssh/travessa oficina@10.77.40.22 'sudo -n tar -C /srv/travessa/anel -xf -'
```

O comando exige sudo não interativo autorizado para o exercício. Se o seu usuário exige senha, faça a exportação pelo console para um arquivo restrito e transfira pelo SSH antes de importar localmente com sudo. Confira UID e modos em ambos os destinos. Não habilite privilégios globais só para o tubo. Os dois pacotes de aplicação devem trazer o mesmo certificado de proteção. Essa fotografia vale para um ensaio curto. Não mantém rotação distribuída. Uma implantação durável requer armazenamento de chaves compartilhado protegido e escritores coordenados.

Agora em R de app02 execute `docker compose up -d api web`. Com os dois nós UP, repita a alternância pela entrada da VM usando o controle de lb01 do capítulo 4. Antes de ligar o Redis, espere `registro 401`. Se obtiver `selo 401`, confira o anel antes de continuar.

Em R de db01 use `docker compose up -d cache`. O arquivo `redis.conf` gerado restringe a interface e usa uma senha descartável. Em R de cada aplicação, acrescente ao `.env` uma linha `REDIS=10.77.40.31:6379`, uma vez, e use `docker compose up -d api`. O processo lê o segredo já montado. Refaça a alternância com o controle da entrada, `curl --resolve` e a CA de H. O tráfego interno do exercício depende de isolamento. O cache também precisa de proteção de transporte em rede não confiável.

## O que acontece cinco minutos depois?

Bia entrou às 14h. Às 14h04 a tela ainda mostra o nome. Às 14h06 a nova consulta devolve 401. Um colega quer reiniciar o Redis. Leia primeiro `api/Sessoes.cs`. O cookie `oficina` pede vida de cinco minutos ao navegador. O registro do servidor também tem expiração absoluta de cinco minutos. Consultar às 14h04 não renovou aquele prazo.

Faça a investigação sem copiar valores de cookies para registros ou chamados. No ambiente de estudo, o corpo da resposta distingue etapas.

| Evidência | Pergunta antes de tocar no Redis |
| --- | --- |
| `selo` nos dois nós | O navegador enviou o cookie? O endereço era HTTPS e o caminho começava com `/api` no limite de segmento? O prazo passou? |
| `selo` só depois de trocar de nó | As duas aplicações têm acesso ao mesmo conjunto de chaves, nome de aplicação e propósito de proteção? |
| `registro` em um nó e nome no outro, dentro do prazo | Os dois consultam o mesmo armazenamento, com o mesmo prefixo? |
| Falha de conexão ao armazenamento | Como o sistema reage à indisponibilidade de uma dependência comum? Uma falha de acesso ao cache não prova que a sessão expirou. Se a conexão ao Redis falhar ou a espera expirar no acesso à sessão, a API registra 503 antes de atualizar os contadores. O cliente externo pode esgotar o prazo do proxy primeiro. |

`Secure` restringe o envio a canal seguro. `HttpOnly` protege o valor da leitura direta por JavaScript, mas o navegador ainda pode enviar o cookie em uma requisição iniciada por código. `SameSite=Strict` restringe contextos entre sites. O caminho delimita quando enviar o cookie. Nenhuma dessas opções verifica que a visitante é Bia. O exemplo cria deliberadamente o mesmo nome sem autenticar ninguém.

Centralizar o registro permite que app02 leia o que app01 guardou, ao preço de tornar os dois dependentes do Redis. Restrinja a porta aos clientes, use permissões mínimas e proteja segredos e o conjunto de chaves em repouso. Uma senha sozinha não cifra o enlace. Para uma rede fora da ilha use transporte autenticado e cifrado. Consulte a [orientação de segurança do Redis](https://redis.io/docs/latest/operate/oss_and_stack/management/security/). Quando não for possível confirmar a sessão, uma operação protegida não deve ser liberada como se o visitante tivesse sido autenticado.

## Quando evitar o servidor de estado

Afinidade de sessão envia o visitante de volta ao mesmo destino. Pode reduzir consultas e esconder o erro enquanto ele está vivo. A falha desse nó expõe a dependência e uma distribuição desigual pode sobrecarregar poucos processos. Um bilhete protegido com dados pequenos e estáveis elimina a busca da sessão a cada acesso. Em contrapartida, revogar imediatamente uma permissão ou corrigir um dado no bilhete exige uma estratégia explícita. O Redis acrescenta uma dependência com latência e modos de falha próprios. A oficina aceita perder uma visita e exige preservar cada tarefa.

O mesmo raciocínio vale para anexos. O pequeno arquivo do Pátio fica em `bytea` no banco, até 64 KiB. Assim a segunda réplica encontra os mesmos bytes. Teste o caminho antes de optar por gravar uploads no disco de uma VM.

```bash
# A, objeto fictício em uma tarefa própria
(
  set -euo pipefail
  : "${LAB:?defina a bancada principal}"
  ./m lab rota app02 drain
  trap './m lab rota app02 ready' EXIT
  recibo=$(./m lab http /api/itens -f -H 'Content-Type: application/json' \
    -d '{"nome":"Teste de cor","categoria":"Esmalte"}')
  id=$(printf '%s\n' "$recibo" | sed -nE 's/^\{"id":([1-9][0-9]*)\}$/\1/p')
  [[ $id =~ ^[1-9][0-9]*$ && $id != 1 ]]
  printf 'azul' | ./m lab http "/api/itens/$id/arquivo" -f -X PUT \
    -H 'Content-Type: application/octet-stream' --data-binary @-
  ./m lab rota app02 ready
  trap './m lab rota app01 ready' EXIT
  ./m lab rota app01 drain
  cor=$(./m lab http "/api/itens/$id/arquivo" -f)
  test "$cor" = azul
  echo "$id $cor"
)
```

Espere um número seguido de `azul`. O comando extrai o número do recibo da nova peça. Reserve o número 1 para a troca do capítulo 7, que recusa sobrescrever anexos. Os parênteses limitam a configuração do Bash ao exercício. A cada retirada, `trap` devolve a bancada à rotação na saída, inclusive se o envio falhar. Confira os dois destinos em `./m lab estado`.

Um cache de leitura para a lista precisaria invalidar depois do commit ou admitir desatualização por um prazo. Já um trabalho de fundo que dispara a queima da fornada tem outra exigência. Duas réplicas com o mesmo temporizador podem executar o trabalho duas vezes. Grave uma reivindicação única por tarefa e horário e projete o efeito externo para aceitar repetição. Uma trava com expiração no Redis sozinha não desfaz um efeito já enviado.

## Versões e fontes

ASP.NET Core 10.0.16, Microsoft.Extensions.Caching.StackExchangeRedis 10.0.16 e Redis 8.6.10. A alternância foi exercitada na bancada. Consulta em 18/12/2026. [proteção das chaves](https://learn.microsoft.com/en-us/aspnet/core/security/data-protection/configuration/overview?view=aspnetcore-10.0) · [sessão](https://learn.microsoft.com/en-us/aspnet/core/fundamentals/app-state?view=aspnetcore-10.0) · [cache distribuído](https://learn.microsoft.com/en-us/aspnet/core/performance/caching/distributed?view=aspnetcore-10.0) · [Redis SET](https://redis.io/docs/latest/commands/set/).

## Sua vez

Considere três falhas. Apagar a visita no Redis, perder o certificado que abre as chaves e desligar uma API com o cache saudável. Preveja o primeiro teste que falhará em cada caso sem apagar arquivos no ambiente em uso.

### Depois da tentativa

Na primeira o selo abre e falta o registro. Na segunda o processo pode nem iniciar, ou não conseguir abrir o bilhete com chaves antigas. Na terceira uma visita recente continua funcionando na réplica saudável depois da detecção. Verifique também a tarefa e o anexo. Preservar uma sessão e preservar o negócio são compromissos diferentes.

[Baixar todos os arquivos do Travessa](arquivos/travessa.tar.gz) · [Voltar ao sumário](Sum%C3%A1rio.md)
