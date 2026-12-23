# Comunicação em tempo real com SignalR, WebSockets e SSE

- **Autora:** Tucanuvem
- **Edição:** 1ª edição, 19 de dezembro de 2026
- **Idioma:** Português do Brasil

> **Como esta edição foi feita.** Tucanuvem é a assinatura editorial. Usamos inteligência artificial na escrita e na revisão do texto, nos exemplos de código e na criação da capa. Os exercícios do projeto foram testados em Docker.
>
> Esta é uma publicação independente, sem vínculo, autorização, patrocínio ou aprovação da Microsoft ou dos demais titulares das marcas citadas.
>
> **Licenças.** Texto original de Amsterdan Vasconcelos, publicado pela Tucanuvem sob [CC BY-NC-ND 4.0](https://creativecommons.org/licenses/by-nc-nd/4.0/deed.pt-br). Código próprio dos exemplos e do projeto sob [licença MIT](https://tucanuvem.up.railway.app/codigo-mit.txt). Capas e ilustrações próprias têm direitos reservados. Materiais de terceiros seguem seus próprios termos. Veja [como compartilhar](https://tucanuvem.up.railway.app/termos).

Bia abriu uma conversa com a central de entregas. “Onde ficou a caixa?” Antes de a resposta aparecer, o celular perdeu o sinal. Quando a tela voltou, ela só viu “Peça a ficha 27”. A quem deveria pedir a ficha?

**Central** é o programa que vai ligar clientes e atendentes. Ele precisa entregar a frase que faltou, preservar a ordem da conversa e manter em segredo o pedido de outra pessoa. Vamos testar o que acontece quando a tela demora, a ligação cai ou outra máquina assume o atendimento.

## Para construir a Central

Separe um editor, Bash e Docker com Compose. O [projeto da edição](arquivos/central.tar.gz) traz os arquivos das catorze etapas. Partimos de rotas HTTP, tarefas em C# e consultas SQL. Se quiser retomar esses assuntos, consulte Pauta, Radar e Almoxarifado. Todas as conversas e as credenciais de treino são fictícias.


## I · Esperar, consultar ou receber

1. [A frase que ninguém ouviu](01%20-%20A%20frase%20que%20ningu%C3%A9m%20ouviu.md)
2. [A conta das consultas vazias](02%20-%20A%20conta%20das%20consultas%20vazias.md)
3. [Um aviso por vez com SSE](03%20-%20Um%20aviso%20por%20vez%20com%20SSE.md)
4. [Voltar ao último aviso lido](04%20-%20Voltar%20ao%20%C3%BAltimo%20aviso%20lido.md)

## II · Conversa de mão dupla

5. [Duas direções no mesmo fio](05%20-%20Duas%20dire%C3%A7%C3%B5es%20no%20mesmo%20fio.md)
6. [Quando a tela não acompanha](06%20-%20Quando%20a%20tela%20n%C3%A3o%20acompanha.md)
7. [A conversa ganha métodos](07%20-%20A%20conversa%20ganha%20m%C3%A9todos.md)
8. [Quem pode entrar na sala](08%20-%20Quem%20pode%20entrar%20na%20sala.md)

## III · O que sobrevive à conexão

9. [O histórico que sobrevive à conexão](09%20-%20O%20hist%C3%B3rico%20que%20sobrevive%20%C3%A0%20conex%C3%A3o.md)
10. [Mensagens que chegam fora de ordem](10%20-%20Mensagens%20que%20chegam%20fora%20de%20ordem.md)
11. [A segunda instância precisa saber](11%20-%20A%20segunda%20inst%C3%A2ncia%20precisa%20saber.md)

## IV · Troca de turno

12. [O reencontro entre passado e presente](12%20-%20O%20reencontro%20entre%20passado%20e%20presente.md)
13. [O que fazer quando a conversa cai](13%20-%20O%20que%20fazer%20quando%20a%20conversa%20cai.md)
14. [A última troca de turno](14%20-%20A%20%C3%BAltima%20troca%20de%20turno.md)

## Montagem sem o pacote

Com um editor, Bash e Docker, construa a bancada e acrescente um arquivo C# por aula. Se você já escolheu a cópia pronta, consulte esta montagem quando quiser entender como o laboratório reconhece um defeito.

- [A · Quando acender o sinal de entregue](Montagem%20A%20-%20Quando%20acender%20o%20sinal%20de%20entregue.md)
