# Travessa · inventário dos convidados

Este arquivo pertence ao percurso Linux com KVM e libvirt. No host pessoal nunca inicie o Compose desta pasta. Ele compartilha a rede de **cada convidado**. A bancada de contêineres usa o Compose da raiz e não precisa desta sub-rede.

Faixa ilustrativa `10.77.40.0/24`, rede libvirt `travessa-lab` sem encaminhamento externo. Confira a ausência de sobreposição no host, Docker, LAN e VPN. Em caso de colisão é mais seguro permanecer na bancada até revisar em conjunto XML, Netplan, firewall, inventário, pacotes, Compose, autenticação do PostgreSQL, k6 e VRRP. Confirme em qual convidado está pelo console antes de administrar. A interface de exemplo é `enp1s0`. Não presuma que tem esse nome.

| Domínio libvirt | Nome no Ubuntu | IP | vCPU e RAM de partida | Função e portas de entrada |
| --- | --- | --- | --- | --- |
| — | Host Linux | 10.77.40.1 | Reservar memória para host e QEMU | Cliente SSH e HTTPS |
| travessa-lb01 | lb01 | 10.77.40.10 | 1 e 1 GiB | HAProxy 8443 TCP de .1 e administração 9999 somente em loopback |
| travessa-app01 | app01 | 10.77.40.21 | 2 e 1,5 GiB | Node 3000 e API 8080 TCP da entrada |
| travessa-app02 | app02 | 10.77.40.22 | 2 e 1,5 GiB | Node 3000 e API 8080 TCP da entrada |
| travessa-db01 | db01 | 10.77.40.31 | 2 e 2 GiB | PostgreSQL 5432 TCP das aplicações e do par, Redis opcional 6379 das aplicações |
| travessa-db02 | db02 | 10.77.40.32 | 2 e 2 GiB | Extensão de replicação, 5432 TCP do par e das aplicações |
| travessa-lb02 | lb02 | 10.77.40.11 | 1 e 1 GiB | Extensão de entrada, mesmas portas de lb01 |
| — | IP virtual | 10.77.40.9 | Sem VM própria | HTTPS 8443 na entrada que detém o endereço |

Ubuntu Server 24.04 LTS, usuário `oficina` com sudo, acesso SSH 22 TCP somente de .1 em todos os convidados. VRRP usa protocolo IP 112 apenas entre os dois balanceadores. Disco virtual individual inicial de 20 GiB, com margem adicional no banco para cópias e WAL. Antes de retirar uma extensão, identifique o escritor atual. Após a promoção, db02 é o primário. Mantenha-o ligado. Para ensaiar lb02 com cinco convidados, prefira fazer o teste de entrada antes da promoção. No perfil compacto, duas VMs de 2 vCPUs e 2 GiB cada. app01 acumula lb01 e app02 acumula db01. A origem do balanceamento passa a .21. A carga VM do k6 aponta para .10 no padrão.

## Registro a preencher por máquina

Anote onde fica o disco exclusivo, UUID, endereço MAC, IP, impressão digital da chave pública e confirmação de identidade única. Use uma folha privada. Não cole chaves nem senhas. Para cada nó guarde a data da última verificação, qual imagem iniciou, qual pacote recebeu e de que outros nós depende.

1. Use `rede.xml` para a rede privada e `rede.yaml` como modelo de endereço de uma interface. `cloud-init.example` contém um marcador de chave pública que precisa ser substituído para a instalação por imagem. Consulte os capítulos 1 e 2.
2. Remova a saída temporária após instalação e obtenção das imagens. Confira pelo console nome, endereço e ausência de rota externa. A pasta do usuário é `/home/oficina/travessa`. A pasta ativa é `/srv/travessa` sob administração de root.
3. `pacotes` gera uma pasta privada por destino no host. Transfira somente a pasta correspondente e as imagens conforme o capítulo 3. Não carregue a chave privada da autoridade nas VMs. Confira o serviço selecionado antes de iniciar. Nunca suba todas as funções numa VM.
4. Capítulos 4–11 indicam em quais nós observar e desfazer cada experimento. Certifique-se de ter parado a injeção de falhas antes de encerrar. Revise o único nó gravável e preserve a cópia que ainda importa.
5. Desligue por convidado, confirme o estado no libvirt e só então exclua a definição e o disco exclusivo conferidos no inventário. Retire a rede do laboratório por último. Não exclua a rede padrão nem imagens compartilhadas. Para repetir, reconstrua por nó e aplique a prévia do capítulo 12.
