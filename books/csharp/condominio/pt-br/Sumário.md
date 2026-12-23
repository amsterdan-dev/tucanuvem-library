# Aplicações SaaS e Multi-tenancy com ASP.NET Core

- **Autora:** Tucanuvem
- **Edição:** 1ª edição, 19 de dezembro de 2026
- **Idioma:** Português do Brasil

> **Como esta edição foi feita.** Tucanuvem é a assinatura editorial. Usamos inteligência artificial na escrita e na revisão do texto, nos exemplos de código e na criação da capa. Os exercícios do projeto foram testados em Docker.
>
> Esta é uma publicação independente, sem vínculo, autorização, patrocínio ou aprovação da Microsoft ou dos demais titulares das marcas citadas.
>
> **Licenças.** Texto original de Amsterdan Vasconcelos, publicado pela Tucanuvem sob [CC BY-NC-ND 4.0](https://creativecommons.org/licenses/by-nc-nd/4.0/deed.pt-br). Código próprio dos exemplos e do projeto sob [licença MIT](https://tucanuvem.up.railway.app/codigo-mit.txt). Capas e ilustrações próprias têm direitos reservados. Materiais de terceiros seguem seus próprios termos. Veja [como compartilhar](https://tucanuvem.up.railway.app/termos).

A oficina Ipê perdeu a descrição de um serviço ao tentar corrigi-la. A dona quer voltar ao que estava escrito de manhã. Na oficina Maré, a poucos quarteirões dali, a equipe acabou de entregar uma bicicleta. Seria um desastre apagar essa entrega para consertar o erro da vizinha.

**Condomínio** é o programa que vamos construir para as duas oficinas. Cada uma cuida de suas próprias fichas. A equipe que mantém o programa cuida das duas. Quando as duas pedirem a ficha 7, cada uma precisa ver o seu serviço. Quando uma delas precisar voltar no tempo, o relógio da outra deve continuar andando.

Começaremos com dois registros pequenos. Depois seguiremos uma ficha até o banco, o recibo guardado em arquivo e uma tarefa deixada para mais tarde. Na prova final, você terá de recuperar uma oficina enquanto a outra continua trabalhando.

## Prepare a bancada

Separe um editor, Bash e Docker com Compose. O [material de estudo](arquivos/condominio.tar.gz) contém os fontes e as dezesseis etapas. Você já deve conhecer rotas em ASP.NET Core, consultas básicas com EF Core e transações SQL. Todo o ensaio usa registros inventados. O primeiro capítulo explica como acompanhar pelo código e como resolver cada tarefa em uma cópia sua.

## I · Quem está pedindo a ficha

1. [Duas fichas com o mesmo número](01%20-%20Duas%20fichas%20com%20o%20mesmo%20n%C3%BAmero.md)
2. [O endereço e a chave da porta](02%20-%20O%20endere%C3%A7o%20e%20a%20chave%20da%20porta.md)
3. [A permissão que vale só em uma loja](03%20-%20A%20permiss%C3%A3o%20que%20vale%20s%C3%B3%20em%20uma%20loja.md)

## II · Onde a fronteira começa e termina

4. [Uma tabela para duas empresas](04%20-%20Uma%20tabela%20para%20duas%20empresas.md)
5. [Quando alguém esquece o filtro](05%20-%20Quando%20algu%C3%A9m%20esquece%20o%20filtro.md)
6. [A conexão que mudou de mãos](06%20-%20A%20conex%C3%A3o%20que%20mudou%20de%20m%C3%A3os.md)
7. [O custo de um banco por empresa](07%20-%20O%20custo%20de%20um%20banco%20por%20empresa.md)

## III · Dados que saem da tabela

8. [A ficha que ficou na memória](08%20-%20A%20ficha%20que%20ficou%20na%20mem%C3%B3ria.md)
9. [Os dois anexos chamados recibo](09%20-%20Os%20dois%20anexos%20chamados%20recibo.md)
10. [Um trabalho para depois do expediente](10%20-%20Um%20trabalho%20para%20depois%20do%20expediente.md)

## IV · A vida de uma assinatura

11. [A última vaga do plano](11%20-%20A%20%C3%BAltima%20vaga%20do%20plano.md)
12. [Uma nova empresa e duas versões do banco](12%20-%20Uma%20nova%20empresa%20e%20duas%20vers%C3%B5es%20do%20banco.md)

## V · Voltar no tempo sem levar a vizinha junto

13. [A cópia que só uma empresa pode levar](13%20-%20A%20c%C3%B3pia%20que%20s%C3%B3%20uma%20empresa%20pode%20levar.md)
14. [Devolver os dados à loja certa](14%20-%20Devolver%20os%20dados%20%C3%A0%20loja%20certa.md)
15. [A despedida sem apagar a vizinha](15%20-%20A%20despedida%20sem%20apagar%20a%20vizinha.md)
16. [Um plantão com as duas portas abertas](16%20-%20Um%20plant%C3%A3o%20com%20as%20duas%20portas%20abertas.md)

## Montagem sem o pacote

Com um editor, Bash e Docker, construa a bancada e acrescente um arquivo C# por aula. Se você já escolheu a cópia pronta, consulte esta montagem quando quiser entender como o laboratório reconhece um defeito.

- [A · O apartamento que aparece duas vezes](Montagem%20A%20-%20O%20apartamento%20que%20aparece%20duas%20vezes.md)
