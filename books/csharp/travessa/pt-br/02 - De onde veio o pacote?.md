# 2. De onde veio o pacote?

O endereço responde no computador da oficina e falha no notebook ligado à VPN. Antes de atribuir isso ao HAProxy, pergunte ao kernel para onde ele enviaria o primeiro pacote. Uma rota mais específica pode estar levando o endereço “certo” à rede errada.

## Desenhe o caminho antes da ponte

IP identifica uma interface na rede. CIDR escreve o comprimento do prefixo após a barra. Em `10.77.40.0/24` os primeiros 24 bits são a parte comum, restando oito bits. Há 256 combinações. Reservamos o endereço de rede .0 e o de difusão .255. Dois convidados com prefixo /24 e endereços .21 e .31 tentam se alcançar diretamente. Em IPv4 usam ARP para descobrir qual endereço de enlace, o MAC, recebe o quadro. Se o destino estiver fora da rede, procuram uma rota mais específica ou o *gateway*, próximo salto para outras redes.

```bash
# H, inspeção antes de criar uma rede
ip -br address
ip route show table all
ip route get 10.77.40.21
virsh -c qemu:///system net-list --all
docker network ls --format '{{.Name}}'
docker network inspect --format '{{.Name}} {{json .IPAM.Config}}' $(docker network ls -q)
```

Uma rota padrão satisfaz `ip route get` mesmo quando a faixa está livre. Compare prefixos, inclusive um /16 de VPN que englobe nosso /24. Confira também as redes inativas que você usa em outros dias. Em caso de colisão, escolha uma faixa privada realmente livre e substitua de forma consistente no XML, Netplan, inventário, pacotes, regras, endereços da aplicação, Keepalived e restrição do k6. Não apague a rota da VPN para vencer o teste.

![A ponte leva ao balanceador. Os dois aplicativos consultam o primário, que alimenta a réplica.](imagens/desenho-02.png)

A ponte virtual é um switch de software. Aprender o MAC na ponte não implica conhecer o nome do site. O host tem um endereço no segmento para administrar os convidados. `vm/rede.xml` omite `forward`, desativa o DNS dessa rede e não oferece DHCP. Vamos atribuir os endereços estaticamente. Não crie a rede se o nome ou a interface já pertencerem a outro projeto.

```bash
# H, só depois de verificar a faixa e os nomes
virt-xml-validate vm/rede.xml network
virsh -c qemu:///system net-define vm/rede.xml
virsh -c qemu:///system net-start travessa-lab
virsh -c qemu:///system net-dumpxml travessa-lab
```

`net-define` registra a definição persistente. `net-start` liga a rede. No virt-manager selecione `travessa-lab` como origem da placa de cada VM. Mantenha o console aberto. Uma rede sem encaminhamento ainda permite que o host e os convidados se alcancem. É o firewall dos convidados que restringe as funções.

## Instalação com saída e execução isolada

Se precisar instalar pacotes, use temporariamente uma rede NAT de instalação **já disponível** no hipervisor. NAT traduz o endereço de saída para que as respostas encontrem a VM. Isso não publica automaticamente o servidor para a internet. Antes de ativar a aplicação, desligue o convidado, retire essa placa e confirme pela rota e pelo console que restou apenas o segmento do laboratório. Sem NAT disponível, leve as imagens e pacotes obtidos em ambiente autorizado. Os testes usam somente endereços locais.

```bash
# V, Ubuntu 24.04 novo, em /home/oficina, antes de retirar a saída
sudo apt update
sudo apt install openssh-server docker.io docker-compose-v2 ufw curl iproute2
sudo systemctl enable --now docker ssh
sudo docker compose version
sudo mkdir -p /srv/travessa
sudo chmod 700 /srv/travessa
mkdir -p ~/travessa
```

Se planeja a extensão do capítulo 10, instale também `keepalived` nos dois balanceadores durante essa janela e deixe o serviço parado até configurá-lo. Anote as versões instaladas. A bancada editorial usou outra distribuição dos pacotes Docker. Verifique `docker compose config -q` no próprio convidado.

Em cada console confira `ip -br link`. Adapte `vm/rede.yaml` ao nome real da placa e ao IP da tabela. Preserve uma cópia do Netplan anterior fora de `/etc/netplan`. Não mantenha outra definição DHCP para a mesma placa. Em imagens gerenciadas por cloud-init, ajuste a fonte da rede ou desative só a geração de rede nessa cópia depois de preparar o arquivo permanente. O erro clássico é aplicar um IP à segunda interface e perdê-la quando o NAT é retirado.

```bash
# V, console do convidado, em /home/oficina/travessa
sudo ls /etc/netplan
sudoedit /etc/netplan/70-travessa.yaml
sudo chmod 600 /etc/netplan/70-travessa.yaml
sudo netplan generate
sudo netplan try
ip route
ip route get 10.77.40.1
```

Cole o arquivo adaptado no editor. `generate` detecta problemas de sintaxe. `try` busca confirmação com prazo de retorno. Verifique o resultado pelo console mesmo depois de uma reversão. Espere a rota conectada pelo endereço correto. A interface privada não precisa de uma rota padrão.

| Nó | IP final no /24 | Origens e portas TCP autorizadas |
| --- | --- | --- |
| Host H | .1 | cliente SSH e HTTPS |
| lb01 e lb02 | .10 e .11 | .1 → 8443, 22. A administração 9999 fica em loopback |
| app01 e app02 | .21 e .22 | .1 → 22, balanceadores → 3000 e 8080 |
| db01 e db02 | .31 e .32 | .1 → 22, aplicações → 5432, réplica par → 5432 |
| IP virtual opcional | .9 | HTTPS no balanceador ativo |

O usuário SSH é `oficina`. Os processos usam os usuários das imagens. Execute as permissões específicas **antes** de ativar o filtro. Abaixo, o caso completo de app01, repetido em app02. Verifique se ainda existe uma permissão ampla que anularia o teste.

```bash
# V, console de app01 ou app02
sudo ufw default deny incoming
sudo ufw allow from 10.77.40.1 to any port 22 proto tcp
for lb in 10.77.40.10 10.77.40.11; do
  sudo ufw allow from "$lb" to any port 3000 proto tcp
  sudo ufw allow from "$lb" to any port 8080 proto tcp
done
sudo ufw enable
sudo ufw status numbered
```

Nos demais nós conserve o bloqueio padrão e SSH de .1. Para implementar as linhas restantes, em V de lb01 e lb02 use `sudo ufw allow from 10.77.40.1 to any port 8443 proto tcp`. Em cada banco, use `sudo ufw allow from 10.77.40.21 to any port 5432 proto tcp` e repita para .22 e para o IP do outro banco. Habilite e confira como acima. Se habilitar Redis no db01, permita 6379 só de .21 e .22. No compacto, una as regras de lb01 e app01 no .21 e as de app02 e db01 no .22. O balanceador passa a sair de .21. Remova permissões de IPs ausentes. Não habilite a extensão VRRP nesse perfil.

O Compose dos convidados usa a pilha de rede da **VM**. Assim, o filtro trata as portas de processos locais e não há portas publicadas por tradução do Docker. Na bancada não usaremos essa configuração. Nunca rode `vm/compose.yaml` no Linux pessoal. Lembre que uma interface IPv6 ativa requer filtragem equivalente. Confira `sudo ss -lntup` e as políticas de ambas as famílias.

## Chaves e nomes

```bash
# H, chave exclusiva, escolha outro nome se já existir
ssh-keygen -t ed25519 -f ~/.ssh/travessa
ssh-copy-id -i ~/.ssh/travessa.pub oficina@10.77.40.21
ssh -i ~/.ssh/travessa -o IdentitiesOnly=yes oficina@10.77.40.21
```

Compare primeiro a impressão digital do servidor com a do console. Se já usou a chave pública no cloud-init, omita `ssh-copy-id`. Repita com cada IP. Só use automação depois de confirmar uma segunda sessão e o sudo. Se o cliente acusar identidade alterada, pare e volte ao console.

DNS associa nomes a registros. `.test` é reservado para testes. Não existe uma delegação pública da oficina. Vamos dar ao cliente a resposta que usaríamos em um DNS local, sem alterar `/etc/hosts`. Quando a porta estiver ativa no capítulo 3, em H:

```bash
# H, use o caminho da CA do conjunto de VMs
curl --resolve travessa.test:8443:10.77.40.10 --cacert .estado/maquinas/ca.crt \
  -i https://travessa.test:8443/api/pronta
```

Com `--resolve` apenas essa chamada conecta àquele IP. O nome continua `travessa.test` no TLS e no HTTP. TCP estabelece a conexão para a porta 8443. No TLS o cliente pede o site por nome, verifica o certificado assinado pela autoridade local e negocia chaves. Depois envia o caminho HTTP. O HAProxy envia outro pedido na rede interna. O tráfego interno em texto claro é uma simplificação do segmento privado descartável. Em redes compartilhadas, reavalie TLS também nos saltos internos.

A bancada já pode fazer a contraprova. A CA dura sete dias e o certificado do site, seis. Se a experiência expirar, recomece com outro nome e outro conjunto. A chave da CA não deve sair da pasta restrita.

```bash
# A
docker run --rm --network none -v "$PWD/.estado/${LAB:?defina a bancada principal}:/lab:ro" \
  mcr.microsoft.com/dotnet/sdk:10.0.405 openssl verify -CAfile /lab/ca.crt \
  -verify_hostname travessa.test /lab/site.crt
```

Troque só o nome verificado por `errado.test`. A assinatura continua válida, a identidade solicitada deixa de ser válida. Desativar a verificação destruiria justamente a propriedade do teste. Se não houve sequer conexão TCP, volte à rota, ao endereço de escuta e ao filtro antes de investigar TLS.

## Leia cada permissão como uma conversa

Um colega entra em app01 por SSH e conclui que a rede de aplicação está pronta. Por que o diagnóstico ainda é fraco? A conexão veio de .1 e entrou na porta 22. A conexão que falta provar sairá de .10 e entrará em .21 na porta 8080. Mudaram os dois participantes e o serviço. A regra que resolveu a primeira pode ser irrelevante para a segunda.

Guarde esta experiência para o fim do capítulo 3, no **perfil padrão das VMs**, com serviços já ativos. Em H consulte o console de app01 se houver dúvida. Em V de app01, `ip route get 10.77.40.10` deve indicar a interface da oficina e a origem .21 para a volta. `sudo ss -lntp` mostra em qual endereço a API escuta. Uma escuta só em `127.0.0.1` jamais atenderia a .10.

```bash
# V de lb01, somente rede isolada. Espere chegar à API de app01.
curl --noproxy '*' --connect-timeout 2 --max-time 4 -i http://10.77.40.21:8080/api/pronta
```

```bash
# H, computador da oficina, fora da lista de origens para 8080
curl --noproxy '*' --connect-timeout 2 --max-time 4 -i http://10.77.40.21:8080/api/pronta
```

A primeira tentativa deve responder 200 quando o banco estiver pronto. A segunda deve falhar **antes** de HTTP. Se H recebeu até mesmo 404, chegou a um servidor. Revise origens, regras antigas e interfaces adicionais. Se as duas expiraram, não comemore a segunda. Desligar a máquina também faria esse teste passar. Só atribua a diferença ao filtro depois de confirmar a origem usada em cada rota e repetir a primeira tentativa. `--noproxy '*'` impede um proxy do ambiente de fazer o teste por você.

Esse par de provas não se transfere ao loopback compartilhado de A. No Docker a mesma interface aproxima os participantes. Nas VMs, mantenha a rede de saída de instalação desligada durante o exercício e confira também IPv6. Uma restrição de endereços identifica um caminho, sem autenticar o processo que iniciou a conexão. Para tráfego entre máquinas reais, reveja criptografia e identidade entre serviços.

## Versões e fontes

Ubuntu 24.04 LTS, libvirt 10, OpenSSL 3. O XML e o teste positivo e negativo de nome foram conferidos. Rotas e filtros são exercícios de VM. Consulta em 18/12/2026. [rede libvirt](https://libvirt.org/formatnetwork.html) · [firewall Ubuntu](https://documentation.ubuntu.com/server/how-to/security/firewalls/) · [OpenSSH](https://documentation.ubuntu.com/server/how-to/security/openssh-server/) · [domínios reservados](https://www.rfc-editor.org/rfc/rfc2606) · [certificados](https://docs.openssl.org/3.0/man1/openssl-req/) · [Netplan](https://netplan.readthedocs.io/en/stable/examples/).

## Sua vez

Preveja se H pode entrar por SSH em db01 e se pode consultar seu PostgreSQL diretamente. Repita o raciocínio a partir de app01. Ao terminar todo o volume, com os convidados removidos e sem outro usuário da rede, em H encerre `virsh -c qemu:///system net-destroy travessa-lab` e retire a definição com `virsh -c qemu:///system net-undefine travessa-lab`.

### Depois da tentativa

H administra db01 por SSH. A conexão TCP direta de H à 5432 deve ser negada. App01 alcança a porta e ainda precisa passar pela política de autenticação do banco. Compare depois da instalação com `timeout 3 bash -c 'exec 3<>/dev/tcp/10.77.40.31/5432'`, em H e V de app01. Um teste antes do servidor começar a ouvir não prova a eficácia do filtro.

[Baixar todos os arquivos do Travessa](arquivos/travessa.tar.gz) · [Voltar ao sumário](Sum%C3%A1rio.md)
