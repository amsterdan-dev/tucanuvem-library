# Pátio · Minha primeira VPS em produção

Material de acompanhamento do volume da Tucanuvem · 1ª edição, 18/12/2026

Dois módulos de uma oficina de cerâmica. Tarefas organiza o trabalho e Catálogo registra peças. Ambos aceitam um anexo pequeno por registro. As imagens compartilham código, mas cada instância recebe identidade, credenciais, rede e revisão próprias. Os scripts partem desta pasta em Bash. Nenhuma conta real é necessária no ensaio.

| Etapa | Mudança | Prova e contraprova | Decisão transferível |
| --- | --- | --- | --- |
| 01 | Inventário de VM | Distinguir orçamento de medição e IP local de público | Onde começar sem pagar |
| 02 | Acesso | Segunda sessão e sudo antes de restringir | Recuperar o caminho de administração |
| 03 | Base e projetos | Conferir portas, redes, volumes e limites no modelo resolvido | Isolar ciclos de vida |
| 04 | Duas entradas | Ler HTML SSR, gravar pelo navegador e recusar rota inexistente | Localizar o salto defeituoso |
| 05 | Permissões | Gravar nos dois bancos e recusar acesso cruzado e DDL | Separar propriedade de uso |
| 06 | Revisão | Atualizar só A e comparar B, voltar à imagem anterior | Tratar falha parcial |
| 07 | Reconstrução | Restaurar em diretório novo e comparar conteúdo, arquivos e permissões | Medir perda e tempo |
| 08 | Observação | Conferir séries reais, regras e consulta p95 | Separar lentidão do host e da aplicação |
| 09 | Capacidade | Comparar as duas amostras e repartir o orçamento | Decidir quando crescer |
| 10 | Incidente | Simular 502 apenas em A, gravar em B e recuperar | Defender o recuo |
| 11 | Guia de operações | Repetir o procedimento a partir de um sintoma | Passar o plantão |

## Três verificações antes da VPS

O capítulo 3 usa `bash laboratorio/portas` (atalho `./m portas`) para confrontar as publicações dos modelos da base, das aplicações e da observação com uma lista explícita. A última recusa de `db` é intencional. Verificamos o plano do Compose, sem aplicar arquivos adicionais do servidor ou verificar o firewall.

No capítulo 4, `bash laboratorio/fronteira` (atalho `./m fronteira`) cria uma rede de loopback independente sem portas no host, com uma autoridade certificadora local descartável. O Caddyfile é o da oficina. Quatro destinos em Node registram apenas a presença da credencial, sem imprimir o valor. O NGINX atua em HTTP interno só para comparar dois caminhos. Requer as imagens do SDK, Node, Caddy e NGINX do exercício. O script encerra apenas os contêineres que iniciou. A prova de emissão pública exige domínio próprio.

No capítulo 6, só ative a porta após conferir em qual máquina está, quais serviços ficarão públicos e como voltar. O laboratório não inclui contas individuais para clientes, revisão do sistema da sua provedora ou simulação de tráfego hostil. Use dados fictícios.

## Comece aqui

No Linux com Docker Engine, plugin Compose e Bash, trabalhe em `patio/` (no acervo, `project/`). Use uma conta local autorizada a administrar o Docker. O daemon deve ser local para enxergar os arquivos montados. Os primeiros builds baixam imagens e dependências. A execução de teste compartilha o loopback de um banco com rede desativada. Nenhuma porta é publicada. Não inicie o Compose de servidor no computador pessoal.

```bash
# A, usuário comum na pasta extraída
docker version
docker compose version
bash scripts/roteiro
```

O roteiro ordena as operações da bancada 03–10, usa um identificador temporário, espera falhas conhecidas e encerra os contêineres ao sair. Deve retornar zero. A recuperação de VM e a conferência visual do capítulo 10 são exercícios separados. O roteiro deixa imagens marcadas com o nome informado e uma pasta local de acesso restrito em `.estado`. Ela contém dados e credenciais descartáveis. Não publique, fotografe ou compartilhe essa pasta.

Para seguir o livro manualmente, prefira um nome exclusivo com até 14 letras minúsculas ASCII ou algarismos. Os nomes nos exemplos pressupõem `estudo`. Não reutilize o nome de uma execução encerrada. Se o build foi interrompido e deixou uma etiqueta, use outro nome. Para operações com efeito persistente, execute o comando por extenso **ou** sua abreviação.

```bash
# A, só para um ensaio manual novo
export PATIO_LAB=estudo
bash laboratorio/lab construir
bash laboratorio/lab iniciar
bash laboratorio/lab testar
./m lab testar
```

Preserve `PATIO_LAB` nos outros terminais. `./m help` apresenta os atalhos. A base temporária usa um volume anônimo descartado junto com o contêiner. Para interromper depois do ensaio de recuperação, use `./m lab parar-novo` antes de `./m lab parar`. Não remova os recursos de outro laboratório. Prefira descartar apenas a pasta identificada e as imagens daquele exercício após conferir que não precisará mais dos dados.

### Recuperação independente de cada etapa

- 01–02 usam a ficha `infra/inventario.md` e o fragmento `infra/sshd.conf.example` para o ensaio no console de VM. O guia rápido retoma as operações dos demais capítulos.
- Em A, `bash scripts/etapa 03`, `04` ou `05` com o número correspondente monta o estado inicial populado para examinar redes, página e banco. Exemplo completo com outro número, `bash scripts/etapa 06` também faz a troca v2 e o recuo v1.
- `bash scripts/etapa 07` acrescenta a cópia e a restauração e encerra o destino novo. Para praticar a restauração manual, recomece em 06. As etapas 08 e 09 medem o consumo e incluem observação. Para ligar os observadores manualmente, comece na 07. Cada bancada admite uma preparação. `bash scripts/etapa 10` entrega a falha ativa. Siga as instruções de diagnóstico do capítulo 10, sem injetar a falha duas vezes.
- Cada comando de etapa começa uma bancada nova. Execute no seu terminal a linha `export PATIO_LAB=...` informada pelo próprio script. Substitua `estudo` nos nomes literais. Em A, após uma falha de inicialização, confira `docker ps -a --filter "label=tucanuvem.patio=$PATIO_LAB"` e `docker logs "patio-$PATIO_LAB-tarefas"` antes de encerrar. Se um processo já saiu com `--rm`, examine a saída original do roteiro.
- O navegador adicional usa `docker build -t "patio-$PATIO_LAB-navegador:local" laboratorio` e `bash laboratorio/navegador`. Ele grava em ambos os apps. Durante a pane use `bash laboratorio/navegador falha`. O Chromium sem sandbox está limitado à bancada de conteúdo fictício e confiável, sem navegação externa.

## O SDK continua livre

Abra o arquivo `m`. A função `dev` monta só a pasta de trabalho correspondente, escolhe o UID e o GID locais para evitar arquivos de root, configura o cache NuGet em `api/.pacotes` e usa terminal interativo quando disponível. Uma instalação no contêiner descartável não instala runtime no host. Exemplos equivalentes, com comandos de leitura que podem ser repetidos.

```bash
# A
docker run --rm --user "$(id -u):$(id -g)" -e HOME=/tmp \
  -e NUGET_PACKAGES=/work/.pacotes -v "$PWD/api:/work" -w /work \
  mcr.microsoft.com/dotnet/sdk:10.0.405 dotnet --info
./m dotnet --info
docker run --rm --user "$(id -u):$(id -g)" -e HOME=/tmp \
  -v "$PWD/web:/work" -w /work node:26.14.0-alpine npm --version
./m npm --version
docker run --rm -it --user "$(id -u):$(id -g)" -e HOME=/tmp \
  -v "$PWD/api:/work" -w /work mcr.microsoft.com/dotnet/sdk:10.0.405 bash
# Após sair do Bash interno com exit
./m shell
```

Aplique o mesmo padrão a `./m dotnet restore --locked-mode` e `./m dotnet build --no-restore` em A. Para a web, `./m npm ci` recria as dependências locais da pasta, `./m npm run build` gera rotas e artefatos e `./m npm run check` confere os tipos. As mudanças de código entram na imagem somente num novo build. Para editar no Zed e rever o efeito, use outro nome de bancada, reconstrua, compare os logs e execute as provas. A opção de polling do SDK atende comandos como `./m dotnet watch build`. Isso recompila arquivos. A bancada não recarrega automaticamente a versão de produção. A depuração usa a revisão no rodapé, `X-Pedido` na resposta direta e logs por contêiner.

## Arquivos e responsabilidades

| Caminho | Decisão e controle |
| --- | --- |
| `api/`, `web/` | Duas instâncias da mesma dupla de imagens. Em produção até os digests podem divergir. Uma aplicação não chama a outra. |
| `compose.yaml`, `apps/compose.yaml`, `infra/Caddyfile` | Somente servidor. Base compartilhada, projetos de nomes distintos e proxy. O arquivo `.env.example` é um molde público. |
| `db/` | Papéis só na inicialização ou em restauração vazia, esquema 01, expansão 02, diagnóstico e exportação ordenada. |
| `.github/workflows/entrega.yml`, `scripts/` | Exemplo para um repositório separado. O workflow não é acionado por extrair o anexo. Prepare primeiro os segredos, nomes, permissões e saída de rede do runner no capítulo 6. |
| `infra/patio-*`, `scripts/copia`, `scripts/restaurar` | Servidor e cofre SFTP independente. Faça a recuperação em outra VM. `scripts/permissoes` executa a contraprova nessa cópia. |
| `obs/` | Extensão opcional de métricas. `obs/paineis/patio.json` é o painel provisionado. Regras locais não enviam notificações sozinhas. |
| `laboratorio/` | Scripts com portas em loopback, cofre local e credenciais aleatórias. Execute com dados descartáveis. |

### Ambientes verificados e fronteiras da prova

- Docker 29.10.2 e Compose v5.8.1. SDK .NET 10.0.405, ASP.NET Core 10.0.16, Npgsql 10.0.4 e PostgreSQL 18.7 Alpine. Node 26.14.0 Alpine, Solid 1.9.20, Solid Start 1.170.1, Solid Router 1.170.44, Vite 8.4.2 e Nitro 3.0.261211-rc. A versão candidata de Nitro exige revalidar antes de promover para uso real. Confira patches e suporte antes de instalar.
- Caddy 2.11.9, restic 0.18.0, Prometheus 3.17.0, Node Exporter 1.9.1, Grafana 13.4.0 e Playwright 1.66.0. Validação de build e tipos, navegação, operações SQL, permissão recusada, restauração, recuo, espera, três alvos, oito consultas, pane parcial e recuperação na bancada.
- O host de referência é Ubuntu Server 24.04 LTS. A execução local não cria VM, endereço público, rede de produção, certificado ACME, runner do Actions ou cofre SFTP. A validação estática de configuração não substitui essas operações. Registre as suas evidências de leitura e escrita, segurança e duração antes de oferecer um serviço a terceiros.
- O exemplo tem uma única conta HTTP Basic de estudo, sem gestão de usuários finais, alta disponibilidade ou promessa de zero interrupções. Para produção, reveja autorização, privacidade, proteção contra abuso, integridade da cadeia de imagens, restauração independente e atualização de componentes.

## O que permanece em cada troca

Em `bash scripts/testar-entrega` o registro, o Compose e o cliente HTTP são simulados sem rede. Após A e B, C falha. A versão ativa volta para B e a alternativa continua sendo A, mesmo ao reenviar B. O ensaio compara os dois identificadores de imagem, o destino, a rede e a revisão. Uma primeira instalação recusada deixa `.estado/<app>.recusada` para diagnóstico. Ela não vira uma opção de volta. Confira o estado dos contêineres antes de intervir. Na conferência efetiva do servidor, o título identifica o módulo e o rodapé deve trazer a revisão solicitada para a interface e a API. A simulação testa o recuo com respostas preparadas. O script não garante recuperação automática de uma interrupção no meio da troca.

No fim do roteiro local, a API de Tarefas volta à v2 antes da pane. `quebrar` guarda a imagem em uso e troca a porta. `recuperar` usa a imagem guardada, confere a identidade e consulta por SQL o ID e o nome do cadastro feito no Catálogo. Mesmo que 100 registros mais recentes o retirem da tela, o comprovante continua verificável. Só depois o roteiro pede v1.

## O primeiro cadastro depois da perda

Veja [a recuperação](diagramas/desenho-07.mmd). A comparação é feita antes das novas escritas. Depois dos testes de permissões, `laboratorio/testar.sh retorno` exige os dois cadastros na cópia, sem presumir o próximo ID exato. A restauração do laboratório agora deixa um registro de teste adicional em cada destino. A lista mostra os 100 maiores identificadores. O laboratório confere os dois registros originais por SQL e o item mais recente de cada módulo pela API e pelo atributo `data-item` no HTML. Nas novas escritas, a conferência associa o ID ao nome no mesmo item renderizado. Faça a prova sem outras escritas simultâneas. Os desenhos editáveis estão em `diagramas/`. O verificador do acervo compara o conjunto e o conteúdo dos arquivos.

A primeira subida também envia JSON com nome duplicado e campo extra pela entrada autenticada. Cada recusa exige 400 e lista vazia antes do primeiro 201. Consulte a decisão de compatibilidade no capítulo 6.
