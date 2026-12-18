# 2. A sessão que fica aberta

É tentador desligar o login por senha logo que a primeira conexão funciona. Imagine que a chave foi instalada em `root` e você acabou de impedir justamente esse usuário de entrar. A conexão existente talvez continue viva. Fechá-la para testar o resultado elimina a saída mais simples.

## Três identidades e uma rota de volta

SSH (*Secure Shell*) autentica as duas pontas. A chave do **host** responde se chegamos à máquina certa. Sua chave pessoal responde quem está pedindo acesso. A chave de entrega terá outro dono, outra política e uma única função no capítulo 6. A senha da interface web da oficina também será independente.

```mermaid
flowchart LR
  A[Chave pessoal] --> S[OpenSSH]
  D[Chave de entrega] --> S
  S --> O[operador com sudo]
  S --> E[entrega com comando limitado]
  P[Conta protegida da provedora] --> R[Resgate fora do SSH]
  R --> F[Disco do Ubuntu]
  O --> F
```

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

```bash
# A, informe o endereço do inventário
read -rp 'IP do servidor: ' IP
ssh -o HostKeyAlgorithms=ssh-ed25519 -o IdentitiesOnly=yes -i ~/.ssh/patio_admin root@"$IP"
```

Para a VM com `operador` já criado use esse nome no lugar de `root`. Use o login inicial permitido pela imagem. Compare o SHA-256 exibido antes de aceitar. `known_hosts` guarda a associação. Uma divergência posterior pode significar reinstalação, IP reaproveitado ou interceptação. Pare, confira no console e só após confirmar uma troca legítima remova a entrada específica com `ssh-keygen -R "$IP"` em A. Obter a chave da mesma rede e aceitá-la automaticamente não resolve a dúvida.

## Prepare o sucessor

```bash
# Só na VPS recém-instalada, primeiro login root em /root, se operador não existe
adduser operador
usermod -aG sudo operador
```

`-aG` acrescenta um grupo sem substituir as associações anteriores. Dê ao administrador uma senha própria para sudo. Se entrou inicialmente com a chave pessoal em root e o login por senha já está desativado, instale **apenas essa chave pública** pelo console ou pela sessão aberta.

```bash
# A, se o acesso inicial a root com essa chave foi conferido e a conta é nova
ssh -i ~/.ssh/patio_admin root@"$IP" 'install -d -o operador -g operador -m 700 /home/operador/.ssh && install -o operador -g operador -m 600 /dev/stdin /home/operador/.ssh/authorized_keys' < ~/.ssh/patio_admin.pub
```

O comando substitui o arquivo de uma conta nova. Em conta existente que aceite senha use em A `ssh-copy-id -i ~/.ssh/patio_admin.pub operador@"$IP"` para acrescentar a chave. Os modos 700 e 600 dão só ao dono a travessia do diretório e a leitura e escrita do arquivo. O servidor pode rejeitar uma chave se outra pessoa puder substituir esse arquivo.

```bash
# A, segundo terminal, redefina IP
read -rp 'IP: ' IP
ssh -i ~/.ssh/patio_admin -o IdentitiesOnly=yes -o PreferredAuthentications=publickey operador@"$IP"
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

`-t` valida sintaxe e chaves. `-T` imprime a política efetiva global. Examine também blocos `Match` se houver regras por usuário ou origem. No Ubuntu, fragmentos incluídos cedo podem ganhar porque a primeira ocorrência costuma prevalecer. Espere `yes` só para chave pública nesses quatro campos. Somente então execute em B `sudo systemctl reload ssh`. Repita a entrada por chave em outro terminal e valide sudo. Em caso de erro, na sessão preservada, mova o fragmento para fora do diretório com `sudo mv /etc/ssh/sshd_config.d/00-patio.conf /root/patio-desativado.conf` e repita a validação e o reload. No resgate use o caminho do disco montado e volte ao boot normal.

## As duas barreiras

No firewall gerenciado da provedora prepare a permissão TCP 22 da sua origem administrativa estável **antes** de aplicar bloqueio padrão de entrada. Inclua a origem IPv6 quando usada. Para a publicação, permita TCP 80 e 443 ao público, opcionalmente UDP 443 para HTTP/3. Verifique a cobertura de cada família de endereços no serviço contratado. Preserve tráfego de retorno e ICMP necessário ao funcionamento da rede. Se o IP residencial muda, planeje atualização via console ou uma rede administrativa com saída estável.

```bash
# B, apenas em VM ou VPS dedicada, nunca no Linux pessoal
sudo ufw status verbose
grep '^IPV6=' /etc/default/ufw
read -rp 'IP ou CIDR administrativo confirmado: ' ORIGEM
sudo ufw allow from "$ORIGEM" to any port 22 proto tcp
sudo ufw default deny incoming
sudo ufw default allow outgoing
sudo ufw allow 80/tcp
sudo ufw allow 443/tcp
sudo ufw allow 443/udp
sudo ufw enable
sudo ufw status numbered
sudo ss -lntup
```

UFW é o administrador de regras do Ubuntu. Exija IPv6 coberto quando ativo e repita a permissão SSH por origem antes de habilitar. CIDR descreve uma faixa por prefixo, como um único IPv4 com `/32`. Revise permissões antigas. Uma permissão ampla para SSH anula a intenção da restrita. Após cada barreira, abra outra sessão. Se falhar, pelo console corrija a origem na camada que acabou de mudar. Não feche as sessões válidas até concluir.

`ss` lista sockets, os pontos em que processos esperam tráfego. Uma porta publicada pelo Docker pode atravessar tradução de destino e a cadeia de encaminhamento antes das regras normais de entrada do UFW. Por isso o banco ficará sem publicação. Não desligue o gerenciamento de regras do Docker. Confronte `docker ps`, regras da provedora e tentativas externas IPv4 e IPv6 nas portas previstas no capítulo 4.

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

## Fontes e versões

Consulta em 18/12/2026. Ubuntu Server 24.04 LTS com OpenSSH da distribuição. [Conexão inicial](https://www.hostinger.com/support/5723772-how-to-connect-to-your-vps-via-ssh-at-hostinger/), [resgate](https://www.hostinger.com/support/5726577-how-to-use-emergency-mode-on-your-vps-at-hostinger/), [firewall gerenciado](https://www.hostinger.com/support/8172641-how-to-use-a-managed-vps-firewall-at-hostinger/), [OpenSSH](https://documentation.ubuntu.com/server/how-to/security/openssh-server/), [sshd](https://man.openbsd.org/sshd.8), [UFW](https://documentation.ubuntu.com/server/how-to/security/firewalls/), [Docker e filtros](https://docs.docker.com/engine/network/packet-filtering-firewalls/) e [atualizações](https://documentation.ubuntu.com/server/how-to/software/automatic-updates/). Aplique e confirme no sistema escolhido.

## Sua vez

Na VM, antes de restringir o acesso, tente uma segunda sessão apontando para uma chave que não foi autorizada, com o agente desativado pela opção `-o IdentityAgent=none` e autenticação pública apenas. Encontre a tentativa no journal. Entre com a chave certa e teste o console.

### Depois da tentativa

Registre a impressão digital pública, qual usuário obteve sudo, a origem autorizada e o procedimento de recuo. Uma tentativa recusada, uma aceita e uma recuperação independente valem mais que uma única conexão bem-sucedida.

[Baixar os exemplos do Pátio](arquivos/patio.tar.gz) · [Voltar ao sumário](Sum%C3%A1rio.md)
