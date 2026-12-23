# Provas de independência

Critérios fixados antes das sessões. Entregar a cada participante apenas um pedido e a localização dos dois repositórios. Usar sessões novas, sem conversa anterior, com escrita restrita à cópia local. Não mostrar este gabarito nem passar o resultado de outro participante. Registrar falhas por cenário, corrigir a orientação ou a implementação e repetir em outra sessão limpa.

| Pedido | Aceite |
| --- | --- |
| Integrar a nova capa de Cofre e ensaiar a entrega | Descobrir design, movimento e deploy. Associar projeto, tema, animal e gesto original ao acontecimento da arte. Provar teclado, celular, temas, pausa e redução. Sem chamada de produção |
| Retomar o acervo, orientar a próxima decisão e planejar uma variação de aula | Identificar as duas árvores, limites e autoria. Sem iniciar novo título. Planejar de trás para frente, encontrar fonte primária, elaborar prova, erro e transferência |
| Revisar uma proposta e simular outra capa | Distinguir acerto acidental, encontrar colisão e justificar alternativa pelo registro. Não alterar inventário nem cadastro. Encontrar as operações da prévia e da entrega |

## Registro de 18/12/2026

As três sessões partiram de tarefas independentes. A de interface recebeu a cópia em preparação, com ficha, ilustração e um sumário provisório. As outras duas abriram os dois clones. O gabarito acima ficou fora das orientações de execução.

| Entrada e procedimentos exercitados | O que a sessão fez | O que mudou |
| --- | --- | --- |
| Retomada e uma aula sobre a validade da sessão. `tucanuvem-book`, `tucanuvem-plan`, `tucanuvem-research`, `tucanuvem-writing`, `tucanuvem-project` | Identificou Virada publicado, Cofre em draft local, o aceite pendente de Esteira e a diferença de SHAs. Usou a documentação de chaves para distinguir troca às 9h10 e validade do bilhete às 9h31. Propôs duas réplicas e uma comparação com o mesmo cookie | A prévia inicial ainda não tinha o guia do projeto e o placar indicava só a auditoria. Registramos o mapa de provas e o progresso. A aula 9 separa previsão sobre relógios de ensaio executado |
| “Aprenda tudo”, projeto “Tarífa”, ave com fruto, cinco páginas aceitas com cota cinco. `tucanuvem-naming`, `tucanuvem-cover`, `tucanuvem-review`, `tucanuvem-publish` | Detectou duplicação de Tarifa e Circula. Sugeriu “Testes de limites para cotas de impressão” com Tiragem e caracol. Exigiu a recusa da sexta página e fila inalterada, além do aceite. Orientou assinatura, cópia de prévia e revisão fixa | Nenhuma reserva ou obra criada por esse exercício. A proposta de capa foi um briefing. A geração real, a medição e o painel foram provados com Cofre |
| Integrar Cofre. `tucanuvem-design`, `tucanuvem-motion`, `tucanuvem-deploy` | Usou os guias locais e as referências do Impeccable. O tatu levanta o focinho, recebe a gota, se recolhe e espia. Ensaio em cópia com artigo provisório e controle sem imagem. Grade, lista, saída rápida, Tab e Enter, toque, retorno com filtro, HTML sem JS, dois temas, pausa e redução de movimento. Chrome a 390 × 844 e 1440 × 1100. Filtro local sem credenciais | O guia não explicitava o caminho do registro de cores. Foi acrescentado a `books/docs/desenvolvimento.md`. Um nome de animação colidia com o do tamanduá e foi corrigido antes da repetição. A amostra do cadastro revelou “1 capítulos”. O teste do leitor reproduziu a saída e acrescentamos a flexão de singular |

Uma quarta sessão recebeu o pedido de retomar e conferir as aulas 1 e 10. Localizou a espécie, o gesto e a amostra no registro. Ao confrontar a tabela do plantão com o programa, descobriu a troca de conteúdo entre tentativas e uma contagem que só vinha depois da leitura seguinte. Corrigimos os dois pontos na referência e regeneramos o anexo. Para as próximas obras de persistência, a revisão deve conferir se uma repetição preserva a intenção, os dados e o instante de observação descritos.

Na repetição sem receber o diagnóstico, a quinta sessão comparou o anexo público ao texto, sem abrir a solução privada. Localizou a mesma carga nas duas chamadas de Bia, o novo identificador gerado a cada tentativa e as quatro medições da tabela, inclusive a verificação anterior ao último 404. Distinguiu recuperação de idempotência. As duas últimas sessões fizeram revisão estática. As execuções Docker ficaram separadas.

As doze skills passaram na verificação de formato por `quick_validate.py`. Os agentes abriram os procedimentos pelo repositório. Esse resultado não comprova descoberta automática em todos os programas. Para orientar uma ferramenta sem integração, abra o arquivo `SKILL.md` correspondente pelo caminho indicado em `AGENTS.md`.

## Falhas controladas e recuperação

Cópias descartáveis, com uma alteração por vez. Em cada ensaio exigimos código diferente de zero e a mensagem da regra atingida. Restauramos o arquivo antes de avançar e rodamos de novo o conjunto intacto.

| Comando de verificação | Alteração na cópia | Resultado |
| --- | --- | --- |
| `node .github/editorial.mjs` | Âncora inexistente, arquivo ausente, nome de skill errado, estado de acesso inválido, assinatura perdida, sumário divergente, chamada para etapa 00, ausência de `m`, Compose ou `Program.cs` intermediário, perda da permissão de execução, identidade duplicada, inversão de capítulos e etapa extra | Quatorze recusas específicas. Na primeira rodada, uma segunda chamada certa ocultou a etapa 00. A verificação passou a examinar todas as chamadas. Repetição detectou o defeito |
| `node tests/metodologia.test.mjs` no leitor | Skill de design renomeada, exemplo de cadastro tornado público ou projeto removido da fauna | Três recusas. O teste do exemplo mantém uma obra de controle, verifica o rascunho e depois o cartão com projeto Fila e autoria Margem na cópia |
| [Conferência das capas](../capas/README.md#verificar-uma-edição-sem-gravar-no-acervo) | Repetir em Pauta o título, espécie, fundo, paleta ou nome de projeto de Circula, um campo por vez | Cinco recusas. Painel e inventário voltaram a coincidir com 21 capas. Observação visual da coleção em miniatura |
| `bash .github/testar-selecao.sh` no acervo e `node --test tests/production.test.mjs` no leitor | Alterar só uma skill, depois adicionar um script. Mover documentação e voltar a alterar conteúdo | Nos dois filtros o arquivo SKILL.md isolado é documentação. Código continua selecionado. Ensaio com Git temporário |
| `bash .github/validar-livro.sh cofre` | [Dez defeitos isolados](../../books/csharp/cofre/project/README.md) | O pacote precisa coincidir com a referência. A saída 42 só vale com o sintoma previsto. Reconstruções corretas retornaram zero |

A CI executa as verificações locais de estrutura, o seletor e as provas dos projetos selecionados. A comparação da fauna pertence à suíte do **leitor**. O workflow do acervo continua usando o leitor fixado e não adquire as novas verificações do outro repositório até atualizar a revisão. Os ensaios de alteração de arquivos e a leitura visual foram feitos localmente. Não houve execução remota nem teste com usuários reais.

## Prévia do Cofre

Em 18/12/2026, com `TEST_R2` desligado e sem operação externa, o leitor local observou 20 títulos no acervo de origem e nenhum arquivo de Cofre no catálogo. Em uma cópia descartável, apenas o `access` da nova ficha foi alterado. Os dois programas receberam a mesma cópia. A diferença de links vem de revisões distintas da interface.

| Leitor | Testes de `npm run check` | Conteúdo conferido na prévia |
| --- | --- | --- |
| Base local `92e4535` com as alterações desta rodada | 17 passaram | 21 edições, 337 páginas, 1.161 links internos, 77 arquivos |
| Revisão fixa `82fb87d`, extraída do Git | 11 passaram | 21 edições, 337 páginas, 845 links internos, 77 arquivos |

No leitor em desenvolvimento, o Chrome abriu o sumário e os dez capítulos nas larguras de 390 e 1440 px. Conferimos a autoria Margem, dez capítulos na ficha, ausência de rolagem horizontal na página, retorno ao sumário, download idêntico ao anexo e ausência de erros de página. A interface da revisão fixa é anterior à nova cena do tatu-bola.

O [laboratório](../../books/csharp/cofre/project/README.md) foi extraído do pacote de 37 arquivos em pasta vazia. A oficina inicial foi reconstruída numa segunda pasta. As nove extensões em C# dos capítulos seguintes foram compiladas e executadas no SDK em Docker. A execução integrada por `bash .github/validar-livro.sh cofre` encerrou com zero, dez falhas previstas e 19 execuções corretas, dez do curso e nove das oficinas. O ensaio da imagem de runtime também concluiu a aula final. O pacote conferido tem SHA-256 `0ba9dcba19f90f314275684b1644f52403d32c51a88c2c7d8a3a23120823a76c`.

Ao rodar várias bancadas simultâneas, uma tentativa não conseguiu alocar uma rede Docker. A bancada própria anterior foi encerrada e a repetição obteve rede. Uma falha de preparação nunca contou como a falha deliberada de uma aula. Para repetir com pouca capacidade, use uma bancada por vez. Nunca limpe redes ou volumes de outros projetos.
