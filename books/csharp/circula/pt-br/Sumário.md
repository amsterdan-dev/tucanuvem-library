# C# para Backends

- **Edição:** 1ª edição, 14 de dezembro de 2026
- **Idioma:** Português do Brasil

Aprenda C# enquanto constrói o **Circula**, um sistema de empréstimos para uma biblioteca de bairro. A primeira etapa roda no terminal. Aos poucos, o mesmo projeto ganha uma API HTTP, banco relacional, autenticação e uma imagem de aplicação. Cada capítulo começa com um mapa, explica os mecanismos e termina com um resultado que você pode observar.

O ambiente usa **Zed**, **.NET CLI**, **C# 14** e **.NET 10 LTS**. O leitor escreve os arquivos e executa os comandos. Docker e PostgreSQL 18 entram na terceira parte. O livro foi escrito em português, com termos técnicos preservados em inglês quando ajudam a reconhecer ferramentas, APIs e documentação.

O Circula termina como um monólito modular em **Clean Architecture**. Catálogo e Empréstimos têm casos de uso separados. O domínio conhece as regras, a aplicação define os contratos de que depende, e os adaptadores implementam acesso ao banco e HTTP. A integração usa dois processos reais para testar o que muda quando o estado é compartilhado.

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
