# Sistemas distribuídos e microsserviços com .NET

- **Autora:** Tucanuvem
- **Edição:** 1ª edição, 19 de dezembro de 2026
- **Idioma:** Português do Brasil

> **Como esta edição foi feita.** Tucanuvem é a assinatura editorial. Usamos inteligência artificial na escrita e na revisão do texto, nos exemplos de código e na criação da capa. Os exercícios do projeto foram testados em Docker.
>
> Esta é uma publicação independente, sem vínculo, autorização, patrocínio ou aprovação da Microsoft ou dos demais titulares das marcas citadas.
>
> **Licenças.** Texto original de Amsterdan Vasconcelos, publicado pela Tucanuvem sob [CC BY-NC-ND 4.0](https://creativecommons.org/licenses/by-nc-nd/4.0/deed.pt-br). Código próprio dos exemplos e do projeto sob [licença MIT](https://tucanuvem.up.railway.app/codigo-mit.txt). Capas e ilustrações próprias têm direitos reservados. Materiais de terceiros seguem seus próprios termos. Veja [como compartilhar](https://tucanuvem.up.railway.app/termos).

Nina precisa de um quarto perto do terminal e de uma poltrona no ônibus da manhã. A pousada guarda o quarto. O pagamento aparece no comprovante. A empresa de ônibus para de responder. O que a agência pode prometer a Nina?

**Viagem** é o programa da agência. Vamos começar com uma oferta de balcão e terminar com uma madrugada de atendimento. Primeiro tentaremos descobrir se há passagem. Se não houver, precisaremos devolver o dinheiro e liberar o quarto. Até a devolução pode falhar. O programa terá de lembrar onde parou e explicar o que ainda deve à passageira.

## Antes do embarque

O [projeto completo](arquivos/viagem.tar.gz) traz as dezesseis etapas para estudar em Docker com Compose, Bash e um editor. Você já deve ter construído uma rota em C#, usado `async` e escrito uma transação em SQL. Pauta, Avisos e Almoxarifado são bons pontos de apoio. Todas as operações são fictícias. Nenhuma chamada chega a uma instituição de pagamento ou a uma empresa de viagens.


## I · Uma oferta e três responsabilidades

1. [O pacote que faltou no balcão](01%20-%20O%20pacote%20que%20faltou%20no%20balc%C3%A3o.md)
2. [Três donos dentro do mesmo programa](02%20-%20Tr%C3%AAs%20donos%20dentro%20do%20mesmo%20programa.md)

## II · Quando a resposta vem de longe

3. [A primeira porta para fora](03%20-%20A%20primeira%20porta%20para%20fora.md)
4. [O comprovante que se perdeu no caminho](04%20-%20O%20comprovante%20que%20se%20perdeu%20no%20caminho.md)
5. [Uma poltrona por contrato](05%20-%20Uma%20poltrona%20por%20contrato.md)
6. [O endereço que o passageiro conhece](06%20-%20O%20endere%C3%A7o%20que%20o%20passageiro%20conhece.md)
7. [Quanto tempo ainda temos](07%20-%20Quanto%20tempo%20ainda%20temos.md)

## III · Quem lembra o que aconteceu

8. [Uma mensagem que espera pelo leitor](08%20-%20Uma%20mensagem%20que%20espera%20pelo%20leitor.md)
9. [Gravar a decisão antes de anunciá-la](09%20-%20Gravar%20a%20decis%C3%A3o%20antes%20de%20anunci%C3%A1-la.md)
10. [Quando todos reagem a um fato](10%20-%20Quando%20todos%20reagem%20a%20um%20fato.md)
11. [Quem sabe onde a viagem parou](11%20-%20Quem%20sabe%20onde%20a%20viagem%20parou.md)
12. [Cancelar também é uma operação](12%20-%20Cancelar%20tamb%C3%A9m%20%C3%A9%20uma%20opera%C3%A7%C3%A3o.md)

## IV · O plantão da agência

13. [Uma segunda tentativa em outro processo](13%20-%20Uma%20segunda%20tentativa%20em%20outro%20processo.md)
14. [O caminho da solicitação no Aspire](14%20-%20O%20caminho%20da%20solicita%C3%A7%C3%A3o%20no%20Aspire.md)
15. [O que o plantão precisa distinguir](15%20-%20O%20que%20o%20plant%C3%A3o%20precisa%20distinguir.md)
16. [Uma viagem interrompida duas vezes](16%20-%20Uma%20viagem%20interrompida%20duas%20vezes.md)

## Montagem sem o pacote

Com um editor, Bash e Docker, construa a bancada e acrescente um arquivo C# por aula. Se você já escolheu a cópia pronta, consulte esta montagem quando quiser entender como o laboratório reconhece um defeito.

- [A · A reserva vista do balcão](Montagem%20A%20-%20A%20reserva%20vista%20do%20balc%C3%A3o.md)
