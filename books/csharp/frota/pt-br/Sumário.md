# Kubernetes para aplicações .NET

- **Autora:** Tucanuvem
- **Edição:** 1ª edição, 19 de dezembro de 2026
- **Idioma:** Português do Brasil

> **Como esta edição foi feita.** Tucanuvem é a assinatura editorial. Usamos inteligência artificial na escrita e na revisão do texto, nos exemplos de código e na criação da capa. Os exercícios do projeto foram testados em Docker.
>
> Esta é uma publicação independente, sem vínculo, autorização, patrocínio ou aprovação da Microsoft ou dos demais titulares das marcas citadas.
>
> **Licenças.** Texto original de Amsterdan Vasconcelos, publicado pela Tucanuvem sob [CC BY-NC-ND 4.0](https://creativecommons.org/licenses/by-nc-nd/4.0/deed.pt-br). Código próprio dos exemplos e do projeto sob [licença MIT](https://tucanuvem.up.railway.app/codigo-mit.txt). Capas e ilustrações próprias têm direitos reservados. Materiais de terceiros seguem seus próprios termos. Veja [como compartilhar](https://tucanuvem.up.railway.app/termos).

Uma pessoa chega ao terminal, olha para a placa e quer saber qual linha está passando. Enquanto ela espera, um dos computadores que atualizam a informação para de funcionar. Será que a placa precisa apagar junto?

Você vai operar a **Frota**, uma pequena API escrita em ASP.NET Core. Vamos trocar uma das cópias enquanto outra atende, provocar uma entrega que nunca fica pronta e voltar à configuração anterior. A cada mudança, observe a placa como visitante e o conjunto de réplicas como operador.

**Antes de abrir a bancada.** Use um ambiente de estudo descartável com Docker para contêineres Linux, Compose, Bash e editor. O K3s precisa de um contêiner privilegiado para administrar os pods. Não use o laboratório em servidor compartilhado ou máquina com dados sensíveis. Confira requisitos e limites no primeiro capítulo. Conhecimentos de HTTP e uma primeira aplicação .NET ajudam. O pacote inclui os arquivos e o cliente de linha de comando é trazido pela imagem do projeto.


## I · A aplicação e o nó

1. [Uma placa para vários veículos](01%20-%20Uma%20placa%20para%20v%C3%A1rios%20ve%C3%ADculos.md)
2. [Um nó dentro da bancada](02%20-%20Um%20n%C3%B3%20dentro%20da%20bancada.md)
3. [O primeiro veículo em serviço](03%20-%20O%20primeiro%20ve%C3%ADculo%20em%20servi%C3%A7o.md)

## II · Conjunto, endereço e configuração

4. [Quem mantém a frota em movimento](04%20-%20Quem%20mant%C3%A9m%20a%20frota%20em%20movimento.md)
5. [Um endereço para todas as réplicas](05%20-%20Um%20endere%C3%A7o%20para%20todas%20as%20r%C3%A9plicas.md)
6. [A placa certa na linha errada](06%20-%20A%20placa%20certa%20na%20linha%20errada.md)
7. [Uma linha nova sem recompilar](07%20-%20Uma%20linha%20nova%20sem%20recompilar.md)

## III · Saúde e capacidade

8. [Uma vaga que ninguém consegue ocupar](08%20-%20Uma%20vaga%20que%20ningu%C3%A9m%20consegue%20ocupar.md)
9. [Vivo, mas fora de serviço](09%20-%20Vivo%2C%20mas%20fora%20de%20servi%C3%A7o.md)
10. [Quando vale reiniciar](10%20-%20Quando%20vale%20reiniciar.md)
11. [A hora de aumentar a frota](11%20-%20A%20hora%20de%20aumentar%20a%20frota.md)

## IV · Operar sob tráfego

12. [Uma réplica desaparece durante a viagem](12%20-%20Uma%20r%C3%A9plica%20desaparece%20durante%20a%20viagem.md)
13. [A versão que não consegue entrar](13%20-%20A%20vers%C3%A3o%20que%20n%C3%A3o%20consegue%20entrar.md)
14. [Reverter sob tráfego](14%20-%20Reverter%20sob%20tr%C3%A1fego.md)

## Montagem sem o pacote

Monte a estação sem o pacote. A tabela localiza os manifestos nas próprias aulas. A primeira conferência é estática e dispensa privilégios.

- [A · Antes de ligar a placa](Montagem%20A%20-%20Antes%20de%20ligar%20a%20placa.md)
