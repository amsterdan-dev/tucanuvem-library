# Transações, ACID e concorrência com PostgreSQL e C#

- **Autora:** Tucanuvem
- **Edição:** 1ª edição, 18 de dezembro de 2026
- **Idioma:** Português do Brasil

> **Como esta edição foi feita.** Tucanuvem é a assinatura editorial. Usamos inteligência artificial na escrita e na revisão do texto, nos exemplos de código e na criação da capa. Os exercícios do projeto foram testados em Docker.
>
> Esta é uma publicação independente, sem vínculo, autorização, patrocínio ou aprovação da Microsoft ou dos demais titulares das marcas citadas.
>
> **Licenças.** Texto original de Amsterdan Vasconcelos, publicado pela Tucanuvem sob [CC BY-NC-ND 4.0](https://creativecommons.org/licenses/by-nc-nd/4.0/deed.pt-br). Código próprio dos exemplos e do projeto sob [licença MIT](https://tucanuvem.up.railway.app/codigo-mit.txt). Capas e ilustrações próprias têm direitos reservados. Materiais de terceiros seguem seus próprios termos. Veja [como compartilhar](https://tucanuvem.up.railway.app/termos).

A feira de livros abre com Lia e Rui no portão. Cada um pede para sair em um balcão diferente. Os dois atendentes consultam a escala e autorizam a saída. Quando a coordenadora chega, encontra dois recibos e ninguém para receber o público. Como cada atendente pôde acreditar que alguém ficaria?

Em **Escala**, vamos refazer o turno. Primeiro vamos conferir o que cada atendente viu e de quem é cada recibo. Depois vamos decidir o que deve acontecer quando os pedidos chegam juntos. No último plantão, dois programas em C# vão disputar a decisão usando o mesmo banco PostgreSQL.

## Antes de abrir o portão

Use um editor, Bash e Docker com Compose v2 ou posterior em modo de contêineres Linux. O SDK do .NET, o Npgsql, o PostgreSQL e o cliente SQL ficam nos contêineres. O primeiro uso requer rede para baixar imagens e pacotes. Comece sabendo ler um método C# com `async` e uma consulta simples com `WHERE`. Se esses trechos forem novos, o projeto Circula ajuda com a linguagem.

Crie um diretório vazio e siga as aulas em ordem. Salve em UTF-8 com finais de linha LF. Cada bloco **Arquivo** dá um arquivo inteiro. Ao ler **Em …, substitua**, procure o trecho exato uma única vez e troque pelo bloco **Por**. Execute os blocos de terminal separadamente. Primeiro conheça o comando completo, depois acrescente o atalho. “Máquina A” indica o Bash no computador e “dev” indica o terminal dentro do contêiner. Comandos com falhas planejadas pressupõem um terminal interativo sem encerramento automático em caso de erro. Confira o código de saída antes de digitar outro comando.

Use somente o banco descartável do exercício. Os cenários repõem os dados dos seus turnos. Rode um cenário por vez, mesmo quando ele abrir duas ou três conexões. Mantenha a chave local fora do controle de versão.

A cada aula concluída, guarde em outra pasta o código, os scripts SQL e a configuração do projeto sem o `.env`. Se precisar recuperar um trecho, compare as duas versões e repita o cenário desde a preparação dos turnos. Voltar os arquivos não desfaz transações já confirmadas.

## Primeira parte · A decisão de liberar o portão

1. [Quem abre o portão da feira?](01%20-%20Quem%20abre%20o%20port%C3%A3o%20da%20feira.md)
2. [Uma linha por pessoa e turno](02%20-%20Uma%20linha%20por%20pessoa%20e%20turno.md)
3. [A saída que ficou pela metade](03%20-%20A%20sa%C3%ADda%20que%20ficou%20pela%20metade.md)
4. [O que outra conexão pode ver?](04%20-%20O%20que%20outra%20conex%C3%A3o%20pode%20ver.md)
5. [Duas saídas, nenhum plantonista](05%20-%20Duas%20sa%C3%ADdas%2C%20nenhum%20plantonista.md)
6. [A segunda tentativa muda a decisão](06%20-%20A%20segunda%20tentativa%20muda%20a%20decis%C3%A3o.md)

## Segunda parte · Quem pode mudar a escala

A planilha aceita uma inscrição tardia, um relatório mostra dois instantes e dois atendentes editam a mesma ficha. Antes de escolher entre versão, trava e repetição, descubra onde está a regra que precisa sobreviver à disputa.

7. [O turno que já fechou](07%20-%20O%20turno%20que%20j%C3%A1%20fechou.md)
8. [O relatório que discorda de si mesmo](08%20-%20O%20relat%C3%B3rio%20que%20discorda%20de%20si%20mesmo.md)
9. [Uma versão para cada edição](09%20-%20Uma%20vers%C3%A3o%20para%20cada%20edi%C3%A7%C3%A3o.md)
10. [A fila começa na linha certa](10%20-%20A%20fila%20come%C3%A7a%20na%20linha%20certa.md)
11. [Dois turnos e um impasse](11%20-%20Dois%20turnos%20e%20um%20impasse.md)

## Terceira parte · O que ainda pode ser desfeito

Uma lista com erros, uma resposta perdida e um reinício exigem estratégias diferentes. No fim, use o próprio banco para verificar o que os dois balcões prometem pela rede.

12. [Até onde desfazer uma importação](12%20-%20At%C3%A9%20onde%20desfazer%20uma%20importa%C3%A7%C3%A3o.md)
13. [O recibo que ninguém recebeu](13%20-%20O%20recibo%20que%20ningu%C3%A9m%20recebeu.md)
14. [O que sobrevive ao reinício](14%20-%20O%20que%20sobrevive%20ao%20rein%C3%ADcio.md)
15. [Dois balcões e uma última saída](15%20-%20Dois%20balc%C3%B5es%20e%20uma%20%C3%BAltima%20sa%C3%ADda.md)

## Como retomar a bancada

Na pasta do seu projeto, preserve a chave e o nome do projeto Compose. Depois de aprender os comandos do primeiro capítulo, use `./m up` para retomar o banco e `./m help` para rever os atalhos disponíveis. `./m down` encerra os serviços e conserva o volume.

Em uma cópia com código adiantado e **banco vazio**, execute `./m inscricao nova` a partir do capítulo 2 para instalar as tabelas. A partir do capítulo 7, rode também `./m turno aberto` para cadastrar os turnos. Esses comandos repõem seus cenários. Os capítulos 9 e 13 instalam os objetos adicionais ao executar suas demonstrações. Se estiver acompanhando em ordem, cada capítulo cuida da sua preparação.
