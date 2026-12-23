# Minha primeira VPS em produção

- **Autora:** Tucanuvem
- **Edição:** 1ª edição, 18 de dezembro de 2026
- **Idioma:** Português do Brasil

> **Como esta edição foi feita.** Tucanuvem é a assinatura editorial. Usamos inteligência artificial na escrita e na revisão do texto, nos exemplos de código e na criação da capa. Os exercícios do projeto foram testados em Docker.
>
> Esta é uma publicação independente, sem vínculo, autorização, patrocínio ou aprovação da Microsoft ou dos demais titulares das marcas citadas.
>
> **Licenças.** Texto original de Amsterdan Vasconcelos, publicado pela Tucanuvem sob [CC BY-NC-ND 4.0](https://creativecommons.org/licenses/by-nc-nd/4.0/deed.pt-br). Código próprio dos exemplos e do projeto sob [licença MIT](https://tucanuvem.up.railway.app/codigo-mit.txt). Capas e ilustrações próprias têm direitos reservados. Materiais de terceiros seguem seus próprios termos. Veja [como compartilhar](https://tucanuvem.up.railway.app/termos).

Amanhã é dia de queimar um lote de cerâmica. A equipe precisa abrir no celular a lista de tarefas e os clientes querem consultar o catálogo. Quem vai manter os dois funcionando quando o computador da oficina for desligado?

No **Pátio**, os dois programas vão dividir uma máquina alugada. Primeiro vamos reproduzir a oficina no seu computador. Depois vamos publicar uma mudança na lista de tarefas, recuperar uma jarra e a foto dela depois de uma falha e medir o que ficou fora da cópia.

A máquina alugada é um servidor virtual privado, ou **VPS**. Vamos usar a Hostinger como exemplo e trabalhar com Linux, Docker, ASP.NET Core, Node.js e PostgreSQL.

[Baixar o Pátio completo, com código, configurações e roteiros de ensaio](arquivos/patio.tar.gz)

## Se a máquina chega hoje

Dá para terminar o primeiro dia com uma boa conquista mesmo que nenhum site esteja no ar. Você consegue entrar sem depender de uma senha enviada pela internet, sabe como recuperar o acesso se o computador quebrar e consegue explicar o que está visível de fora.

1. **Antes de concluir a criação**, leia o [inventário da máquina](01%20-%20O%20que%20cabe%20na%20primeira%20m%C3%A1quina.md) e faça a primeira parte de [A sessão que fica aberta](02%20-%20A%20sess%C3%A3o%20que%20fica%20aberta.md) no seu computador. É ali que você prepara a chave pública que o painel poderá pedir.
2. **Com a máquina vazia**, complete o capítulo 2. Reserve tempo para testar o resgate e uma segunda entrada. Se precisar sair antes, deixe os serviços da oficina desligados e guarde a anotação do último teste.
3. **Antes de colocar um endereço na internet**, compare as portas do [capítulo 3](03%20-%20A%20planta%20do%20P%C3%A1tio.md) e acompanhe a mesma requisição por [Caddy e NGINX](04%20-%20Do%20navegador%20ao%20Node%20e%20%C3%A0%20API.md). A experiência cabe no computador de casa. O servidor só começa a atender os dois sites no capítulo 6.
4. **Antes de confiar um trabalho à máquina**, ensaie a restauração do capítulo 7 e a perda do capítulo 10. O guia de operações do capítulo 11 reúne os critérios para prosseguir ou adiar.

Vamos praticar a administração de um serviço com dados inventados. A oficina tem uma conta de demonstração compartilhada. Se o objetivo for abrir inscrições, guardar dados pessoais ou aceitar pagamentos, ainda será preciso projetar o acesso de cada pessoa e revisar a segurança da aplicação. Até lá, deixe a demonstração restrita a quem participa do ensaio.

## Escolha seu ambiente

**Sem comprar nada.** Faça o inventário, pratique o acesso em uma máquina virtual e use a bancada Docker para observar as aplicações. É possível fazer a parte de software só com editor, Bash e Docker local para Linux. A primeira construção requer internet para imagens e pacotes. A bancada local não publica portas no computador, não instala agentes no host e não precisa de uma conta na Hostinger. A prática de administração do sistema exige uma VM ou servidor isolado.

**Com uma VPS própria.** Os trechos marcados como servidor são instruções para quando você possuir a máquina e o domínio. Leia o capítulo inteiro e confirme acesso de recuperação antes de alterar a configuração. Dados, nomes e cenários do livro são fictícios. Não transfira dados reais para o ensaio.

## Como ler os terminais

| Cabeçalho | Máquina, identidade e pasta |
| --- | --- |
| A | Linux pessoal, usuário comum com Bash e acesso ao Docker, na pasta `patio/` montada ou extraída. O acesso ao Docker tem poder administrativo. |
| B | Ubuntu da VM ou VPS, sessão de `operador` com sudo, em `/home/operador`. Cada comando privilegiado usa `sudo`. |
| R | Shell de administração da VM ou VPS. Após `sudo -i` e `cd /srv/patio`, usuário root. Saia com `exit`. |
| C | Outro computador autorizado, usuário comum, Bash no diretório pessoal. Deve estar fora da rede do servidor para testar acesso externo. |
| SQL | Cliente psql no contêiner de banco, iniciado pelo comando anterior. A conexão e a base estão indicadas no texto. |

Os comandos usam o cabeçalho como ponto de partida. Variáveis de uma sessão precisam ser definidas novamente se mudar de terminal. Cada atalho substitui o comando longo correspondente. Em gravações, escolha uma das formas. Quando um teste deve falhar, execute uma linha de cada vez e confira `echo "$?"` logo depois. Os diagramas Mermaid têm uma explicação em texto e permanecem legíveis como código quando o leitor não os renderiza.

## Percurso

1. [O que cabe na primeira máquina](01%20-%20O%20que%20cabe%20na%20primeira%20m%C3%A1quina.md) · VPS, inventário, região, hPanel e alternativa local.
2. [A sessão que fica aberta](02%20-%20A%20sess%C3%A3o%20que%20fica%20aberta.md) · Chaves, resgate, atualização e fronteiras de rede.
3. [A planta do Pátio](03%20-%20A%20planta%20do%20P%C3%A1tio.md) · Instalação, persistência, redes e limites.
4. [Do navegador ao Node e à API](04%20-%20Do%20navegador%20ao%20Node%20e%20%C3%A0%20API.md) · DNS, TLS, Caddy e renderização no servidor.
5. [Dois bancos e quatro papéis](05%20-%20Dois%20bancos%20e%20quatro%20pap%C3%A9is.md) · Privilégios, concorrência, índices e migrações.
6. [Publicar só a lista de tarefas](06%20-%20Publicar%20s%C3%B3%20a%20lista%20de%20tarefas.md) · Entrega manual, GHCR, automação e recuo.
7. [O dia em que o disco sumiu](07%20-%20O%20dia%20em%20que%20o%20disco%20sumiu.md) · Cópia externa criptografada e restauração em uma base vazia.
8. [Um site lento e quatro suspeitos](08%20-%20Um%20site%20lento%20e%20quatro%20suspeitos.md) · Da observação no terminal ao painel e aos alertas.
9. [O oitavo gigabyte](09%20-%20O%20oitavo%20gigabyte.md) · Memória, disco, retenção e custo mensal.
10. [Plantão de sábado](10%20-%20Plant%C3%A3o%20de%20s%C3%A1bado.md) · Falha parcial e reconstrução do zero.
11. [Guia de operações](11%20-%20Guia%20de%20opera%C3%A7%C3%B5es.md) · Procedimentos e verificação de uma entrega.

O anexo é a mesma referência para todos os capítulos. Cada aula indica o que abrir e quando ativar cada parte. `README.md` traz a matriz de provas, as versões, as limitações e as instruções de recuperação. `infra/inventario.md` é sua folha de trabalho.

## Montagem sem o pacote

Monte o diretório completo em ordem, com editor, Bash e Docker. A montagem reproduz os arquivos de estudo. Provisionar máquinas, ativar serviços externos e publicar uma aplicação são decisões separadas.

- [A · Uma oficina com duas chaves](Montagem%20A%20-%20Uma%20oficina%20com%20duas%20chaves.md)
- [B · A tela que chega ao navegador](Montagem%20B%20-%20A%20tela%20que%20chega%20ao%20navegador.md)
- [C · Dois endereços e uma entrada](Montagem%20C%20-%20Dois%20endere%C3%A7os%20e%20uma%20entrada.md)
- [D · Como voltar depois de uma perda](Montagem%20D%20-%20Como%20voltar%20depois%20de%20uma%20perda.md)
- [E · A troca que preserva o catálogo](Montagem%20E%20-%20A%20troca%20que%20preserva%20o%20cat%C3%A1logo.md)
- [F · O que guardar de cada ensaio](Montagem%20F%20-%20O%20que%20guardar%20de%20cada%20ensaio.md)
- [G · O mapa e a folha de plantão](Montagem%20G%20-%20O%20mapa%20e%20a%20folha%20de%20plant%C3%A3o.md)
