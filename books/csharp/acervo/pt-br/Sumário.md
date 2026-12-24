# Busca e indexação com OpenSearch

- **Autora:** Tucanuvem
- **Edição:** 1ª edição, 19 de dezembro de 2026
- **Idioma:** Português do Brasil

> **Como esta edição foi feita.** Tucanuvem é a assinatura editorial. Usamos inteligência artificial na escrita e na revisão do texto, nos exemplos de código e na criação da capa. Os exercícios do projeto foram testados em Docker.
>
> Esta é uma publicação independente, sem vínculo, autorização, patrocínio ou aprovação da Microsoft ou dos demais titulares das marcas citadas.
>
> **Licenças.** Texto original de Amsterdan Vasconcelos, publicado pela Tucanuvem sob [CC BY-NC-ND 4.0](https://creativecommons.org/licenses/by-nc-nd/4.0/deed.pt-br). Código próprio dos exemplos e do projeto sob [licença MIT](https://tucanuvem.up.railway.app/codigo-mit.txt). Capas e ilustrações próprias têm direitos reservados. Materiais de terceiros seguem seus próprios termos. Veja [como compartilhar](https://tucanuvem.up.railway.app/termos).

Joana procura uma fotografia da praça onde o pai brincava. A casa de memória tem a foto. A busca devolve uma lista vazia.

Você vai descobrir como as palavras do pedido encontram as das fichas. Depois terá de mudar essa regra enquanto outras pessoas pesquisam e os responsáveis corrigem informações. Se a mudança der errado, como voltar sem apagar o trabalho da tarde?

**Acervo** é o projeto deste livro. Usaremos uma coleção inventada, independente da biblioteca Tucanuvem. Venha com prática de C# assíncrono, SQL básico e requisições HTTP com JSON. Você precisará de Docker com Compose, Bash e editor. Encontre o pacote e a montagem do laboratório no primeiro capítulo. Na primeira comparação a função C# trabalha com duas fichas em memória, sem consultar outros serviços. A bancada do curso já inclui o driver Npgsql e o Compose espera os dois serviços das próximas etapas ficarem prontos antes de iniciar `dev`. No PostgreSQL guardaremos o diário de alterações. O OpenSearch manterá um índice, uma cópia organizada para a pesquisa. Um nó é uma instância desse serviço.

Antes de começar, confira o espaço para as imagens e a memória disponível no Docker. A bancada limita esse nó a 1.100 MiB e o contêiner de desenvolvimento a 512 MiB. Reserve memória também para o banco, o Docker e os outros programas.

Experimente antes de ler cada solução. Faça uma previsão, anote a evidência que a derrubaria e provoque o erro. No fim você terá uma prova pequena de qualidade e um ensaio de troca sob consultas reais.


## I · O caminho entre duas grafias

1. [A busca que não encontra a praça](01%20-%20A%20busca%20que%20n%C3%A3o%20encontra%20a%20pra%C3%A7a.md)
2. [A ficha e a sua cópia de consulta](02%20-%20A%20ficha%20e%20a%20sua%20c%C3%B3pia%20de%20consulta.md)
3. [Como a palavra vira uma pista](03%20-%20Como%20a%20palavra%20vira%20uma%20pista.md)
4. [Onde o acento faz diferença](04%20-%20Onde%20o%20acento%20faz%20diferen%C3%A7a.md)

## II · O que merece aparecer primeiro

5. [Campos com trabalhos diferentes](05%20-%20Campos%20com%20trabalhos%20diferentes.md)
6. [Resultados na ordem de quem procura](06%20-%20Resultados%20na%20ordem%20de%20quem%20procura.md)
7. [Filtros, facetas e visibilidade](07%20-%20Filtros%2C%20facetas%20e%20visibilidade.md)
8. [A segunda página que repetiu o primeiro item](08%20-%20A%20segunda%20p%C3%A1gina%20que%20repetiu%20o%20primeiro%20item.md)

## III · Atualizações e qualidade

9. [O erro escondido dentro do lote](09%20-%20O%20erro%20escondido%20dentro%20do%20lote.md)
10. [Uma correção que chegou fora de ordem](10%20-%20Uma%20corre%C3%A7%C3%A3o%20que%20chegou%20fora%20de%20ordem.md)
11. [Três buscas para julgar uma mudança](11%20-%20Tr%C3%AAs%20buscas%20para%20julgar%20uma%20mudan%C3%A7a.md)

## IV · A troca em serviço

12. [Uma segunda estante em construção](12%20-%20Uma%20segunda%20estante%20em%20constru%C3%A7%C3%A3o.md)
13. [Trocar o índice de portas abertas](13%20-%20Trocar%20o%20%C3%ADndice%20de%20portas%20abertas.md)
14. [Uma volta sem perder as correções](14%20-%20Uma%20volta%20sem%20perder%20as%20corre%C3%A7%C3%B5es.md)

## Montagem sem o pacote

Com um editor, Bash e Docker, construa a bancada e acrescente um arquivo C# por aula. Se você já escolheu a cópia pronta, consulte esta montagem quando quiser entender como o laboratório reconhece um defeito.

- [A · Uma única cedilha](Montagem%20A%20-%20Uma%20%C3%BAnica%20cedilha.md)
