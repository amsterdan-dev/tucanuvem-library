# Infraestrutura distribuída no meu Linux

- **Autora:** Tucanuvem
- **Edição:** 1ª edição, 18 de dezembro de 2026
- **Idioma:** Português do Brasil

> **Como esta edição foi feita.** Tucanuvem é a assinatura editorial. Usamos inteligência artificial na escrita e na revisão do texto, nos exemplos de código e na criação da capa. Os exercícios do projeto foram testados em Docker.
>
> Esta é uma publicação independente, sem vínculo, autorização, patrocínio ou aprovação da Microsoft ou dos demais titulares das marcas citadas.
>
> **Licenças.** Texto original de Amsterdan Vasconcelos, publicado pela Tucanuvem sob [CC BY-NC-ND 4.0](https://creativecommons.org/licenses/by-nc-nd/4.0/deed.pt-br). Código próprio dos exemplos e do projeto sob [licença MIT](https://tucanuvem.up.railway.app/codigo-mit.txt). Capas e ilustrações próprias têm direitos reservados. Materiais de terceiros seguem seus próprios termos. Veja [como compartilhar](https://tucanuvem.up.railway.app/termos).

Bia pediu que a oficina pintasse uma travessa. A tela ficou esperando. Antes de clicar outra vez, ela quer saber se a tarefa entrou na lista. Se o primeiro computador parar de responder, o segundo saberá o que aconteceu?

Em **Travessa**, vamos dar à oficina duas bancadas para atender o mesmo pedido. A cada interrupção, compare o que Bia viu com o que ficou guardado. O desafio final é voltar a trabalhar sem perder uma encomenda nem fazê-la em dobro. Vamos praticar no Linux com Docker. Há também um percurso em máquinas virtuais com KVM e QEMU.

[Baixar o Travessa completo, com aplicação, laboratório e inventário](arquivos/travessa.tar.gz)

A aplicação parte do módulo de tarefas do Pátio. Tudo de que você precisa está neste pacote. A mesma oficina usa duas bancadas para a **mesma lista**. Vamos replicar o programa sem dividir a regra de negócio em serviços. É útil conhecer HTTP, SQL e a leitura básica de C#. As operações de sistema começam no inventário.

## Se você acaba de alugar a primeira VPS

No Pátio a pergunta era “como publico dois sites sem entregar meu banco à internet?”. Aqui Bia vê **um** site que pode ser atendido por dois programas. A pergunta passa a ser “se um deles parar enquanto uma encomenda está a caminho, o que a outra cópia sabe?”. Se o objetivo de hoje é colocar a primeira máquina no ar, faça o caminho de acesso, HTTPS e restauração do Pátio. Continue este livro no seu Linux pessoal.

Não instale o laboratório sobre a VPS que atende pessoas. Ele usa identidades fictícias, cabeçalhos de diagnóstico, comandos que provocam falhas e um banco cujo conteúdo será descartado. Uma VPS alugada em tecnologia KVM e a capacidade de criar seus próprios convidados KVM dentro dela são coisas diferentes. Nenhum exercício depende de a provedora permitir essa segunda camada.

Escolha uma pergunta e acompanhe a evidência até o fim. Os capítulos 1 a 4 mostram como uma página pode abrir com a entrada da API indisponível. Os capítulos 5 a 7 seguem uma tentativa repetida durante a troca de versão. Os capítulos 8 a 10 mostram o que pode desaparecer mesmo depois de um sucesso. Nos capítulos 11 e 12 você terá de distinguir essas situações pelos sinais que restaram.

## Dois percursos

**Bancada Docker.** Linux x86-64, Bash, Zed ou outro editor e Docker Engine com Compose. Acompanhe a sequência 01–12 no mesmo diretório. As ferramentas de desenvolvimento ficam em contêineres. Não é preciso comprar domínio, VPS ou software. Reserve internet para baixar dependências e imagens. A execução usa o loopback compartilhado de um ambiente isolado. Falhas de processo, acesso, replicação e perda de gravação são reais. Não há desligamento de kernel independente, ponte, VRRP ou partição física nesse percurso.

**Máquinas virtuais.** Execute os passos marcados para convidados apenas em VMs descartáveis Ubuntu Server 24.04 LTS. A instalação do hipervisor exige administração do seu Linux. Um perfil de duas máquinas agrupa funções. Quatro separam balanceador, aplicações e banco. Acrescente uma quinta somente para o teste que a exige. O guia do projeto distingue provas executadas de procedimentos a medir no seu equipamento.

## Onde digitar

| Marca | Máquina, pasta e privilégio |
| --- | --- |
| A | Linux pessoal, usuário comum autorizado a usar Docker, na pasta `travessa/` extraída. O daemon local tem poder administrativo. |
| H | Terminal do Linux pessoal, na mesma pasta, usuário autorizado a administrar suas VMs no libvirt de sistema. Só `sudo` eleva privilégios. |
| V | Console ou SSH da VM explicitamente indicada, usuário `oficina`, pasta `/home/oficina/travessa`, sudo para administração. |
| R | Shell root aberto com `sudo -i` no convidado identificado, seguido de `cd /srv/travessa`. Encerre com `exit`. |
| SQL | psql na base `tarefas` do nó indicado, papel administrativo `postgres`, aberto pelo comando anterior. |

Cada bloco começa no local indicado. Em uma nova janela refaça variáveis e diretório. Comandos longos e abreviados com efeito de escrita são alternativas. Execute apenas uma delas. Uma falha esperada precisa ser a falha específica da prova. Confira o código de saída imediatamente com `echo "$?"`. Os desenhos Mermaid têm também uma leitura em prosa.

## Percurso

1. [Uma oficina que cabe no descarte](01%20-%20Uma%20oficina%20que%20cabe%20no%20descarte.md)
2. [De onde veio o pacote?](02%20-%20De%20onde%20veio%20o%20pacote%3F.md)
3. [O preço de abrir a lista](03%20-%20O%20pre%C3%A7o%20de%20abrir%20a%20lista.md)
4. [Duas bancadas, um endereço](04%20-%20Duas%20bancadas%2C%20um%20endere%C3%A7o.md)
5. [O crachá que só abre uma porta](05%20-%20O%20crach%C3%A1%20que%20s%C3%B3%20abre%20uma%20porta.md)
6. [A tarefa que chegou duas vezes](06%20-%20A%20tarefa%20que%20chegou%20duas%20vezes.md)
7. [Uma bancada de cada vez](07%20-%20Uma%20bancada%20de%20cada%20vez.md)
8. [A cópia que ficou para trás](08%20-%20A%20c%C3%B3pia%20que%20ficou%20para%20tr%C3%A1s.md)
9. [Quem tem o direito de escrever?](09%20-%20Quem%20tem%20o%20direito%20de%20escrever%3F.md)
10. [Quando a entrada desaparece](10%20-%20Quando%20a%20entrada%20desaparece.md)
11. [Quatro segundos entre a porta e o banco](11%20-%20Quatro%20segundos%20entre%20a%20porta%20e%20o%20banco.md)
12. [Plantão na Travessa](12%20-%20Plant%C3%A3o%20na%20Travessa.md)

Abra `README.md` no pacote para recuperar uma etapa e leia `registro.md` antes de medir. Use dados inventados. Nenhuma falha deste livro deve ser aplicada a uma rede pública, interface do host, serviço em uso ou banco existente.

## Montagem sem o pacote

Monte o diretório completo em ordem, com editor, Bash e Docker. A montagem reproduz os arquivos de estudo. Provisionar máquinas, ativar serviços externos e publicar uma aplicação são decisões separadas.

- [A · Um pedido em duas bancadas](Montagem%20A%20-%20Um%20pedido%20em%20duas%20bancadas.md)
- [B · A tela que chega ao navegador](Montagem%20B%20-%20A%20tela%20que%20chega%20ao%20navegador.md)
- [C · A estação recebe a primeira chamada](Montagem%20C%20-%20A%20esta%C3%A7%C3%A3o%20recebe%20a%20primeira%20chamada.md)
- [D · Quem ficou autorizado a gravar](Montagem%20D%20-%20Quem%20ficou%20autorizado%20a%20gravar.md)
- [E · A fronteira da máquina virtual](Montagem%20E%20-%20A%20fronteira%20da%20m%C3%A1quina%20virtual.md)
- [F · O que guardar de cada ensaio](Montagem%20F%20-%20O%20que%20guardar%20de%20cada%20ensaio.md)
- [G · O mapa e a folha de plantão](Montagem%20G%20-%20O%20mapa%20e%20a%20folha%20de%20plant%C3%A3o.md)
