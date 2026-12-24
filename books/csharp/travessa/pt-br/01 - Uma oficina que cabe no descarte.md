# 1. Uma oficina que cabe no descarte

Uma ceramista deixa um pedido no balcão de entrada. Uma bancada está fechada e a outra tem espaço. Se elas dependem da mesma prateleira para descobrir o que fazer, quantas coisas precisam quebrar para o trabalho parar? Antes de comprar uma segunda máquina, vamos tornar essa pergunta barata de testar.

O primeiro requisito é poder apagar tudo que criarmos sem perder um arquivo pessoal. O segundo é saber o que constitui uma máquina independente em cada teste. Um processo encerrado, um sistema operacional travado e uma tomada desligada deixam rastros diferentes.

## Quanto Linux cabe no seu Linux?

O **host** é o computador físico que você administra. Um **guest**, convidado, é um sistema operacional que inicializa sobre hardware virtual. O hipervisor organiza o uso do hardware pelos convidados. KVM, *Kernel-based Virtual Machine*, fornece no kernel Linux a infraestrutura para executar máquinas virtuais com assistência do processador. QEMU apresenta CPU e dispositivos virtuais. Ele também consegue emular por software, o que muda muito o custo de CPU. Libvirt oferece uma interface de gerenciamento e o virt-manager é um cliente gráfico dessa interface.

KVM 2 é o nome de uma oferta da Hostinger mencionada no outro volume. O número comercial não é uma versão do hipervisor nem indica quantas VMs você poderá abrir no seu notebook. Aqui você controla o hospedeiro e decide quanto dele ceder.

```bash
# H, usuário comum, na pasta do projeto
cat /etc/os-release
uname -m
lscpu
nproc
free -h
df -h .
df -h /var/lib/libvirt/images
ls -l /dev/kvm
test -r /dev/kvm && test -w /dev/kvm && echo 'KVM acessível'
docker version
docker compose version
```

Se o diretório do libvirt ainda não existe, confira a montagem que o receberá. Observe a arquitetura, núcleos físicos, processadores lógicos e o campo de virtualização. Em x86 procure `vmx` ou `svm`. Um sinalizador exposto pela CPU não assegura que o firmware habilitou o recurso nem que seu usuário pode abrir o dispositivo. Num sistema já virtualizado, a camada externa também decide se oferece virtualização aninhada. Se o arquivo existe e falta acesso, examine os grupos e o serviço da distribuição. Não torne `/dev/kvm` gravável por todos.

Uma vCPU é trabalho escalonável no host. Quatro convidados com duas vCPUs cada podem existir em quatro processadores lógicos, mas oito trabalhos simultâneos vão disputar tempo. Para memória, comece pelo campo `available` com o editor e o navegador **abertos**. Subtraia uma reserva que não quer gastar. Em uma máquina com 10 GiB disponíveis, deixar 3 GiB para variações permite no máximo 7 GiB adicionais, incluindo a sobrecarga do QEMU. Verifique de novo depois de cada boot.

| Perfil | Distribuição inicial | Limite da experiência |
| --- | --- | --- |
| Bancada | Docker local, sem VM | Uma única rede de loopback e um kernel |
| Compacto | app01 com HAProxy e app02 com PostgreSQL, 2 vCPUs e 2 GiB cada | Perder uma VM derruba duas funções |
| Padrão | lb01 com 1 vCPU e 1 GiB, app01 e app02 com 2 vCPUs e 1,5 GiB cada, db01 com 2 vCPUs e 2 GiB | 6 GiB só nos convidados |
| Extensão | db02 com 2 vCPUs e 2 GiB **ou** lb02 com 1 vCPU e 1 GiB | Antes de trocar, confira qual nó grava. Após a promoção, mantenha db02 ligado. Com cinco convidados, ensaie lb02 antes de promover ou retire só o seguidor identificado, aceitando a perda temporária de redundância. |

Comece com discos virtuais de 20 GiB por máquina e mais espaço no banco para cópias. Uma imagem QCOW2 registra blocos de disco em arquivo e admite alocação sob demanda. A soma dos tamanhos virtuais pode superar o espaço físico. Se todos crescerem juntos, o erro de escrita pode atingir até o sistema pessoal. Guarde margem e meça no diretório real das imagens.

![Linux pode hospedar convidados isolados com KVM e QEMU ou a bancada em Docker. Os contêineres compartilham o kernel.](imagens/desenho-01.png)

Há quatro kernels convidados no perfil padrão. Todos dependem de H. A caixa da bancada representa outro caminho de estudo. Não mantenha os dois ligados por hábito.

## Quantas falhas a segunda cópia realmente cobre?

Bia tem duas pessoas para anotar encomendas e uma única chave do prédio. Se uma sair para almoçar, a outra pode atender. Se a porta travar, ambas ficam do lado de fora. Pergunte agora o que desempenha o papel da chave em cada montagem.

| Falha proposta | Dois processos no mesmo Docker | VMs no mesmo Linux | Para sobreviver fora do laboratório |
| --- | --- | --- | --- |
| Uma API termina | A outra pode responder | A outra pode responder | Sonda que retire o destino e capacidade para toda a carga |
| O sistema de app01 trava | A bancada não separa os kernels | app02 pode permanecer no ar no perfil padrão | Entrada e dados ainda alcançáveis pela outra aplicação |
| O disco físico do Linux falha | Pode levar os dois volumes | Pode levar todas as imagens virtuais | Cópia recuperável em armazenamento independente |
| O operador executa uma alteração de dados incorreta | O banco comum aceita a alteração | Uma réplica pode reproduzir o erro | Histórico recuperável e reconciliação |

Chamamos de **domínio de falha** o conjunto que pode ser atingido pelo mesmo evento. Dois contêineres em uma VPS continuam no domínio de falha daquela VPS. Antes de pagar por outra, descubra qual interrupção pretende reduzir e se a segunda máquina dependerá do mesmo disco, da mesma entrada, da mesma conta administrativa ou da mesma zona.

Faça também a conta do perfil padrão. Somando 1 + 1,5 + 1,5 + 2, chegamos a 6 GiB só de convidados. Acrescentar db02 leva a 8 GiB **antes** do host, hipervisor, navegador e cache. Em uma máquina que oferece 8 GB, já há um problema mesmo sem discutir a diferença entre GB e GiB. Escolha Docker ou o perfil compacto de acordo com a memória disponível. Se o host estiver trocando páginas para disco, um atraso que parece ser da rede pode ter nascido no próprio laboratório.

## Uma bancada identificável

Escolha a [montagem a partir de uma pasta vazia](Montagem%20A%20-%20Um%20pedido%20em%20duas%20bancadas.md) ou use o pacote. Os dois caminhos levam à mesma pasta. Se montou à mão, pule a extração e continue com o inventário.

Extraia o [pacote do livro](arquivos/travessa.tar.gz) com o gerenciador de arquivos em uma pasta vazia. Abra `travessa/` no Zed. Abra `vm/inventario.md` para registrar a identidade por máquina e use `registro.md` para anotar as medidas. Guarde suas anotações fora do pacote. Escolha um nome novo para cada experiência, começando por letra minúscula, até 14 letras minúsculas ou algarismos. Usaremos `oficina`. Se houver projeto Compose de mesmo nome, escolha outro.

```bash
# A
export LAB=oficina
export D="$PWD/.estado/$LAB"
docker compose ls -a
docker ps -a --filter "label=com.docker.compose.project=travessa-${LAB:?defina a bancada principal}"
docker volume ls --filter "label=com.docker.compose.project=travessa-${LAB:?defina a bancada principal}"
```

Confira a lista antes de preparar. O nome do projeto é `travessa-$LAB`. Se ele já existir, escolha outro nome para a nova bancada e repita a conferência. Use o mesmo nome em todos os capítulos da bancada principal onde o exemplo define `LAB=oficina`. Ao retomar, volte à raiz de `travessa/`, repita os dois `export` em linhas separadas e confira `./m lab dc ps`. Sem `LAB`, os atalhos voltam ao nome `oficina`. Não repita a preparação na retomada.

```bash
bash ops/lab preparar
```

O último comando cria `.estado/oficina` com acesso restrito. Em um contêiner isolado, `ops/gerar` cria credenciais descartáveis e um certificado privado que investigaremos no próximo capítulo. Também testa se uma identidade incorreta é recusada. A primeira construção pode baixar imagens. A pasta já existente impede a mistura de duas experiências. Se o comando parar no meio, guarde o erro e use outro nome.

O anexo traz `m` pronto. Para construir sua versão com calma, em A crie `mkdir caderno` e salve em `caderno/m` o seguinte arquivo inicial.

```bash
#!/usr/bin/env bash
set -euo pipefail
cd "$(dirname "$0")/.."
acao=${1:-help}
if (( $# )); then shift; fi
case "$acao" in
  help) echo 'lab preparar' ;;
  lab) exec bash ops/lab "$@" ;;
  *) exit 2 ;;
esac
```

Em A execute `chmod +x caderno/m` e `./caderno/m help`. O script volta à raiz, consome o verbo com `shift` e preserva os argumentos restantes em `"$@"`. `exec` transfere o controle e mantém o código de saída. `./m lab preparar` e `./caderno/m lab preparar` fariam o que já fizemos. Não os execute outra vez no mesmo nome. Acrescente os próximos verbos depois de praticar cada chamada. O `README.md` inclui acesso livre ao SDK, ao npm e ao shell.

## Monte primeiro uma máquina

Só para o percurso virtual, em um host Ubuntu 24.04 dedicado ao estudo, instale os pacotes se faltarem. Em outra distribuição consulte a documentação do fornecedor. As instruções daqui em diante para o host são para o leitor executar conscientemente. Instalar o gerenciador pode disponibilizar uma rede padrão. Não mude a rede da casa, do trabalho ou da VPN.

```bash
# H, Ubuntu, instalação opcional
sudo apt update
sudo apt install qemu-kvm libvirt-daemon-system libvirt-clients libxml2-utils virt-manager virtinst
sudo virt-host-validate qemu
virsh -c qemu:///system list --all
```

Confira permissões de libvirt e KVM pelas regras locais. Se precisar entrar nos grupos autorizados, faça nova sessão. `qemu:///system` escolhe o serviço do sistema. Use a mesma conexão gráfica. Antes de criar a primeira placa leia a seção de rede isolada do capítulo 2.

No virt-manager escolha mídia local, ISO oficial conferida do Ubuntu Server 24.04 LTS, recursos do perfil e disco novo. Identifique a VM como `travessa-app01`. Use somente um disco virtual próprio. Instale a edição de servidor, crie `oficina` com sudo e habilite OpenSSH. Registre a senha somente no gerenciador pessoal. Remova a mídia de instalação e confirme que o disco inicializa sem ela. Faça o mesmo para cada nome do inventário. É mais lento que clonar e evita identidades copiadas na primeira experiência.

Uma imagem de nuvem já contém o sistema. **cloud-init** aplica dados de instância na primeira inicialização. `vm/cloud-init.example` ilustra o usuário e o lugar da chave pública. Nunca use o marcador literalmente. Em uma fonte NoCloud, forneça também `meta-data` com `instance-id` diferente para cada máquina e a rede privada correspondente. O sudo sem senha do exemplo é próprio de uma VM descartável com autenticação exclusivamente por chave.

Para clonar, use uma base que ainda não recebeu segredos nem dados do banco. Em uma **matriz descartável** com cloud-init configurado para gerar novas identidades, prepare o último desligamento pelo console.

```bash
# V, somente a matriz antes de clonar, usuário oficina em sua pasta pessoal
sudo cloud-init clean --logs --machine-id
sudo poweroff
```

Crie clones com discos independentes, UUID e MAC novos. Conecte um por vez. A limpeza do cloud-init não é garantia de remoção de todas as chaves. Antes de permitir tráfego, confira nome, IP, MAC, identidade do sistema e impressão digital SSH em cada convidado. Se duas chaves coincidirem, mantenha o clone isolado e recrie a partir de uma base limpa que gere chaves por instância.

```bash
# V, em cada console, usuário oficina na pasta pessoal
hostnamectl
cat /etc/machine-id
ip -br link
ip -br address
ssh-keygen -lf /etc/ssh/ssh_host_ed25519_key.pub
```

Um snapshot marca um estado ao qual podemos voltar. Faça o primeiro com a VM desligada, antes dos dados. Reverter só um nó distribuído pode reintroduzir uma identidade antiga ou um primário que perdeu o direito de gravar. Para recomeçar depois da replicação, prefira reconstruir o grupo com o inventário e a cópia correta.

## Encerrar e retirar

```bash
# H, apenas para a VM de estudo indicada
virsh -c qemu:///system domblklist travessa-app01 --details
virsh -c qemu:///system shutdown travessa-app01
virsh -c qemu:///system domstate travessa-app01
```

`shutdown` solicita desligamento. Espere a confirmação. Para remover, confira UUID, disco e dependências de clones. Pelo virt-manager exclua somente a definição selecionada e o volume exclusivo que reconheceu. Preserve bases compartilhadas e snapshots necessários. Para recriar, volte à mídia e aos parâmetros registrados. Na bancada, em A, `bash ops/lab parar` corresponde a `./m lab parar`. Ele remove os serviços e volumes **do projeto escolhido**, inclusive o banco. A pasta de estado e as imagens permanecem. Use só no término. Confirme o fim dos processos antes de excluir no gerenciador de arquivos a subpasta do LAB que reconheceu em `.estado`. O `README.md` detalha como conferir os nomes antes do descarte. Não execute limpezas globais.

## Versões e fontes

Referência Ubuntu Server 24.04, QEMU 8.2.2 e libvirt 10.0.0. A revisão confirmou KVM em uma VM pausada de 128 MiB sem disco ou rede e conferiu um overlay QCOW2 separado. Não foi instalada uma frota de convidados. Consulta em 18/12/2026. [KVM no Linux](https://docs.kernel.org/virt/kvm/index.html) · [QEMU](https://www.qemu.org/docs/master/system/introduction.html) · [virt-manager](https://ubuntu.com/os/docs/latest/how-to/virtualization/vm-tooling/virtual-machine-manager/) · [cloud-init](https://cloudinit.readthedocs.io/en/latest/reference/cli.html) · [planos Hostinger](https://www.hostinger.com/br/servidor-vps) · [libvirt no Ubuntu](https://documentation.ubuntu.com/server/how-to/virtualisation/libvirt/) · [virsh](https://libvirt.org/manpages/virsh.html).

## Sua vez

Escolha um perfil, calcule a memória que ficaria disponível e enumere o que some se você desligar app02. Escreva uma segunda resposta para o perfil compacto.

### Depois da tentativa

No padrão, app01 ainda tem um caminho até o banco. No compacto, desligar app02 remove também o banco. Aceite seu inventário quando cada máquina tiver uma identidade verificável, caminho de remoção e uma previsão de impacto. Sem KVM, registre a limitação e prossiga pela bancada.

[Baixar todos os arquivos do Travessa](arquivos/travessa.tar.gz) · [Voltar ao sumário](Sum%C3%A1rio.md)
