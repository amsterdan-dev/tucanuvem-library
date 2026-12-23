# C# para Backends

- **Autora:** Tucanuvem
- **Edição:** 1ª edição, 14 de dezembro de 2026
- **Idioma:** Português do Brasil

> **Como esta edição foi feita.** Tucanuvem é a assinatura editorial. Usamos inteligência artificial na escrita e na revisão do texto, nos exemplos de código e na criação da capa. Os exercícios do projeto foram testados em Docker.
>
> Esta é uma publicação independente, sem vínculo, autorização, patrocínio ou aprovação da Microsoft ou dos demais titulares das marcas citadas.
>
> **Licenças.** Texto original de Amsterdan Vasconcelos, publicado pela Tucanuvem sob [CC BY-NC-ND 4.0](https://creativecommons.org/licenses/by-nc-nd/4.0/deed.pt-br). Código próprio dos exemplos e do projeto sob [licença MIT](https://tucanuvem.up.railway.app/codigo-mit.txt). Capas e ilustrações próprias têm direitos reservados. Materiais de terceiros seguem seus próprios termos. Veja [como compartilhar](https://tucanuvem.up.railway.app/termos).

Vamos construir o **Circula**, o programa de empréstimos de uma biblioteca de bairro. A biblioteca tem duas cópias de um romance. Na segunda-feira, uma leitora leva uma delas para casa. O que a bibliotecária precisa anotar para emprestar a outra sem prometer o mesmo exemplar a duas pessoas?

Primeiro vamos escrever um programa que acompanha quantas cópias ainda estão na estante. Logo a bibliotecária vai querer saber **qual** delas saiu. Cada nova pergunta vai nos dar um motivo para aprender um recurso de C#. No fim, dois balcões poderão disputar a última cópia e você terá como conferir a resposta de cada um.

Você precisa de **um editor de texto, um terminal e Docker com Compose**. O primeiro capítulo prepara uma bancada de desenvolvimento com C# 14 e .NET 10 LTS. Você edita os arquivos no computador e executa o código dentro do container. O PostgreSQL 18 entra na terceira parte. Git é opcional para guardar versões. O livro foi escrito em português, com termos técnicos preservados em inglês quando ajudam a reconhecer ferramentas, APIs e documentação.

Ao construir o atendimento dos dois balcões, você vai separar duas tarefas. Uma é encontrar o exemplar na biblioteca. A outra é decidir se ele pode sair. Quando mudarmos o lugar em que o Circula guarda os dados, você poderá conferir quais regras continuaram funcionando sem alterações.

## Como estudar com o Circula

Comece numa pasta vazia. Cada bloco de terminal indica onde rodar. **Máquina** é o terminal que controla o Docker. **dev** é o Bash aberto com `docker compose exec dev bash`. As sessões A e B compartilham arquivos e rede. Cada uma tem suas próprias variáveis.

A primeira vez que uma operação aparece, leia o comando completo e identifique o que ele muda. Ao longo dos capítulos, você vai construir um script chamado `m` para as tarefas que se repetem. Na máquina, `./m help` mostra os atalhos da etapa. Você sempre pode seguir com os comandos completos. O capítulo 1 mostra como levar qualquer exemplo da CLI do .NET para o container.

Comece pelo capítulo 1. Os exemplos marcados **Arquivo** substituem o arquivo inteiro. Os experimentos temporários indicam o que alterar e quando restaurar. No fim de cada etapa, tente explicar o resultado antes de ler a explicação. Se travar, consulte o guia de diagnóstico do capítulo 18.

Volte à mesma pergunta em três momentos. Quem decide qual leitor leva o último exemplar? No capítulo 3, acompanhe o saldo no terminal. No 9B, procure o trecho protegido pelo `lock`. Nos capítulos 13 e 15, compare a espera no banco com as respostas de dois servidores. O desafio final troca a ordem de chegada das mensagens e pede que você proteja o empréstimo seguinte.

## Sumário

### Parte I · Fundamentos de C#

- **1.** [Do editor ao primeiro executável](01%20-%20Ferramentas%20e%20primeiro%20programa.md)
- **2A.** [Tipos numéricos e conversões](02%20-%20Valores%20e%20decisoes.md)
- **2B.** [Texto, booleanos e decisões](02b%20-%20Texto%20e%20decisoes.md)
- **3.** [Métodos, repetição e rastreamento](03%20-%20Metodos%20e%20repeticao.md)
- **4.** [Exemplares e empréstimos](04%20-%20Exemplares%20e%20emprestimos.md)
- **5.** [Coleções, generics e LINQ](05%20-%20Colecoes%20e%20LINQ.md)
- **6.** [Arquivos, exceções e async](06%20-%20Arquivos%20e%20async.md)

### Parte II · Testes, HTTP e arquitetura

- **7.** [Testes que descrevem a regra](07%20-%20Testes%20de%20dominio.md)
- **8.** [A primeira API com ASP.NET Core](08%20-%20Primeira%20API.md)
- **9A.** [Da requisição ao cadastro](09%20-%20Contrato%20HTTP%20e%20modulos.md)
- **9B.** [Empréstimos, concorrência em memória e contrato HTTP](09b%20-%20Emprestimos%20e%20contrato%20HTTP.md)

### Parte III · Persistência e concorrência

10. [PostgreSQL e as garantias do SQL](10%20-%20PostgreSQL%20e%20SQL.md)
11. [EF Core, migrations e o adaptador PostgreSQL](11%20-%20EF%20Core%20e%20migrations.md)
12. [Consultas, paginação e rastreamento](12%20-%20Consultas%20e%20paginacao.md)
13. [Transações, concorrência e repetição](13%20-%20Transacoes%20e%20concorrencia.md)

### Parte IV · Segurança, integração e operação

14. [Autenticação, autorização e OpenAPI](14%20-%20Autenticacao%20e%20OpenAPI.md)
15. [Integração de ponta a ponta](15%20-%20Integracao%20de%20ponta%20a%20ponta.md)
16. [Saúde, publicação e operação](16%20-%20Publicacao%20e%20operacao.md)

### Apêndices

17. [A linguagem por trás do backend](17%20-%20CSharp%20por%20tras%20do%20backend.md)
18. [Guia de estudo e referências](18%20-%20Guia%20de%20estudo%20e%20referencias.md)
