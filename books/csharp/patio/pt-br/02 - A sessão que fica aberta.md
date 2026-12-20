# 2. A sessão que fica aberta

É tentador desligar o login por senha logo que a primeira conexão funciona. Imagine que a chave foi instalada em `root` e você acabou de impedir justamente esse usuário de entrar. A conexão existente talvez continue viva. Fechá-la para testar o resultado elimina a saída mais simples.

## Três identidades e uma rota de volta

SSH (*Secure Shell*) autentica as duas pontas. A chave do **host** responde se chegamos à máquina certa. Sua chave pessoal responde quem está pedindo acesso. A chave de entrega terá outro dono, outra política e uma única função no capítulo 6. A senha da interface web da oficina também será independente.

![As contas de operação e entrega têm funções distintas. O resgate da provedora oferece outra entrada para o disco.](imagens/desenho-02.png)

Antes da primeira mudança, abra o console da VM e confirme que consegue entrar e executar `sudo -v`. Na VPS confira previamente o acesso pelo painel e o procedimento de emergência. Um terminal web que também dependa de SSH não cobre uma configuração quebrada do servidor SSH. Ensaiar o modo de recuperação exige uma janela em máquina vazia. Ele pode reiniciar em outro sistema e montar o disco em `/mnt`. Confirme com `lsblk` e `findmnt /mnt` antes de editar. Filesystem significa sistema de arquivos. O `/etc` desse ambiente pertence ao resgate. O seu pode estar em `/mnt/etc`. Se não tem um caminho testado para voltar, mantenha a configuração de acesso inicial.

```bash
# A
install -d -m 700 ~/.ssh
ssh-keygen -t ed25519 -a 64 -f ~/.ssh/patio_admin
ssh-keygen -lf ~/.ssh/patio_admin.pub
```

Escolha outro nome se já existir. Defina uma frase secreta. `-a` aumenta o trabalho para tentar decifrar uma chave privada roubada, `-f` seleciona o arquivo e `-l` imprime a impressão digital. Só o arquivo terminado em `.pub` pode ir para o instalador. Compare a identidade do **servidor** por um canal independente, como o console confiável da máquina instalada.

```bash
# Console da VM ou da VPS no sistema instalado, administrador em sua pasta pessoal
ssh-keygen -lf /etc/ssh/ssh_host_ed25519_key.pub
```

O exemplo a seguir vale para uma imagem que permite o primeiro acesso como `root` pela porta 22. Use o usuário inicial do painel ou `operador` na VM. Se a porta for outra, adapte as regras dos dois firewalls, use `-p` no ssh e `-P` no scp e revise a automação de entrega antes de habilitá-la. Se a conta ainda não tem a chave e o único acesso é o console da provedora, permaneça lá e comece pela criação de `operador`.

```bash
# A, confirme usuário e porta no painel antes de copiar este exemplo para root e porta 22
read -rp 'IP do servidor: ' IP
ssh -o HostKeyAlgorithms=ssh-ed25519 -o IdentitiesOnly=yes -i ~/.ssh/patio_admin root@"$IP"
```

Compare o SHA-256 exibido antes de aceitar. `known_hosts` guarda a associação. Uma divergência posterior pode significar reinstalação, IP reaproveitado ou interceptação. Pare, confira no console e só após confirmar uma troca legítima remova a entrada específica com `ssh-keygen -R "$IP"` em A. Obter a chave da mesma rede e aceitá-la automaticamente não resolve a dúvida.

## Prepare o sucessor

Se `operador` já existe, não recrie a conta. Se já entra com a chave final, passe ao teste do segundo terminal. Se tem só senha, use a alternativa para conta existente logo abaixo. Na VPS nova, com sessão administrativa aberta no sistema instalado, comece por criar o usuário.

```bash
# Console ou primeira sessão como root, apenas se operador não existe
adduser operador
usermod -aG sudo operador
```

`-aG` acrescenta um grupo sem substituir os anteriores. Defina uma senha pessoal para sudo. Ela continuará útil mesmo depois de desativar senhas no SSH. Se a imagem usa outra conta administrativa em vez de root, execute com sudo. Escolha **uma** forma de instalar a chave.

**Conta existente que admite senha.** Em A, depois de verificar a impressão do host, use `ssh-copy-id -i ~/.ssh/patio_admin.pub operador@"$IP"`. O utilitário acrescenta a chave. Se a conta já tem chaves de outras pessoas, não substitua o arquivo. Confira quem ainda deve ter acesso.

**Conta nova e raiz acessível pela sua chave.** Transfira só o arquivo público. O teste antes da escrita impede substituir uma lista de chaves já existente.

```bash
# A, apenas quando o acesso inicial a root já foi verificado
ssh -i ~/.ssh/patio_admin root@"$IP" '
  set -e
  install -d -o operador -g operador -m 700 /home/operador/.ssh
  cd /home/operador/.ssh
  test ! -e authorized_keys
  test ! -L authorized_keys
  install -o operador -g operador -m 600 /dev/stdin authorized_keys
  ssh-keygen -lf authorized_keys
' < ~/.ssh/patio_admin.pub
```

**Conta nova e acesso apenas pelo console ou pela senha inicial de root.** Você já está no sistema instalado. Prepare o arquivo sem reabilitar login remoto de root.

```bash
# Console ou primeira sessão, root
install -d -o operador -g operador -m 700 /home/operador/.ssh
cd /home/operador/.ssh
test ! -e authorized_keys && test ! -L authorized_keys &&
  install -o operador -g operador -m 600 /dev/null authorized_keys
```

Se falhar, pare e examine o que já existe. No arquivo novo use `nano authorized_keys`, cole a linha inteira de `patio_admin.pub` e salve. Confira `ssh-keygen -lf authorized_keys`. O arquivo sem `.pub` é privado e permanece em A.

### Teste comum às três alternativas

Compare a impressão digital obtida com a da sua chave **pessoal** em A. Os modos 700 e 600 dão só ao dono a travessia do diretório e a leitura e escrita do arquivo, à parte privilégios administrativos. Um arquivo gravável por outra pessoa pode fazer o servidor rejeitar o login.

```bash
# A, segundo terminal, redefina IP
read -rp 'IP: ' IP
ssh -F /dev/null -o ControlMaster=no -o ControlPath=none -o IdentityAgent=none \
  -o IdentitiesOnly=yes -o PreferredAuthentications=publickey \
  -i ~/.ssh/patio_admin operador@"$IP"
```

```bash
# B, conserve aberta também a primeira sessão
id
sudo -v
sudo id -u
timedatectl
systemctl status ssh --no-pager
sudo journalctl -u ssh -n 25 --no-pager
```

O último ID deve ser zero. `systemd` supervisiona serviços. `status` mostra o estado atual e o journal conserva eventos. `-u` filtra a unidade e `-n` limita o trecho. Confira o relógio sincronizado. Minutos de diferença confundem a ordem de um incidente e podem invalidar um certificado.

## Mude uma coisa por vez

```bash
# A, envie só o fragmento de exemplo
scp -i ~/.ssh/patio_admin infra/sshd.conf.example operador@"$IP":sshd-patio.conf
```

```bash
# B, confirme que o destino ainda não existe
sudo ls /etc/ssh/sshd_config.d/
sudo install -m 644 sshd-patio.conf /etc/ssh/sshd_config.d/00-patio.conf
sudo sshd -t
sudo sshd -T | grep -E '^(pubkeyauthentication|permitrootlogin|passwordauthentication|kbdinteractiveauthentication) '
```

`-t` valida sintaxe e chaves. `-T` imprime a política efetiva global. Examine também blocos `Match` se houver regras por usuário ou origem. No Ubuntu, fragmentos incluídos cedo podem ganhar porque a primeira ocorrência costuma prevalecer. Espere `yes` só para chave pública nesses quatro campos. Antes de recarregar, confira a conexão concreta na próxima seção. Se a sintaxe falhar, remova o fragmento novo do conjunto ativo seguindo o recuo adiante.

### Uma chave que ainda não foi testada

Imagine dois terminais abertos. O primeiro entrou como operador por senha. No segundo, a frase da chave nem foi pedida e você já vê o prompt. Se o cliente reaproveitou uma conexão existente, a segunda janela não testou a nova credencial. Por isso o comando anterior desliga o compartilhamento de conexões e o agente e escolhe uma identidade. `-F /dev/null` ignora arquivos de configuração do cliente que poderiam selecionar outra chave. Use o endereço real e a porta correta, sem depender de um apelido ou de opções implícitas. A frase secreta desbloqueia um arquivo em A. A senha que sudo pede autoriza uma ação em B. Faça uma conexão nova a cada alteração.

```bash
# B, dentro da conexão SSH de operador, antes do reload
read -r origem porta_cliente destino porta_ssh <<< "$SSH_CONNECTION"
printf 'cliente %s → servidor %s, porta %s\n' "$origem" "$destino" "$porta_ssh"
sudo sshd -T -C "user=operador,addr=$origem,host=$origem,laddr=$destino,lport=$porta_ssh" |
  grep -E '^(pubkeyauthentication|permitrootlogin|passwordauthentication|kbdinteractiveauthentication|authenticationmethods) '
```

O primeiro endereço é o que o servidor vê. Atrás de um roteador doméstico provavelmente difere do endereço local do notebook. O último número é a porta do serviço. A porta temporária do cliente pode mudar a cada conexão. `-C` simula essa combinação de usuário e origem. Se houver `Match Host` com resolução de nomes, use também o nome resolvido correto em `host`. Confira separadamente `user=root` para a proibição de root. Verifique `AuthenticationMethods` se houver exigência de um segundo fator. Uma configuração sintaticamente válida pode exigir duas provas das quais você só tem uma.

Somente se a sintaxe e a política estiverem corretas, execute em B `sudo systemctl reload ssh`. Deixe B aberto. Faça de novo o teste de A, confira sudo e só depois avance ao firewall. **Se o teste falhar**, na sessão preservada mova apenas o fragmento recém-criado para um nome livre fora dos arquivos incluídos, por exemplo `sudo mv -n /etc/ssh/sshd_config.d/00-patio.conf /root/patio-desativado.conf`. Confirme que saiu do diretório, rode `sudo sshd -t` e só então recarregue e repita o teste. No resgate use o caminho do disco montado e volte ao boot normal. Recarregar o SSH do sistema de resgate não corrige o do disco.

## As duas barreiras

No firewall gerenciado da provedora prepare a permissão TCP 22 da sua origem administrativa estável **antes** de aplicar bloqueio padrão de entrada. Inclua a origem IPv6 quando usada. Adie a abertura de 80 e 443 até a etapa de publicação. Verifique a cobertura de cada família de endereços no serviço contratado. Preserve tráfego de retorno e ICMP necessário ao funcionamento da rede. Se o IP residencial muda, planeje atualização via console ou uma rede administrativa com saída estável.

```bash
# B, apenas em VM ou VPS dedicada, nunca no Linux pessoal
sudo apt update
sudo apt install ufw
sudo ufw status verbose
grep '^IPV6=' /etc/default/ufw
read -rp 'IP ou CIDR administrativo confirmado: ' ORIGEM
sudo ufw allow from "$ORIGEM" to any port 22 proto tcp
sudo ufw status numbered
sudo ufw show added
```

Pare aqui. Compare a origem escrita com a sessão atual, inclua a segunda família de endereços se necessária e confirme o console. Se o UFW já estiver ativo, cada alteração vale imediatamente. Na máquina nova e dedicada, prossiga apenas com o acesso administrativo demonstrado. Se estiver usando o IP visto em `SSH_CONNECTION`, confira em uma segunda conexão se ele se mantém. Um único endereço IPv6 usa `/128`. Um prefixo menor pode permitir outros computadores. Não use `any` como origem administrativa. A permissão de saída atende, entre outros, DNS, sincronização do relógio e atualizações. Ela também permite que um processo comprometido envie dados para fora. O controle de saída é outra política.

```bash
# B, confirme a pergunta interativa só depois dessa revisão
sudo ufw default deny incoming
sudo ufw default allow outgoing
sudo ufw enable
sudo ufw status numbered
sudo ss -lntup
```

UFW é o administrador de regras do Ubuntu. Exija IPv6 coberto quando ativo e repita a permissão SSH por origem antes de habilitar. CIDR descreve uma faixa por prefixo, como um único IPv4 com `/32`. Revise permissões antigas. Uma permissão ampla para SSH anula a intenção da restrita. Após cada barreira, abra outra sessão. Se falhar, pelo console corrija a origem na camada que acabou de mudar. Não feche as sessões válidas até concluir.

`ss` lista sockets, os pontos em que processos esperam tráfego. Uma porta publicada pelo Docker pode atravessar tradução de destino e a cadeia de encaminhamento antes das regras normais de entrada do UFW. Por isso o banco ficará sem publicação. Não desligue o gerenciamento de regras do Docker. Confronte `docker ps`, regras da provedora e tentativas externas IPv4 e IPv6 nas portas previstas no capítulo 4.

### Duas listas, três tentativas

No [firewall da Hostinger](https://www.hostinger.com/support/8172641-how-to-use-a-managed-vps-firewall-at-hostinger/) monte primeiro o conjunto com a exceção para a sua origem. Um conjunto com descarte padrão e sem permissões pode fechar a entrada inteira. Aplique à VPS correta, sincronize e teste de novo. Repita a prova depois do UFW. Uma regra permissiva no Ubuntu nunca recupera um pacote já descartado pela provedora. Mantenha o painel protegido pelo segundo fator acessível fora da VPS. Para IPv6, preservar as mensagens de controle necessárias, como *Packet Too Big*, evita falhas em transferências maiores. Consulte a [orientação sobre ICMPv6](https://www.rfc-editor.org/rfc/rfc4890.html).

| De onde parte a tentativa para a sua máquina? | O que deve acontecer? | O que o resultado separa? |
| --- | --- | --- |
| A, rede autorizada, chave correta | Nova sessão e sudo | Rede, autenticação e privilégio |
| A, mesma rede, chave de teste sem cadastro | Recusa de autenticação | O servidor foi alcançado e negou a identidade |
| Outra rede sua, fora da lista | Nem chegar à autenticação | Se aparecer pedido de chave, reveja as duas barreiras, inclusive IPv6 |

Se a conexão expira, confirme primeiro endereço, família, rota e filtros, sem alterar chaves. Uma recusa imediata é compatível com ausência de serviço ou rejeição explícita. Pelo console, veja `sudo ss -lntp`, `systemctl status ssh.socket ssh` e o journal. Se aparece `Permission denied (publickey)`, examine usuário, impressão da chave, dono e permissões com `namei -l /home/operador/.ssh/authorized_keys`. Não torne o arquivo gravável por todos para tentar consertar. Quando o IP doméstico muda, adicione a origem nova nas duas camadas, comprove o acesso e só então retire a antiga. Uma rede privada de administração compensa quando as origens mudam muito, mas exige outra credencial e um resgate independente. Trocar a porta só reduz parte do ruído dos registros.

### Quando abrir para a web

Deixe as entradas públicas fechadas até preparar a publicação do capítulo 6. Confirme que nenhum painel já atende nelas. Na VPS com domínio real, antes de iniciar o Caddy, faça em B e permita o mesmo tráfego no painel.

```bash
sudo ufw allow 80/tcp
sudo ufw allow 443/tcp
sudo ufw status numbered
```

O Compose também publica UDP 443 para HTTP/3. Para oferecê-lo use `sudo ufw allow 443/udp` e permita-o no painel. Se quiser apenas TCP, retire também a publicação UDP do Compose na sua instalação e ajuste conscientemente a verificação do capítulo 3. Deixar a porta fora do UFW, isoladamente, não garante o bloqueio. Na VM de estudo restrinja os clientes à rede privada do ensaio.

## Correções com volta prevista

```bash
# B, máquina nova e acesso testado
sudo apt update
apt list --upgradable
sudo apt upgrade
systemctl list-timers 'apt-*'
test ! -f /var/run/reboot-required || cat /var/run/reboot-required
```

O primeiro passo atualiza índices. Leia a proposta antes de instalar. Confira em `/etc/apt/apt.conf.d/` a política de atualizações automáticas e os registros de `unattended-upgrades`. Combine uma janela se houver processos em uso. Para reiniciar a VM vazia use em B `sudo systemctl reboot`. As sessões caem. Entre outra vez e confira `systemctl --failed`, `uptime` e `sudo journalctl -b -p err`, que filtra erros deste boot. Mais tarde, reiniciar afetará ambos os sites.

### A atualização de ontem vale para hoje?

Em B veja `apt-cache policy unattended-upgrades`. Se instalado, simule com `sudo unattended-upgrade --dry-run --debug` e mantenha a saída privada. Confira uma atualização proposta e uma origem excluída, se houver. Um timer ativo diz quando um trabalho pode rodar. A lista de origens define o que ele aceita. Compare com `/var/log/unattended-upgrades/` e agende a revisão dos pacotes de outras origens, inclusive Docker. Atualizar o motor não substitui uma imagem vulnerável de uma aplicação. Essa troca passará pelos testes do capítulo 6.

Revisão de 20/12/2026 com [opções do cliente SSH](https://man.openbsd.org/ssh_config), [opções de teste do sshd](https://man.openbsd.org/sshd), [chaves no painel](https://www.hostinger.com/support/4792364-how-to-use-ssh-keys-at-hostinger-vps/) e [console web](https://www.hostinger.com/support/how-to-use-the-web-console-in-hostinger/).

## Fontes e versões

Consulta em 18/12/2026. Ubuntu Server 24.04 LTS com OpenSSH da distribuição. [Conexão inicial](https://www.hostinger.com/support/5723772-how-to-connect-to-your-vps-via-ssh-at-hostinger/), [resgate](https://www.hostinger.com/support/5726577-how-to-use-emergency-mode-on-your-vps-at-hostinger/), [firewall gerenciado](https://www.hostinger.com/support/8172641-how-to-use-a-managed-vps-firewall-at-hostinger/), [OpenSSH](https://documentation.ubuntu.com/server/how-to/security/openssh-server/), [sshd](https://man.openbsd.org/sshd.8), [UFW](https://documentation.ubuntu.com/server/how-to/security/firewalls/), [Docker e filtros](https://docs.docker.com/engine/network/packet-filtering-firewalls/) e [atualizações](https://documentation.ubuntu.com/server/how-to/software/automatic-updates/). Aplique e confirme no sistema escolhido.

## Sua vez

Na VM, antes de restringir o acesso, tente uma segunda sessão apontando para uma chave que não foi autorizada, com o agente desativado pela opção `-o IdentityAgent=none` e autenticação pública apenas. Encontre a tentativa no journal. Entre com a chave certa e teste o console.

### Depois da tentativa

Registre a impressão digital pública, qual usuário obteve sudo, a origem autorizada e o procedimento de recuo. Uma tentativa recusada, uma aceita e uma recuperação independente valem mais que uma única conexão bem-sucedida.

[Baixar os exemplos do Pátio](arquivos/patio.tar.gz) · [Voltar ao sumário](Sum%C3%A1rio.md)
