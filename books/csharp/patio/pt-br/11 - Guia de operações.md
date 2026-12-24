# 11. Guia de operações

Chegou uma notificação de indisponibilidade. Antes de executar qualquer correção, guarde quatro fatos na ficha de `infra/inventario.md`. Hora UTC, nomes afetados, última mudança e última resposta boa. Defina quem coordena a intervenção. Pause novas entregas. Se apenas um site falha, proteja o outro de reinicializações e mudanças de estado.

![Diante da falha, confira o nome, a conexão e a prontidão antes de testar página e gravação.](imagens/desenho-11.png)

Use a árvore para escolher a primeira hipótese. O código de resposta pertence ao componente que o emitiu. Confirme o corpo e os logs antes de atribuir a causa. Os cabeçalhos A, B, C e R seguem o sumário. Os comandos R partem de `/srv/patio` no servidor, como root. Substitua `tarefas` por `catalogo` apenas quando o diagnóstico o indicar.

## Posso colocar a oficina no ar hoje?

Use esta folha em duas passagens. Na primeira, com a porta pública ainda fechada, marque as condições para um **ensaio privado com dados fictícios**. Na segunda, depois da emissão do certificado e das provas externas, decida o que já pode ser oferecido. Ao lado de cada linha anote hora, responsável e onde está a evidência sem segredos.

| Quando | Evidência que preciso ter em mãos | Se faltar |
| --- | --- | --- |
| Ao receber a máquina | Painel com segundo fator, acesso de emergência compreendido, console e identidade do host conferidos | Adie alterações de acesso |
| Antes de encerrar a primeira sessão | Nova conexão independente por chave, sudo, origem permitida e recusa esperada | Preserve a sessão antiga e corrija a última mudança |
| Antes de abrir a web | Só portas justificadas, banco privado, DNS das duas famílias revisado, `./m portas` e `./m fronteira` aprovados em A | Corrija o modelo, o host ou o painel conforme a divergência |
| Antes do primeiro uso | HTTPS, página e lista protegidas, aplicação certa, anexo recuperável e recuo ensaiado | Restrinja o acesso ao ensaio |
| Antes de confiar dados valiosos | Recuperação em destino limpo dentro da perda e do tempo combinados, aviso externo recebido por alguém | Reveja o plano com a oficina |

Uma página com cadeado público prova muito pouco sobre autorização. Para pessoas reais, a conta Basic compartilhada da demonstração impede atribuir uma alteração a uma pessoa e revogar só aquele acesso. Antes de abrir cadastros, exija identidade individual, autorização sobre cada operação e objeto, proteção contra requisições forjadas, limites de abuso e revisão de dados sensíveis. Teste duas contas e prove, com dados sintéticos, que uma não lê nem altera o que pertence à outra. O download não implementa essa política de produto.

**Amanhã**, confira a primeira execução agendada e abra uma cópia em ambiente separado. **Toda semana**, compare idade da cópia, crescimento de disco, consumo de tráfego, renovação TLS e atualizações disponíveis. **Todo mês e após mudança importante**, cronometre recuperação e recuo, revise quem ainda precisa de acesso e compare o inventário com portas realmente alcançáveis. Se o prazo de perda for curto, a verificação automática precisa acontecer bem antes desse prazo. A revisão humana não substitui o alerta. Para registrar essas provas, faça uma cópia privada da tabela em `infra/inventario.md`.

## Consulta inicial

```bash
# C, repita com cada domínio seu
read -rp 'Nome do site: ' SITE
date -u
getent ahosts "$SITE"
curl -siS --max-time 8 "https://$SITE/api/viva"
curl -siS --max-time 8 "https://$SITE/api/pronta"
curl -sS --max-time 8 -o /dev/null -w '%{http_code}\n' "https://$SITE/"
curl -sS --max-time 8 -o /dev/null -w '%{http_code}\n' "https://$SITE/api/itens"
```

```bash
# R
docker compose ps -a
./m app tarefas ps -a
./m app catalogo ps -a
./m base logs --since 10m --tail 40 porta
./m app tarefas logs --since 10m --tail 40 api web
```

Espere 200 com as identidades e revisões certas nas duas sondas, esquema HTTPS na prontidão e 401 na página e na lista sem login. Abra a página com autenticação e confirme o rodapé. Não cole logs crus em chamados. Remova IPs pessoais, URLs privadas, cookies e parâmetros confidenciais.

## 502 na API ou na página

1. Compare `/` autenticado, `/api/viva` e `/api/pronta`. Procure no log do Caddy o destino e diferencie nome não resolvido, conexão recusada e espera expirada.
2. No servidor, teste a comunicação a partir de quem faz a chamada. Abaixo, a primeira leitura usa a rede do Caddy e a segunda parte do Node.
3. Se a porta mudou com a revisão, volte somente a aplicação. Se mudou o Caddyfile, restaure a configuração revisada e valide antes de recarregar. Quando o arquivo montado foi substituído por outro inode, confirme que o contêiner vê o conteúdo esperado. Recriar a porta afeta ambos os sites.
4. Refaça os testes externos e a leitura do vizinho. A comunicação interna sozinha não encerra o incidente.

```bash
# R
docker compose exec -T porta wget -qO- http://api-tarefas:8080/api/pronta
./m app tarefas exec -T web node -e 'fetch(process.env.API_INTERNA+"/api/pronta").then(async r=>console.log(r.status,await r.text()))'
docker compose exec -T porta caddy validate --config /etc/caddy/Caddyfile
# R, só após confirmar a correção do arquivo visível no contêiner
docker compose exec -T porta caddy reload --config /etc/caddy/Caddyfile
```

## Erro de certificado

Confira nome exato, datas, emissor, relógio e se IPv4 e IPv6 chegam ao mesmo proxy. Compare a conexão normal e a fixada com `--resolve` do capítulo 4. Se apenas uma família falhar, corrija o registro ou a rota daquela família. Se a emissão falhar, revise o desafio nos logs, portas TCP 80 e 443, autoridade permitida por CAA se houver e persistência de `/data`. Preserve chaves. Não desative a validação TLS nem solicite certificados repetidamente. Encerre após confirmar a cadeia sem exceções em outro cliente.

```bash
# C
openssl s_client -connect "$SITE:443" -servername "$SITE" -verify_hostname "$SITE" -verify_return_error </dev/null
# B, outro terminal
timedatectl
sudo ss -lntup
```

## Disco quase cheio

Em R use `df -h`, `df -i`, `docker system df -v` e `journalctl --disk-usage`. Descubra a montagem que cresce. Adie builds e dumps locais volumosos, preserve o último backup externo e pare o produtor dispensável. Se o banco corre risco de ficar sem espaço, suspenda novas escritas de forma coordenada. Estime a margem até a próxima cópia conforme o capítulo 9. Remova somente um artefato identificado, recuperável e dispensável ou aumente espaço. Valide margem, capacidade de escrita e retomada do backup. Investigue a taxa de crescimento no dia seguinte.

## Banco sem conexões livres

```bash
# R, conexão administrativa local
docker compose exec -T db psql -X -U postgres -d tarefas -c 'SHOW max_connections'
docker compose exec -T db psql -X -U postgres -d tarefas < db/diagnostico.sql
docker compose logs --since 10m --tail 50 db
```

Compare sessões por conta, teto 12, pools de oito e réplicas. Se a API não obtém vaga e o servidor tem sessões disponíveis, procure leitores não liberados e chamadas lentas no aplicativo. Se houver `Lock`, identifique a transação de origem. Reduza concorrência ou interrompa só o produtor problemático de novas sessões. Não encerre todas as sessões nem aumente o teto sem orçamento. Se não conseguir nem a conexão administrativa, preserve o log e reduza o cliente responsável antes de tentar de novo. Exija recuperação da prontidão, das escritas e da duração sob carga.

## Contêiner reiniciando

```bash
# R, selecione o serviço em falha
id=$(./m app tarefas ps -aq api)
docker inspect -f '{{.State.Status}} {{.State.ExitCode}} {{.State.OOMKilled}} {{.RestartCount}}' "$id"
./m app tarefas logs --tail 60 api
journalctl -k --since '15 minutes ago' -p warning
```

Diferencie saída do processo de estado `unhealthy`. Procure OOM, arquivo de senha ausente, configuração inválida ou erro de conexão. Se for preciso interromper um ciclo use `./m app tarefas stop api` em R e registre o impacto. Restaure a configuração anterior válida. Recrie com `./m app tarefas up -d --wait`. Confira se o contador estabiliza no novo contêiner e se duas leituras e uma escrita completam. Reinício automático não corrige uma senha divergente.

## Entrega interrompida

Compare `.estado/tarefas.env`, `.estado/tarefas.anterior`, `./m app tarefas images` e o rodapé. Se falhou antes da troca, preserve a revisão boa. Se falhou depois, confira se o recuo automático terminou e se o SQL é compatível. Em R use `bash scripts/voltar tarefas` apenas para revisão anterior por digest. Para a primeira transição manual consulte o capítulo 6. Registre a causa antes de liberar a próxima entrega. Se uma coluna perdida exige recuperação, mantenha os dados originais protegidos e restaure em paralelo.

## Perda da VPS

Declare o incidente, anote o início, confirme a perda pelo canal independente e impeça escritas divididas. Recorra ao inventário, às credenciais externas e ao ponto íntegro escolhido. Execute o segundo plantão do capítulo 10 em outra máquina. Não sobreponha a cópia ao disco antigo. Revise identidades e autorizações, prove leitura, anexo, sequência, permissões e escrita, troque o tráfego de forma coordenada e acompanhe os dois sites. Valide uma nova cópia externa. Registre quais alterações posteriores ao ponto recuperado precisam ser refeitas.

## Verificação de cada publicação

| Momento | Evidência para prosseguir |
| --- | --- |
| Antes | Cópia recuperável, revisão anterior disponível, espaço, alvo, janela, SQL compatível e responsável |
| Construção | Locks respeitados, testes aprovados, SHA e dois digests ou soma do pacote manual |
| Troca | Apenas o projeto escolhido mudou, saúde interna estável e vizinho com mesma identidade |
| Entrada | DNS e HTTPS válidos, prontidão com app, esquema e revisão esperados, 401 em `/` e `/api/itens` sem autenticação nos dois sites |
| Uso | HTML com dados, formulário autorizado retorna 201, item reaparece, anexo legível e isolamento preservado |
| Depois | Compare erros, p95, memória, bloqueios e reinícios com a linha de base. Confirme alarme externo e próxima cópia |

Faça escritas sintéticas só em ambiente autorizado para teste. Como o Pátio não possui exclusão pela interface, planeje a identificação e retenção desses registros. Se a política não admitir escrita artificial em produção, use uma operação legítima acompanhada e a prova sintética em homologação.

## Fontes e versões

Consulta em 18/12/2026. Procedimentos do Pátio com Caddy 2.11.9, PostgreSQL 18.7 e Docker 29.10.2. [TLS](https://caddyserver.com/docs/automatic-https), [atividade do banco](https://www.postgresql.org/docs/18/monitoring-stats.html), [limites](https://docs.docker.com/engine/containers/resource_constraints/), [Compose](https://docs.docker.com/reference/cli/docker/compose/up/) e [recuperação](https://restic.readthedocs.io/en/stable/050_restore.html).

## Sua vez

Escolha uma falha sem revelar a causa ao colega. Em A, `bash scripts/etapa 10` cria uma bancada própria e já injeta a avaria. Copie o `export PATIO_LAB` indicado no início. Repita a linha de exportação nas duas janelas e comece em **Diagnóstico da pane ativa** do capítulo 10. Pule a navegação inicial e a injeção. Limite-se ao primeiro plantão.

### Depois da tentativa

O colega deve recuperar só a API afetada com `./m lab recuperar`, confirmar `./m lab testar` e localizar a peça gravada durante a falha. Prove também uma escrita nova nos dois módulos pelo navegador ou pela alternativa sem Chromium. Encerre com `./m lab parar` no nome correto. Registre o sinal que teria detectado o problema mais cedo. Esse é o primeiro candidato à próxima melhoria do monitoramento.

[Baixar os exemplos do Pátio](arquivos/patio.tar.gz) · [Voltar ao sumário](Sum%C3%A1rio.md)
