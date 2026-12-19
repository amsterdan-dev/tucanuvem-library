# Staging do MyMeetings

O staging roda as imagens Release do MyMeetings no Docker. O Caddy atende em
[mymeetings.localhost:5444](https://mymeetings.localhost:5444) com sua CA
local e HSTS. A API, o frontend e o PostgreSQL se comunicam por redes
privadas. O [Mailpit](http://127.0.0.1:8060) recebe os e-mails de teste.
As portas publicadas ficam na interface de loopback.

O script gera a senha e a chave de criptografia em processos Node no Docker. Confira os dois arquivos de estado sem revelar seu conteúdo. Se a geração falhar, repita o comando. Uma chave válida já instalada fica intacta. Um arquivo vazio exige recuperar a chave original ou, em instalação nova e sem dados, afastar o arquivo vazio. O cliente de prova usa a rede do gateway e verifica a CA e o nome do servidor. Para verificar também a publicação da porta na sua máquina, abra o endereço no navegador.

## Publicar e voltar à versão anterior

Em cada versão, use uma tag nova para o conjunto formado pela API, pelo
frontend e pelo migrator. O deploy usa as imagens dessa tag, aplica as
migrations e verifica HTTPS, readiness, HTML renderizado e o cookie
antiforgery. Para abrir o site no navegador, confie na CA
`.local/staging/root.crt` no perfil de teste.

```bash
./scripts/staging.sh build v1
./scripts/staging.sh deploy v1
./scripts/staging.sh seed
```

Para repetir esses comandos, use `./m staging` seguido da mesma operação e argumentos. Rode o seed uma vez por banco de teste. As contas de demonstração estão
documentadas no [script de seed](../src/Database/CompanyName.MyMeetings.Database/Scripts/SeedDatabase.sql).
A configuração de staging usa cookies Secure e mantém as chaves de sessão
em volume. O backend só recebe tráfego da rede privada e usa a configuração
da terminação TLS para reconhecer a origem HTTPS.

Depois de preparar a próxima versão, publique-a e mantenha a tag anterior
disponível para o rollback.

```bash
./scripts/staging.sh build v2
./scripts/staging.sh deploy v2
./scripts/staging.sh rollback v1
```

O rollback troca as imagens da API e do frontend e conserva os volumes. As
migrations aplicadas continuam no banco. Use uma versão anterior que seja
compatível com o schema atual. Valide cada troca com
`./scripts/staging.sh smoke`.

## Restaurar o PostgreSQL em um volume vazio

Gere um dump lógico no formato custom. Guarde esse arquivo e o arquivo
`encryption-key` do ambiente em armazenamento protegido. A restauração
importa o dump em uma transação no banco vazio.

```bash
./scripts/staging.sh backup mymeetings.dump

export COMPOSE_PROJECT_NAME=mymeetings-restore
export MYMEETINGS_STAGING_STATE_DIR=.local/staging/restore
export MYMEETINGS_STAGING_HTTPS_PORT=5445
export MYMEETINGS_STAGING_MAIL_PORT=8061

install -d -m 700 "$MYMEETINGS_STAGING_STATE_DIR"
install -m 600 .local/staging/encryption-key "$MYMEETINGS_STAGING_STATE_DIR/encryption-key"
./scripts/staging.sh restore mymeetings.dump
./scripts/staging.sh deploy v1
```

Acesse [mymeetings.localhost:5445](https://mymeetings.localhost:5445) com
a CA do ambiente restaurado. Faça login de novo e confira as propostas
e os grupos que estavam no dump. Cada projeto Compose usa sua própria CA,
seu próprio volume de chaves de sessão e seu próprio PostgreSQL.

`./scripts/staging.sh down` encerra os containers do projeto selecionado
e conserva seus volumes e arquivos locais.

## Resultado do teste do checkpoint

O Playwright passou pelo domínio HTTPS e verificou o cookie de sessão Secure
no fluxo de cadastro, login, proposta e aprovação. O rollback voltou às
imagens anteriores com as sessões e os dados intactos. A restauração em um
segundo projeto recuperou o grupo aprovado e permitiu um novo login. Uma
proposta gravada depois do backup ficou só no ambiente de origem.
