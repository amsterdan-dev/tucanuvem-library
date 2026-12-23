# Reembolsos · Clean Architecture em ASP.NET Core

## Dá para pagar uma despesa e perder o registro de quem pagou?

O primeiro aluno fez o SQLite ignorar a inclusão do carimbo, sem avisar o programa. A importação terminou com código zero e o dinheiro apareceu no extrato. Ao tentar de novo, a despesa já estava paga e a autoria continuou ausente. O teste anterior só simulava um erro comunicado pelo banco.

- No capítulo 8 exigimos exatamente uma linha gravada na auditoria. Tanto um erro declarado como uma gravação ignorada desfazem o pagamento. A prova também cerca a hora do carimbo com duas consultas ao relógio do banco. Para detectar uma substituição dentro do mesmo segundo, usamos uma data antiga conhecida e conferimos se ela permanece intacta.
- No 9, a interrupção técnica sai com 5. Reparamos a bancada e devolvemos o mesmo arquivo. O 43 já tinha sido pago, o 41 entra agora e o 999 continua inexistente. O código 3 informa as ocorrências de negócio. Permanecem dois pagamentos.
- A despesa lançada e o pagamento antigo têm valores diferentes de propósito. Para o extrato, 4.200 centavos distinguem o pagamento dos 4.280 do cadastro. Para Rui, o legado vale 15.000, enquanto o pedido novo vale 15.500. A prova de troca do emissor acompanha a mudança de formato do capítulo 11 para o 12. No ensaio de rede, conferimos separadamente o recibo de Rui e as duas linhas de Lia, que somam R$ 51,50.

## O que se conseguiu refazer

Dois agentes trabalharam sem o projeto de referência nem os arquivos de retomada. O primeiro percorreu as 13 aulas do controle `bacbdbf`, incluindo a recarga e a rede Release. O segundo montou as 13 etapas da primeira revisão e executou as aulas 4, 8, 10, 11 e 13 com 20, 43, 50, 56 e 68 testes. Em cada edição, os 47 arquivos ensinados coincidiram byte por byte com a respectiva referência. Licença, README, extrator e validador são auxiliares da edição.

Ajustamos os exercícios após as duas leituras. Esclarecemos quando entram novos pacotes, por que a resposta pode revelar uma consulta feita cedo demais e por que abrir um arquivo com `File.OpenText` não impõe UTF-8 estrito. O primeiro agente conseguiu ler UTF-16 com marca de ordem dos bytes. O formato combinado continua sendo UTF-8. A conferência final repetiu a montagem dos 47 arquivos e recompôs os pacotes dos capítulos 6 e 10 com 29 e 36 arquivos. O laboratório simula identidades locais e falhas controladas, sem efetuar pagamentos.

A validação Docker da revisão percorreu as 13 etapas, chegou a 68 testes e identificou as 17 alterações intencionais. A mensagem final do validador deixou de repetir a contagem histórica. A imagem de entrega passou na rede interna. O leitor passou nos 32 testes locais. O Chromium conferiu 14 páginas e sete recursos em dois temas, com 195 blocos, 54 links e 14 cópias pelo teclado a 360 px no claro e 1280 px no escuro. O inventário mudou nos dois anexos de retomada.

**Entrega confirmada.** [Acervo 469b02a](https://github.com/caranguejo-mg/tucanuvem-library/actions/runs/50571504462) · [Leitura pública](https://tucanuvem.up.railway.app/livros/clean-architecture-em-asp-net-core-1-edicao-2026-12-17/pt-br/sumario). 14 páginas 7 recursos e 2 rotas 404 confirmados. Catálogo `ec07a2bf2fab19cdce14e22a3d2ebbf05ef3fea5bf48e42080e760e203dee625`. 12 objetos enviados, 9 páginas indexadas, 31 edições reutilizadas.
