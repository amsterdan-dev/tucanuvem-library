# Grade Onze · auditoria antes do livro

**23 de dezembro de 2026 · etapa 8 · planejamento v022**  
Base aprovada [aa5aee8](https://github.com/caranguejo-mg/grade-onze/commit/aa5aee8697093a558381a2ec7251829b62564dec). A alteração entre [9ff512a e essa revisão](https://github.com/caranguejo-mg/grade-onze/compare/9ff512a...aa5aee8) é exclusivamente documental. Este registro descreve a versão recebida. O [acompanhamento das correções](correcoes.md) é separado para preservar os resultados iniciais.

## Decisão

Corrigir os dois problemas de gravidade alta antes de usar os fluxos financeiros como exemplo. Um impede retirar uma peça que já recebeu parte do crédito. Outro bloqueia um repasse depois de repetir uma contestação. Ambos foram reproduzidos em laboratório com a API e o PostgreSQL. Nenhum envolveu dinheiro real. A aprovação anterior permanece registrada. Uma referência corrigida não recebe aprovação automática.

## Como ler

Três rodadas em sequência, cada uma com três agentes e oito verificações por agente. O [checklist](checklist.md) fixa critérios e gravidades. Os pareceres citam as linhas da base revisada. A coordenação conferiu os achados cruzados, repetiu casos selecionados num clone isolado e distinguiu sintoma confirmado de hipótese. Uma verificação pode referir mais de um comportamento e o mesmo defeito pode atingir vários critérios. Não somar menções como defeitos únicos.

| Rodada e parecer | Atendidos na amostra | Com achado | Limites |
| --- | ---: | ---: | ---: |
| [A1 · Domínio e API](A1.md) | 7 | 1 | 0 |
| [A2 · Frontend e contrato](A2.md) | 6 | 2 | 0 |
| [A3 · Banco e concorrência](A3.md) | 6 | 0 | 2 |
| [B1 · Controles de acesso](B1.md) | 6 | 1 | 1 |
| [B2 · Testes e manutenção](B2.md) | 2 | 6 | 0 |
| [B3 · Operação e entrega](B3.md) | 5 | 2 | 1 |
| [C1 · Negócio e finanças](C1.md) | 7 | 1 | 0 |
| [C2 · Interface e acessibilidade](C2.md) | 5 | 3 | 0 |
| [C3 · Preparação para o livro](C3.md) | 6 | 2 | 0 |
| **72 verificações** | **50** | **18** | **4** |

## Prioridades consolidadas

| ID | Gravidade e pareceres | Evidência e resultado esperado |
| --- | --- | --- |
| 01 | Alta · A1.2, B2.2 e C1.3 | Retirada de duas peças. Após abatimento de R$ 4 e cancelamento da primeira, a API ainda propôs R$ 149,90 para a segunda. O saldo era R$ 145,90 e a requisição desse valor devolveu 409. Nas compras de time, C1.5 distingue a política explícita de cancelamento individual pelo valor cheio da compensação conjunta pelo saldo residual. Uma extensão da segunda regra às duas situações é uma decisão comercial separada. No domínio, cinco unidades de um centavo com TORCIDA10 custam quatro centavos. A primeira retirada vale zero. Permitir retirar a peça pelo saldo devido, sem devolução fictícia, sem usar saldo em disputa e sem perder o vínculo com estoque e histórico. |
| 02 | Alta · C1.3 | Emitir, capturar, contestar, liberar, entregar, conceder e confirmar abatimento de R$ 30. Repetir a contestação com outra chave. Antes faltava repasse. Depois o simulador respondeu 200, o extrato marcou `movement_mismatch` e zerou o repasse confirmável. Conservar identidade e valor da movimentação original e impedir avisos incompatíveis. |
| 03 | Média · A2.7 e B2.7 | A imagem da web com API local simulada devolveu 404 para respostas 404 **e** 503 na página inicial e na loja. Diferenciar indisponibilidade temporária de ausência e conservar a recusa de host desconhecido. |
| 04 | Baixa · A2.2, B2.7 e C2.2 | No Chromium, limpar ORLA-27 apagou o campo e manteve `?camisa=ORLA-27`. A recarga desfez a limpeza. Sincronizar a URL com a busca e testar a volta da coleção. |
| 05 | Média · C2.2 | O link com camisa não carrega a oferta durante a renderização pelo servidor. Sem JavaScript, a tela de consulta pode persistir. Restringir a leitura pública ao filtro de código validado. |
| 06 | Média · C2.5 e C2.7 | A confirmação do carrinho depende de haver um produto na busca. Uma leitura que falha pode desmontar uma edição em andamento. Conferir anúncio sem resultado e manter a edição somente na sessão correta. |
| 07 | Baixa · C2.7 | O botão de recuperação da próxima página repete a lista já obtida. Repetir o cursor que falhou e informar o estado. |
| 08 | Média · B3.3 | `ci-scope.bash` classificou os cinco arquivos entre o último conjunto assinado e a base como `docs`. A igualdade tripla entre manifesto, checkout e ponta impede a recuperação desse par. Exigir ponta verificada, ancestralidade e escopo documental sem relaxar a identidade das imagens. |
| 09 | Média · B3.4 e B2.6 | A prontidão local testa o cliente do Vite antes de anunciar as vitrines. As falhas de tempo anteriores não demonstram a causa. Aguardar ambas as lojas com limite explícito e manter o primeiro resultado, inclusive falhas. |
| 10 | Média · B2.8 | Na execução de `./dev unit`, 16 arquivos `test_*.py` apareceram na medição. As pastas de testes representaram 757 das 6.712 instruções e 44 dos 1.298 ramos. Separar cobertura do código entregue da execução dos testes. |
| 11 | Baixa · B1.8, B2.4 e B2.5 | A saída era verificada no mesmo navegador que apaga o cookie. O teste do erro 403 omitia campos obrigatórios. O ensaio de mutação aceitava qualquer falha de teste no arquivo. Verificar revogação no servidor, tipar o erro e conferir a falha esperada. |
| 12 | Média · B2.8 e C3.7, baixa em C3.6 | Atualizar os exemplos do contrato e os comandos. Há 27 consultas, 42 mutações do cliente e 11 alterações deliberadas no ensaio de mutação. Preservar as contagens históricas com sua revisão. |

## Evidência e limites

- **Execução local.** `./dev quality` e `./dev unit` passaram em Docker no clone de aa5aee8. Foram 348 testes rápidos de Python e 86 da web. A verificação de compatibilidade, a regeneração de conferência e o ensaio de 11 mutantes também passaram. A medição original foi de 64% incluindo ramos. A reprodução de 01 e 02 usou bancos descartáveis independentes e controles dos testes de acerto. Os casos mínimos falharam como descrito, apesar do resultado positivo da suíte original.
- **Recuperação.** A3.6 e B3.7 identificaram que a prova habitual cria a compra depois da atualização. Na prova complementar, a API anterior criou um pedido pendente na revisão 0034. Na 0040 conferimos identidade do pedido, intenção, revisão, conteúdo, cobrança e alocação. A execução terminou com uma só captura de 14.990 centavos, uma reserva comprometida e fila encerrada. Não houve perda nessa amostra.
- **Escopo.** A3.5 não permite extrapolar carga sintética para clientes reais. B1.7 separa a configuração padrão do ensaio com simulador habilitado. A análise da interface combinou leitura, oito referências visuais e verificações específicas no navegador. A simulação anterior não mediu satisfação humana. Não houve convite, cobrança real, publicação do site ou redação do livro.
- **Fechamento.** Conferir testes de regressão, contrato, jornada nas duas lojas, qualidade, imagens e ensaios de recuperação no fluxo protegido. Evitar novas abstrações sem cenário de negócio. A revisão não sustenta uma promessa de ausência de defeitos ou de prontidão comercial.
