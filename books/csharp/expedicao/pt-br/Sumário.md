# Testes de APIs em .NET

- **Autora:** Tucanuvem
- **Edição:** 1ª edição, 17 de dezembro de 2026
- **Idioma:** Português do Brasil

> **Como esta edição foi feita.** Tucanuvem é a assinatura editorial. Usamos inteligência artificial na escrita e na revisão do texto, nos exemplos de código e na criação da capa. Os exercícios do projeto foram testados em Docker.
>
> Esta é uma publicação independente, sem vínculo, autorização, patrocínio ou aprovação da Microsoft ou dos demais titulares das marcas citadas.
>
> **Licenças.** Texto original de Amsterdan Vasconcelos, publicado pela Tucanuvem sob [CC BY-NC-ND 4.0](https://creativecommons.org/licenses/by-nc-nd/4.0/deed.pt-br). Código próprio dos exemplos e do projeto sob [licença MIT](https://tucanuvem.up.railway.app/codigo-mit.txt). Capas e ilustrações próprias têm direitos reservados. Materiais de terceiros seguem seus próprios termos. Veja [como compartilhar](https://tucanuvem.up.railway.app/termos).

Vamos construir o **Expedição**, o programa que Bia usa para preparar as caixas de uma loja. Para cada caixa, a transportadora emite uma etiqueta e cobra pelo envio.

Bia pediu uma etiqueta. A impressora ficou em silêncio. Ela pediu de novo, colou a etiqueta que saiu e despachou a caixa. À tarde chegaram duas cobranças. É possível que a transportadora tenha registrado o primeiro pedido sem que Bia recebesse a resposta?

Primeiro vamos escrever um teste que aprova esse programa com o defeito ainda presente. Depois você vai escolher onde interromper a resposta e o que conferir na segunda tentativa. Ao longo do livro, levaremos a mesma pergunta do código em C# até a tela de Bia. Como saber se o teste percebeu o erro que importa?

## Antes de abrir a primeira caixa

Traga um editor de texto, um terminal com Bash 4 ou superior e Docker com Compose para containers Linux. Comece em uma pasta vazia. O trabalho com o SDK, os testes e os clientes HTTP acontece nos containers. Os exemplos pressupõem que você já lê C# e conhece uma rota HTTP. O Circula e o Pauta ajudam se esses assuntos ainda forem novos.

**Arquivo** traz um arquivo completo. Em **substitua**, troque apenas o trecho indicado pelo bloco **Por**. Os caminhos partem da raiz do seu projeto. **Máquina** é o terminal que controla o Docker. **dev** é um terminal já aberto no container de desenvolvimento. Quando houver A e B, deixe o servidor em A e use B como cliente. Saia do cliente com `exit` e pare o servidor com Ctrl+C antes de editar, salvo quando estivermos estudando a recarga.

## Parte 1 · Uma caixa, duas etiquetas

1. [O teste verde e as duas etiquetas](01%20-%20O%20teste%20verde%20e%20as%20duas%20etiquetas.md). Monte a bancada e veja um defeito sobreviver ao primeiro teste.
2. [Uma resposta perdida, uma etiqueta](02%20-%20Uma%20resposta%20perdida%2C%20uma%20etiqueta.md). Perca a confirmação depois do registro e conte quantas etiquetas existem.
3. [O primeiro grama a mais](03%20-%20O%20primeiro%20grama%20a%20mais.md). Descubra qual peso distingue duas maneiras de arredondar o frete.

## Parte 2 · Escolher os casos

4. [Dez minutos em um instante](04%20-%20Dez%20minutos%20em%20um%20instante.md). Controle a transportadora e o relógio para decidir quando uma cotação deixa de valer.
5. [A falha que os exemplos deixaram passar](05%20-%20A%20falha%20que%20os%20exemplos%20deixaram%20passar.md). Gere pesos com FsCheck, reduza um contraexemplo e transforme a descoberta em uma regressão reproduzível.

## Parte 3 · A fronteira HTTP

6. [Até onde chega um cliente em memória](06%20-%20At%C3%A9%20onde%20chega%20um%20cliente%20em%20mem%C3%B3ria.md). Faça requisições à aplicação em memória, confira o corpo do erro e procure efeitos indevidos.
7. [O pacote que saiu da máquina](07%20-%20O%20pacote%20que%20saiu%20da%20m%C3%A1quina.md). Construa uma imagem Release e converse com o Kestrel por uma rede isolada.

## Parte 4 · O acordo com o balcão

8. [A cotação que o balcão conhece](08%20-%20A%20cota%C3%A7%C3%A3o%20que%20o%20balc%C3%A3o%20conhece.md). Registre uma resposta estável e descubra o que um cliente com tipos compartilhados deixa passar.
9. [Quem prometeu o número da etiqueta](09%20-%20Quem%20prometeu%20o%20n%C3%BAmero%20da%20etiqueta.md). Compare o OpenAPI e execute um pacto nos dois lados da integração.

## Parte 5 · Entre processos

10. [Duas mãos na mesma caixa](10%20-%20Duas%20m%C3%A3os%20na%20mesma%20caixa.md). Teste a chave única, a concorrência e o rollback no PostgreSQL.
11. [A confirmação que ficou do outro lado](11%20-%20A%20confirma%C3%A7%C3%A3o%20que%20ficou%20do%20outro%20lado.md). Interrompa o processo depois da gravação e procure o efeito ao recomeçar.
12. [Quem pode confirmar a entrega](12%20-%20Quem%20pode%20confirmar%20a%20entrega.md). Separe autenticação e autorização e procure efeitos de pedidos recusados.
13. [A mensagem que voltou para a fila](13%20-%20A%20mensagem%20que%20voltou%20para%20a%20fila.md). Recupere uma entrega pendente com Redis Streams e conte as etiquetas.

## Parte 6 · O que a suíte consegue provar

14. [Uma dependência que compila](14%20-%20Uma%20depend%C3%AAncia%20que%20compila.md). Faça o teste de arquitetura reprovar uma dependência que o compilador aceita.
15. [O que aparece depois do clique](15%20-%20O%20que%20aparece%20depois%20do%20clique.md). Percorra o balcão no Chromium com Playwright e separe o gesto da resposta HTTP.
16. [A linha executada e o erro invisível](16%20-%20A%20linha%20executada%20e%20o%20erro%20invis%C3%ADvel.md). Compare xUnit, NUnit e MSTest. Investigue uma mutação sobrevivente com Stryker.NET.

## Parte 7 · Antes de entregar

17. [A fila das cinco da tarde](17%20-%20A%20fila%20das%20cinco%20da%20tarde.md). Meça tempo e erros com k6 enquanto verifica as respostas de cada par de pedidos.
18. [A última etiqueta antes da entrega](18%20-%20A%20%C3%BAltima%20etiqueta%20antes%20da%20entrega.md). Ensaie a reversão de uma migração e organize as provas por risco e custo.

## Caderno de investigação

Para cada falha, anote a entrada, o resultado incorreto, o teste que o percebeu e uma situação que ele deixaria passar. Guarde os arquivos na mesma pasta de trabalho. Na bancada padrão, as etiquetas e cotações desaparecem ao reiniciar a aplicação. Nos laboratórios de integração usamos bancos e serviços isolados, descartados no fim de cada ensaio. Só há dados fictícios e nenhuma cobrança real.
