# Publicação, CI/CD e infraestrutura de APIs .NET

- **Autora:** Tucanuvem
- **Edição:** 1ª edição, 18 de dezembro de 2026
- **Idioma:** Português do Brasil

> **Como esta edição foi feita.** Tucanuvem é a assinatura editorial. Usamos inteligência artificial na escrita e na revisão do texto, nos exemplos de código e na criação da capa. Os exercícios do projeto foram testados em Docker.
>
> Esta é uma publicação independente, sem vínculo, autorização, patrocínio ou aprovação da Microsoft ou dos demais titulares das marcas citadas.
>
> **Licenças.** Texto original de Amsterdan Vasconcelos, publicado pela Tucanuvem sob [CC BY-NC-ND 4.0](https://creativecommons.org/licenses/by-nc-nd/4.0/deed.pt-br). Código próprio dos exemplos e do projeto sob [licença MIT](https://tucanuvem.up.railway.app/codigo-mit.txt). Capas e ilustrações próprias têm direitos reservados. Materiais de terceiros seguem seus próprios termos. Veja [como compartilhar](https://tucanuvem.up.railway.app/termos).

A oficina de bicicletas vai trocar o programa de agendamento às seis da tarde. Às cinco e cinquenta e nove, Bia pede a última vaga de sábado. Caio pede a mesma vaga pelo celular. Como trocar o programa sem prometer o horário aos dois nem perder a reserva de quem recebeu a confirmação?

Em **Virada**, você vai cuidar dessa troca. Primeiro descubra qual versão atendeu cada pessoa. Depois coloque a versão nova para atender uma parte dos pedidos. Vamos comparar o que os clientes viram com a agenda da oficina e ensaiar o caminho de volta antes de decidir se a troca pode continuar.

## Antes de abrir a oficina

Use um editor de texto, Bash e Docker com Compose v2 e contêineres Linux. Reserve acesso à internet para baixar imagens e pacotes. O SDK .NET, o runtime ASP.NET Core, o cliente SQL e o PostgreSQL rodam em contêineres. Você pode acompanhar criando os arquivos apresentados nas aulas. Use uma pasta de trabalho própria, sem credenciais ou dados de clientes.

É útil já saber escrever uma pequena API em C#, ler consultas SQL e reconhecer códigos HTTP. Retomaremos a concorrência pelo efeito observado no banco. Comece no primeiro capítulo mesmo se já usou Docker. Altere primeiro os arquivos, execute os comandos completos e só então inclua os atalhos. Os exemplos de falha fazem parte do percurso.

**Arquivo** apresenta um arquivo inteiro. Para cada **Em …, substitua**, troque uma única ocorrência pelo bloco **Por**. Ao encerrar uma aula, guarde em outra pasta os arquivos de construção e o código testado, sem o `.env` nem as chaves da oficina. Mantenha as evidências de cada ensaio separadas. Ao retomar uma versão, confira qual imagem está em execução e quais mudanças o banco já recebeu.

No capítulo 6, vamos repetir os testes a cada integração de código. É uma parte do trabalho de integração contínua, ou CI. Nos capítulos seguintes, vamos manter uma versão pronta para ser instalada e verificar se conseguimos voltar atrás. É o que buscamos com a entrega contínua, ou CD. A decisão de abrir a nova versão para todos continua nas mãos da equipe.

## Da pasta vazia à decisão de entrega

1. [Qual versão está rodando?](01%20-%20Qual%20vers%C3%A3o%20est%C3%A1%20rodando.md) · Identidade da compilação, Linux e usuário efetivo.
2. [A porta certa no lugar errado](02%20-%20A%20porta%20certa%20no%20lugar%20errado.md) · Kestrel, loopback, DNS e comunicação entre serviços.
3. [Uma vaga para dois pedidos](03%20-%20Uma%20vaga%20para%20dois%20pedidos.md) · Prontidão, credenciais, conflitos e recibos persistidos.
4. [A compilação que mudou sozinha](04%20-%20A%20compila%C3%A7%C3%A3o%20que%20mudou%20sozinha.md) · Dependências travadas e auditoria do NuGet.
5. [A imagem que vai para a rua](05%20-%20A%20imagem%20que%20vai%20para%20a%20rua.md) · Estágios, cache, runtime e identidade da imagem.
6. [Quando a esteira deve parar?](06%20-%20Quando%20a%20esteira%20deve%20parar.md) · Integração local com teste HTTP, consulta SQL e limpeza.

## Da primeira conexão à troca de versão

7. [Quem contou de onde veio o pedido?](07%20-%20Quem%20contou%20de%20onde%20veio%20o%20pedido.md) · O limite de confiança entre cliente, proxy e Kestrel.
8. [O nome na porta da oficina](08%20-%20O%20nome%20na%20porta%20da%20oficina.md) · Autoridade local, nomes e certificados TLS.
9. [A etiqueta que mudou de lugar](09%20-%20A%20etiqueta%20que%20mudou%20de%20lugar.md) · Registro local, digest e recuperação da imagem.
10. [A segunda montagem](10%20-%20A%20segunda%20montagem.md) · Infraestrutura como código, planejamento e reaplicação.
11. [Duas versões na mesma agenda](11%20-%20Duas%20vers%C3%B5es%20na%20mesma%20agenda.md) · Migração compatível e repetição de uma reserva entre versões.
12. [A troca dos balcões](12%20-%20A%20troca%20dos%20balc%C3%B5es.md) · Blue-green, prontidão e recuo verificável.
13. [O erro que a média esconde](13%20-%20O%20erro%20que%20a%20m%C3%A9dia%20esconde.md) · Canário, grupos de controle e ativação de recursos.
14. [A bicicleta que ainda está no balcão](14%20-%20A%20bicicleta%20que%20ainda%20est%C3%A1%20no%20balc%C3%A3o.md) · Drenagem de pedidos, encerramento gracioso e resposta perdida.
15. [A virada das seis](15%20-%20A%20virada%20das%20seis.md) · Decisão automática sob carga e conferência de cada recibo no PostgreSQL.

## Como estudar

Execute os comandos em Bash, usando o mesmo nome de projeto em todos os terminais. O palco da segunda parte exige uma faixa privada livre e um mecanismo Docker local. Utilize somente dados fictícios. O registro de imagens é um serviço de laboratório limitado ao computador. Não são necessárias conta de nuvem, domínio público ou instalação local do .NET.

Ao encerrar cada capítulo, guarde a previsão, a saída observada e uma hipótese que o teste ainda não eliminou. No último plantão, compare suas decisões com os recibos da oficina.
