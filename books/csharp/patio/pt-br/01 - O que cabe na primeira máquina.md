# 1. O que cabe na primeira máquina

A oficina vai queimar um lote amanhã. Precisa da lista de tarefas no celular e de um catálogo que duas pessoas possam atualizar. Se o computador da bancada for desligado à noite, os dois endereços precisam continuar respondendo. Antes de comparar planos, anote quem pode ficar sem acesso, por quanto tempo e quem tem autorização para recuperar as peças cadastradas.

## O primeiro arquivo da oficina

Escolha a [montagem a partir de uma pasta vazia](Montagem%20A%20-%20Uma%20oficina%20com%20duas%20chaves.md) ou use o pacote. Os dois caminhos levam à mesma pasta. Se montou à mão, pule a extração e continue com o inventário.

Extraia o [pacote de exemplos](arquivos/patio.tar.gz) em um diretório novo. Abra `patio/` no seu editor. Passe suas respostas para uma cópia de `infra/inventario.md` e guarde-a fora do repositório. Vamos guardar uma ferramenta pequena de viagem junto da folha de inventário. O pacote já contém `m` pronto na raiz para seguir as aulas. Construa sua versão em `caderno/m`. Assim é possível comparar uma decisão de cada vez sem perder o caminho de volta.

```bash
# A, usuário comum na pasta patio
docker version
docker compose version
mkdir caderno
cd caderno
```

O primeiro comando precisa alcançar o cliente e o serviço Docker. Se só o cliente responder, confira o contexto com `docker context show` e se o daemon do ambiente de desenvolvimento foi iniciado. O segundo confirma o plugin de orquestração. Escreva em `caderno/m` este primeiro despacho de comandos.

```bash
#!/usr/bin/env bash
set -euo pipefail
cd "$(dirname "$0")/.."
acao=${1:-help}
if (( $# )); then shift; fi
case "$acao" in
  help) echo 'versoes' ;;
  versoes) docker version && docker compose version ;;
  *) exit 2 ;;
esac
```

```bash
# A, agora dentro de patio/caderno
chmod +x m
./m help
./m versoes
cd ..
```

`chmod` torna o arquivo executável. `cd` no script volta à raiz mesmo quando o invocamos de outro lugar. `shift` consome a primeira palavra. O restante fica disponível para o programa chamado. Um verbo desconhecido devolve 2 para interromper uma automação. Em cada nova aula, acrescente o verbo ao `help` e ao `case` depois de entender a chamada completa. Nos comandos a seguir `./m` indica a referência na raiz. Para testar sua implementação, use `./caderno/m` no lugar dela. Escolha apenas uma forma para qualquer operação que mude dados.

## O computador que você vai alugar

VPS vem de *virtual private server*, servidor virtual privado. Há um computador físico num centro de dados. Um hipervisor divide seus recursos. KVM é a tecnologia de virtualização do Linux usada aqui. Sua máquina virtual, ou VM, inicializa seu próprio kernel, a parte do sistema que administra processos, memória e dispositivos. Você recebe controle administrativo dentro dela. Dois contêineres Docker na VM compartilham esse kernel. Uma falha na atualização dele pode tirar os dois produtos do ar.

![A provedora divide o equipamento entre máquinas virtuais. Na do Pátio, o Docker reúne os dois aplicativos, o PostgreSQL e o Caddy.](imagens/desenho-01.png)

Leia de baixo para cima. O processo que entrega a página pode ser substituído sozinho. A máquina da qual dependem as quatro caixas inferiores continua sendo uma só. Separar os bancos reduz o dano de um erro de permissão. Perder o disco continua atingindo os dois. É daí que vem a exigência de uma cópia fora da VPS.

Na consulta desta edição, a ficha brasileira da Hostinger para KVM 2 corresponde ao cenário de **2 vCPUs, 8 GB de RAM e 100 GB de NVMe**. Confira a proposta no seu país antes de pagar. Guarde as condições de uso de CPU, transferência e renovação da oferta que viu. Se a ficha mudar, mantenha estes três números como restrições do exercício e registre os valores reais em outra coluna.

| Recurso | O que se compra | O que ainda precisamos descobrir |
| --- | --- | --- |
| vCPU | Processador virtual que o sistema pode escalonar | Tempo efetivo de CPU durante concorrência e limites do plano |
| RAM | Memória de trabalho de processos e do sistema | Quanto sobra no pico de renderizações e cópias |
| NVMe | Armazenamento persistente em dispositivo rápido | Espaço disponível após partições, sistema, logs e imagens |
| Região | Localidade do centro de dados | Tempo da ida e volta desde as redes dos usuários |

Dois trabalhos que consomem um segundo inteiro de CPU cada podem ocupar as duas vCPUs durante aquele segundo. Uma consulta que gasta um segundo esperando uma trava tem o mesmo tempo de relógio e custa muito menos CPU. Comprar mais processadores para o segundo caso pode manter exatamente a mesma fila. Vamos provocar essa espera no capítulo 5.

Um GB anunciado em base decimal equivale a um bilhão de bytes. Um GiB vale 1.073.741.824 bytes. Cem GB seriam cerca de 93,1 GiB antes de reservar espaço para o sistema. Não trate a diferença de unidade como arquivo perdido.

## A primeira decisão pode ser não alugar um servidor

Imagine que a oficina só quer mostrar seis fotos e um telefone. As fotos mudam no início de cada mês. Uma publicação de arquivos estáticos pode resolver. A cada visita, alguém entrega um arquivo pronto. A oficina não precisa manter um servidor de banco atualizado para exibir uma página que ninguém altera pelo navegador.

Agora Bia, que cuida das encomendas, registra uma jarra pelo celular enquanto outra pessoa atualiza a lista de tarefas. Alguém precisa validar o pedido e guardar a mudança. Ainda podemos contratar uma plataforma que executa a aplicação e um banco administrado. Isso transfere parte do trabalho de atualizar a infraestrutura e recuperar o banco. Em troca, precisamos estudar limites de conexão, cobrança, formas de exportar os dados e quais serviços a plataforma realmente recupera.

Por que escolher a VPS? Queremos controlar a versão do sistema, observar uma consulta que prende as demais e conseguir reconstruir a oficina em um servidor vazio. Aceitamos cuidar do que antes ficava por conta da plataforma. Se ninguém puder atender quando uma correção exigir reinício, compare o preço de um serviço gerenciado com o custo de uma manhã perdida. A diferença de mensalidade pode ser a menor parcela.

### Leia a proposta com uma carga na mão

A [oferta brasileira de Ubuntu na Hostinger](https://www.hostinger.com/br/vps/hospedagem-ubuntu) consultada em 20/12/2026 anuncia também 8 TB de transferência para o cenário KVM 2. Confirme condições e período no pedido. Um total transferível e uma velocidade de conexão respondem a perguntas diferentes. Tampouco há uma quantidade fixa de visitas por vCPU.

Suponha que uma abertura fria do catálogo transfira 2 MB, já contando as fotos, e a oficina receba 500 aberturas por dia. Em 30 dias são 2 × 500 × 30 = 30.000 MB, cerca de 30 GB decimais. Se cada abertura resultar em cinco transferências completas sem aproveitar o cache, a projeção vira 150 GB. Um evento que concentre 200 aberturas em dez segundos pede cerca de 40 MB por segundo nesse intervalo, perto de 320 megabits por segundo antes das despesas do protocolo. É possível caber no mês e atender mal ao evento. Meça os bytes realmente transferidos na aba Rede do navegador. O exemplo não mede a capacidade da Hostinger.

Imagine ainda que o evento consulte a mesma lista pública para todos. Antes de mudar de plano, experimente fotos menores e cache das imagens versionadas. Repita a medição com o cache vazio e depois com ele preenchido. A mesma economia seria perigosa se um intermediário guardasse uma página privada de Bia e a enviasse para outro visitante. A natureza do dado muda a solução.

### Ficha de compra do primeiro dia

| Antes de confirmar | Onde conferir | O que muda na decisão |
| --- | --- | --- |
| Quem são os primeiros leitores? | Região oferecida e uma medição a partir da rede deles | Uma página com várias idas ao servidor sente a distância várias vezes |
| O que já está instalado? | Imagem limpa, painel adicional ou modelo com serviços | Um painel pode ocupar as portas 80 e 443 e manter outro processo de atualização |
| Quanto sai da conta hoje? | Total final, duração e renovação no pedido | Multiplique o valor de renovação pelo prazo e acrescente domínio, cópia externa e alertas |
| Quem consegue desfazer um erro? | Acesso à conta, ao resgate e ao DNS | Não dependa de um e-mail que só existe no servidor que você está recuperando |
| O que pode desaparecer? | Período coberto pelas cópias, restauração e exclusões | Se a oficina não aceita perder uma semana, um ponto semanal sozinho não serve |

Guarde um registro da oferta com a data, sem dados de pagamento. Para comparar regiões, considere também onde os dados e as cópias podem ser armazenados segundo as obrigações do seu projeto. Se essas respostas ainda faltam, use dados fictícios.

## Dois painéis de controle com poderes diferentes

No hPanel, o painel da provedora, você administra a máquina de fora. Identifique o servidor pelo IP e nome, a região, o sistema, o acesso ao console, as opções de resgate, o firewall e os termos de backup. Ative o segundo fator da conta, proteja também o e-mail de recuperação e guarde os códigos de emergência fora do computador usado para acessar a VPS. Quem consegue substituir o disco pela interface de administração pode contornar todo o trabalho de proteção do SSH.

Na criação, escolha a imagem limpa de **Ubuntu Server 24.04 LTS**, sem painel de hospedagem. LTS indica suporte de longo prazo. Fixamos uma base conhecida para reproduzir os procedimentos, inclusive os nomes dos serviços. Se já existe uma máquina com arquivos, pare antes da opção de trocar o sistema. Uma reinstalação substitui o conteúdo do disco. Use uma VM nova para este percurso. Se o painel permitir a chave pública na criação, faça a geração do próximo capítulo primeiro.

No terminal do Ubuntu você controla o sistema convidado. A provedora opera hardware e virtualização, conforme o contrato. Na máquina autogerida, você responde por usuários, correções, portas, banco, validade das cópias e capacidade de voltar a servir. Quem registra o domínio e quem hospeda o DNS podem ser empresas diferentes. Identifique ambas. Uma conta vencida pode interromper o acesso mesmo com a VPS saudável.

O IP é o endereço para onde vão os pacotes. O domínio é um nome administrado por alguém. O DNS é o sistema que, entre outras coisas, traduz nomes em endereços. Usaremos `tarefas.example.org` e `catalogo.example.org` só no papel. Substitua por nomes que controla se decidir publicar. Para escolher a região, comece perto dos usuários e confira com medições da rede deles. A cidade do administrador pode ficar longe da maioria das pessoas que abrem a lista.

### Da tela do hPanel ao primeiro inventário

Os rótulos do [painel da VPS](https://www.hostinger.com/support/5726606-how-to-use-the-vps-dashboard-in-hostinger/) podem mudar. Na lista de servidores, abra o que corresponde ao seu pedido. Confira região, quantidade de recursos e sistema. No formulário de criação use um nome de máquina que você reconheça, por exemplo `patio-01`. O nome no painel ajuda a distinguir servidores. Escrevê-lo ali não cria o endereço que um cliente digitará no navegador.

Se a criação pedir chave SSH, use o conteúdo inteiro da linha de `patio_admin.pub` gerada no capítulo 2. Se também pedir senha de administrador, gere uma senha exclusiva e guarde-a em um gerenciador fora da VPS. Espere o término do provisionamento. Anote os endereços entregues, o usuário inicial e a porta de administração. Não reinstale o sistema ao primeiro atraso.

Com o [console web](https://www.hostinger.com/support/how-to-use-the-web-console-in-hostinger/) aberto no servidor correto, faça o inventário do bloco a seguir como administrador inicial, mesmo se não for criar a VM de estudo. Compare o resultado com a proposta. A saída do console, a presença do botão de resgate e a capacidade de recuperar o servidor são três evidências diferentes. A última vem de um ensaio controlado enquanto o disco ainda está vazio.

**Onde parar.** Se o painel mostra Ubuntu e o terminal mostra outra distribuição, confira a identidade da VPS. Se há um site em funcionamento ou dados que você não reconhece, interrompa a instalação. Não use uma opção de restauração ou reinstalação como método para descobrir em que máquina entrou.

## Ensaio sem uma fatura

Em um Linux com virtualização e libvirt já disponíveis, abra o gerenciador de máquinas virtuais, escolha mídia local e a ISO oficial do Ubuntu Server 24.04 LTS. Compare o SHA-256 da ISO com a soma autenticada publicada pela distribuição. Crie uma VM descartável com duas CPUs, memória que o host possa ceder e disco virtual próprio. Para reproduzir o orçamento, use 8 GB e 100 GB se couberem. Um disco de alocação dinâmica ainda pode encher o computador físico. Se reduzir recursos, registre isso.

Escolha a rede privada NAT já existente do hipervisor, sem encaminhar portas externas. NAT traduz o endereço de saída da VM. O host Linux costuma alcançar o IP privado pela ponte virtual. A internet não passa a ter uma rota de entrada para a VM. Se não houver uma rede de ensaio configurada ou permissão para usar o hipervisor, siga pela bancada Docker do capítulo 3. Ela não requer criar uma ponte no host para os serviços do ensaio.

Instale no disco **da VM**, crie `operador` com capacidade de usar sudo, habilite o servidor OpenSSH e guarde o acesso ao console virtual. Após reiniciar, remova a mídia de instalação. Faça o primeiro inventário pelo console, antes de confiar no endereço.

```bash
# VM, console do hipervisor, operador em /home/operador, sem sudo
cat /etc/os-release
hostnamectl
ip -br address
ip route
nproc
free -h
lsblk -o NAME,SIZE,TYPE,MOUNTPOINTS
df -h /
```

`-br` resume interfaces. Procure o endereço da interface que possui a rota padrão. `127.0.0.1` é a volta para a própria máquina. `lsblk` mostra dispositivos e partições. `df` pergunta quanto cabe no sistema de arquivos montado. Se o dispositivo tem o tamanho certo e a raiz é pequena, investigue particionamento e volumes lógicos antes de expandir ou formatar qualquer coisa.

Uma falha frequente é anotar o IP privado da VM e tentar usá-lo em um celular fora da rede. Compare a rota e o ponto de origem. Tente pelo host conectado à rede virtual e corrija o inventário. Se criou um registro de teste errado em uma zona sua, restaure o valor anterior e aguarde os caches. Não transforme um exercício de rede local em abertura de portas no roteador.

## O que vai custar dinheiro

O laboratório usa software gratuito e consome seus próprios recursos. A VPS tem contratação e renovação. Domínio próprio, espaço externo de cópia, tráfego excedente, armazenamento de imagens, minutos de automação e alerta por SMS podem cobrar separadamente. Registre moeda, impostos, prazo promocional, valor total antecipado e valor de renovação. Divida o total pelo número de meses cobertos e compare também o desembolso no dia da cobrança. Um destino externo sob seu controle pode substituir um serviço pago, desde que sobreviva à perda da VPS.

## Fontes e versões

Consulta em 18/12/2026. [Ficha do KVM 2](https://www.hostinger.com/br/servidor-vps), [limites da Hostinger](https://www.hostinger.com/br/support/6976044-parametros-e-limites-dos-planos-de-hospedagem-na-hostinger/), [troca de sistema](https://www.hostinger.com/support/4965922-how-to-change-the-operating-system-of-your-vps-at-hostinger/), [ciclo do Ubuntu](https://ubuntu.com/about/release-cycle), [instalação do Ubuntu Server](https://documentation.ubuntu.com/server/tutorial/basic-installation/) e [gerenciador de VMs](https://ubuntu.com/os/docs/latest/how-to/virtualization/vm-tooling/virtual-machine-manager/). O exercício usa a série 24.04 LTS. O painel e a instalação ficam para seu ambiente.

## Sua vez

Desenhe o caminho de recuperação se amanhã você perder simultaneamente o notebook e a VM. Preencha o inventário e marque cada campo como medido, informado pela provedora ou hipótese.

### Depois da tentativa

Você precisa localizar a conta de resgate, o endereço certo para cada rede, a pessoa com acesso ao DNS e um lugar independente para recuperar dados e chaves. Reprove o plano se a única cópia de uma informação necessária para recuperar a VPS estiver dentro dela.

[Baixar os exemplos do Pátio](arquivos/patio.tar.gz) · [Voltar ao sumário](Sum%C3%A1rio.md)
