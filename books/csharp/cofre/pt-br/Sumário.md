# Segurança de APIs com ASP.NET Core

- **Autora:** Tucanuvem
- Projeto **Cofre** · 1ª edição · .NET 10 e PostgreSQL 18

> **Como esta edição foi feita.** Tucanuvem é a assinatura editorial. Usamos inteligência artificial na escrita e na revisão do texto, nos exemplos de código e na criação da capa. Os exercícios do projeto foram testados em Docker.
>
> Esta é uma publicação independente, sem vínculo, autorização, patrocínio ou aprovação da Microsoft ou dos demais titulares das marcas citadas.
>
> **Licenças.** Texto original de Amsterdan Vasconcelos, publicado pela Tucanuvem sob [CC BY-NC-ND 4.0](https://creativecommons.org/licenses/by-nc-nd/4.0/deed.pt-br). Código próprio dos exemplos e do projeto sob [licença MIT](https://tucanuvem.up.railway.app/codigo-mit.txt). Capas e ilustrações próprias têm direitos reservados. Materiais de terceiros seguem seus próprios termos. Veja [como compartilhar](https://tucanuvem.up.railway.app/termos).

Na sexta-feira, Ana entregou um recibo à cooperativa. Na segunda, percebeu que tinha enviado o endereço do documento à colega da mesa ao lado. Bia vai conseguir ler o recibo de Ana?

No projeto **Cofre**, vamos sentar nas duas mesas. Primeiro abriremos o mesmo endereço em nome de pessoas diferentes. Depois vamos interromper uma entrega e descobrir como saber se o recibo ficou guardado, quem pode lê-lo e o que a cooperativa pode afirmar sobre o ocorrido.

## Para acompanhar

É útil já ter criado uma rota em C#, usado `async` e lido um `SELECT`. Use um editor, Bash e Docker com Compose. Para escrever cada arquivo em uma pasta vazia, comece pela Montagem A, na seção “Montagem sem o pacote” no fim deste sumário. Para começar com os exemplos prontos, baixe o [laboratório completo por etapas](arquivos/cofre.tar.gz) e siga o capítulo 1. Nos dois caminhos, reserve acesso à internet para a primeira construção. Use apenas os dados fictícios do exercício. O servidor fica dentro do contêiner.

O desafio é decidir se **um recibo de texto** pode circular entre pessoas. O armazenamento S3 é simulado. O curso distingue proteção de dados, autenticação, decisão de acesso e continuidade. O laboratório termina com um parecer sobre o que ainda faltaria para expor o serviço.

## Percurso

1. [A porta que responde](01%20-%20A%20porta%20que%20responde.md)
2. [Quem voltou com o cookie](02%20-%20Quem%20voltou%20com%20o%20cookie.md)
3. [Um pedido feito em meu nome](03%20-%20Um%20pedido%20feito%20em%20meu%20nome.md)
4. [Um recibo de mil e vinte e quatro bytes](04%20-%20Um%20recibo%20de%20mil%20e%20vinte%20e%20quatro%20bytes.md)
5. [O apóstrofo e a segunda chave](05%20-%20O%20ap%C3%B3strofo%20e%20a%20segunda%20chave.md)
6. [A caixa longe do banco](06%20-%20A%20caixa%20longe%20do%20banco.md)
7. [Duas pessoas e um endereço](07%20-%20Duas%20pessoas%20e%20um%20endere%C3%A7o.md)
8. [Duas entregas para a última vaga](08%20-%20Duas%20entregas%20para%20a%20%C3%BAltima%20vaga.md)
9. [O plantão em que trocamos as chaves](09%20-%20O%20plant%C3%A3o%20em%20que%20trocamos%20as%20chaves.md)
10. [Uma caixa a mais no inventário](10%20-%20Uma%20caixa%20a%20mais%20no%20invent%C3%A1rio.md)

## Créditos e fontes

Texto, aplicação didática e direção da capa da Tucanuvem. Ilustração original do tatu-bola gerada com ImageGen. Os exemplos usam APIs públicas dos projetos citados em cada capítulo. O anexo contém o código didático e as receitas de instalação. As imagens de ambiente e bibliotecas são obtidas dos respectivos distribuidores na primeira construção.

## Montagem sem o pacote

Monte o ambiente uma vez. Cada capítulo traz os arquivos completos daquela etapa e a pequena alteração que verifica se a prova detectaria o problema.

- [A · O recibo e a oficina](Montagem%20A%20-%20O%20recibo%20e%20a%20oficina.md)
