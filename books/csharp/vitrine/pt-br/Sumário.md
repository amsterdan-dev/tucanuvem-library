# Desempenho, observabilidade e operação de APIs

- **Autora:** Tucanuvem
- **Edição:** 1ª edição, 17 de dezembro de 2026
- **Idioma:** Português do Brasil

> **Como esta edição foi feita.** Tucanuvem é a assinatura editorial. Usamos inteligência artificial na escrita e na revisão do texto, nos exemplos de código e na criação da capa. Os exercícios do projeto foram testados em Docker.
>
> Esta é uma publicação independente, sem vínculo, autorização, patrocínio ou aprovação da Microsoft ou dos demais titulares das marcas citadas.
>
> **Licenças.** Texto original de Amsterdan Vasconcelos, publicado pela Tucanuvem sob [CC BY-NC-ND 4.0](https://creativecommons.org/licenses/by-nc-nd/4.0/deed.pt-br). Código próprio dos exemplos e do projeto sob [licença MIT](https://tucanuvem.up.railway.app/codigo-mit.txt). Capas e ilustrações próprias têm direitos reservados. Materiais de terceiros seguem seus próprios termos. Veja [como compartilhar](https://tucanuvem.up.railway.app/termos).

Uma das duas lojas de Bia recebe reclamações. Os produtos demoram a aparecer. A equipe acelera a busca e o telefone volta a tocar. Agora o preço da vitrine é diferente do preço no caixa. Como saber se já dá para reabrir a loja?

Em **Vitrine**, você acompanha uma busca desde o pedido do cliente até a lista de produtos. Vamos medir a espera em cada loja e conferir o preço de cada item. Só então poderemos julgar uma mudança no programa que atende as duas lojas, uma API escrita em C# com ASP.NET Core.

## Como estudar

Comece em uma pasta vazia com editor, Bash e Docker com Compose para contêineres Linux. Reserve internet para baixar imagens e pacotes. O SDK, os clientes, o PostgreSQL, o Redis e o k6 rodam no Docker. É útil conhecer testes em C#, `async`, injeção de dependências e consultas SQL simples.

- **Arquivo** indica arquivo novo. Crie as subpastas pelo editor. **Em …, substitua** indica o trecho exato que sai e **Por** mostra o que entra. Faça as substituições de cima para baixo.
- **Máquina** indica o Bash na raiz do projeto. **dev** indica o terminal no contêiner de desenvolvimento. A e B são sessões simultâneas. Construiremos os atalhos depois dos comandos completos e manteremos `./m dotnet` disponível.
- Faça uma previsão antes de rodar a experiência. Guarde os resultados e restaure as alterações experimentais antes de avançar. Os testes se acumulam.
- Ao passar nos testes, guarde uma cópia dos arquivos da aula em outra pasta. Deixe o `.env`, as cópias do banco e os resultados de carga fora dela. Ao retomar uma medição, confira também a versão do esquema e se o cache já recebeu consultas. Recuperar o código por si só não reproduz essas condições.
- O estoque simula uma dependência com atraso controlado. Use os dados fictícios e os serviços locais do livro. As medições são exemplos de laboratório. Toda implantação, carga e restauração do roteiro acontece em ambiente Docker local.

## Parte I · A promessa ao cliente

- [1. A loja que a média escondeu](01%20-%20A%20loja%20que%20a%20m%C3%A9dia%20escondeu.md) · Monte a API em Docker e defina a primeira página correta. **4 testes.**
- [2. Quanto atraso cabe no orçamento](02%20-%20Quanto%20atraso%20cabe%20no%20or%C3%A7amento.md) · Calcule indicador, meta, orçamento de erros e percentil. **11 testes.**
- [3. Siga uma busca pelo servidor](03%20-%20Siga%20uma%20busca%20pelo%20servidor.md) · Relacione logs estruturados, métricas e traces com OpenTelemetry. **14 testes.**

## Parte II · A busca que ficou lenta

- [4. O que o banco realmente leu](04%20-%20O%20que%20o%20banco%20realmente%20leu.md) · Consulte vinte mil produtos no PostgreSQL e leia o plano de execução. **18 testes.**
- [5. Cinquenta buscas no laboratório](05%20-%20Cinquenta%20clientes%20de%20laborat%C3%B3rio.md) · Reproduza uma regressão de latência com k6. **21 testes.**
- [6. Dez viagens para buscar cinco produtos](06%20-%20Dez%20viagens%20para%20buscar%20cinco%20produtos.md) · Localize a espera e compare o processamento em lote. **25 testes.**
- [7. Uma vaga no pool](07%20-%20Uma%20vaga%20no%20pool.md) · Investigue filas, cancelamento e alocações. **28 testes.**

## Parte III · O preço de responder depressa

- [8. Rápida e com o preço de ontem](08%20-%20R%C3%A1pida%20e%20com%20o%20pre%C3%A7o%20de%20ontem.md) · Separe cache frio, quente e desatualizado com HybridCache. **32 testes.**
- [9. Um Redis e duas memórias](09%20-%20Um%20Redis%20e%20duas%20mem%C3%B3rias.md) · Reproduza a divergência entre duas instâncias usando Redis. **34 testes.**
- [10. Uma API viva pode estar indisponível](10%20-%20Uma%20API%20viva%20pode%20estar%20indispon%C3%ADvel.md) · Teste prontidão, vivacidade e limites de concorrência. **37 testes.**

## Parte IV · O plantão de Bia

- [11. A prova em uma rede isolada](11%20-%20A%20prova%20em%20uma%20rede%20isolada.md) · Publique a imagem Release em um laboratório descartável. **41 testes.**
- [12. Voltar sem perder a coluna](12%20-%20Voltar%20sem%20perder%20a%20coluna.md) · Faça uma migração compatível, recue e valide a correção. **43 testes.**
- [13. O preço que sobreviveu à restauração](13%20-%20O%20pre%C3%A7o%20que%20sobreviveu%20%C3%A0%20restaura%C3%A7%C3%A3o.md) · Restaure outro banco e conduza o plantão até a decisão final. **46 testes.**
