# (12/34) Cofre · Segurança de APIs com ASP.NET Core

Partimos de `106dbc7` para auditar o [projeto](../../books/csharp/cofre/project/README.md). Três revisores técnicos examinaram as decisões e seus testes, a persistência e a montagem. Outros três leram o resultado em separado. As provas funcionais usaram contêineres locais com personagens fictícios, PostgreSQL e o simulador do laboratório.

## Quando o verde escondia um problema

- **Etapa ausente e regra errada.** Na cópia com apenas 01 e 02, trocamos no defeito a expectativa do nome de Bia, mantendo Ana correta. O antigo `bash validar` concluiu com zero. Procurava uma parte da linha, de modo que `regra sessao bia` satisfazia a busca por `regra sessao`. Agora uma aula ausente interrompe a sequência antes das provas com código 2. Com a sequência completa e a regra trocada, a validação parou com 1. Além do código 42, ela exige a linha inteira, inclusive os valores HTTP nas provas correspondentes.
- **Retomada.** `bash montar 04` recusou a ausência do programa da aula 3. Um destino que continha só um arquivo oculto continuou intacto. A montagem de uma aula continua disponível sem exigir as aulas seguintes. Conferimos os 38 arquivos do pacote, corrigindo a contagem de 37 no guia.
- **O primeiro byte fora do limite.** No texto anterior, uma oficina já ensinava a acrescentar o caso intermediário. A prova básica da aula 4 aceitava o teto alterado para 1.025, pois media apenas 1.024 e 1.026 na fronteira. Incorporamos o teste à referência desde a etapa 4 e à gravação desde a 8. Repetir o desvio na etapa 4 produziu 42 e a regra de byte excedente com resposta 204 em vez de 422.
- **A mesma quantidade de recibos.** Substituir o texto da via vencedora sob o mesmo número após a compensação ainda dava sucesso. Exigir os títulos de Ana e os dois textos detectou a troca. A segunda equipe apontou a mesma lacuna depois da retomada de Bia. Reproduzimos o falso sucesso também ali. Agora `ConferirViasDeAna` é chamada nos dois pontos e as duas substituições intencionais foram detectadas com 42 e `regra vias preservadas`. Os três revisores da segunda fase conferiram a correção.

## Leitura e reprodução

A [edição em português](../../books/csharp/cofre/pt-br/Sumário.md) traz dois caminhos. Os estudantes receberam só as páginas e montaram a partir de uma pasta vazia. Em separado, a coordenação recriou o anexo com `bash scripts/pacote.sh`, confrontou os arquivos com o texto e a referência e comparou o inventário de direitos. A identificação SHA-256 do pacote passou de `8c046410395e` para `657b885894d5` nos doze primeiros caracteres. A licença continua no pacote e agora acompanha também a cópia seletiva da aula 1. Testamos a extração, os arquivos iniciais, a permissão de execução, a configuração do Compose e a ajuda do atalho.

Na oficina da aula 4, o aluno agora investiga a recusa de um texto que deveria caber. Com `Texto.Length <= 512` acrescentado à política, as 1.024 letras simples foram recusadas com 422. A nova prova da oficina esperava 204 e interrompeu a execução com 42. Restaurar a política por bytes recuperou o resultado da aula. O aluno pode confrontar o caso com as 512 letras acentuadas de dois bytes cada.

### Diagnóstico

Os três estudantes da versão `a9249281cb83` reconstruíram as dez etapas e reproduziram com Docker a falha prevista do pulso com 200, saída 42, e a recuperação com 204, saída zero. Cada original continha os 38 arquivos do laboratório e o exercício `m-local` separado, idêntico ao bloco ensinado e executável.

- `cof_a1` encontrou uma instrução que sugeria duplicar a rota de confirmação depois de salvar o arquivo completo. Indicamos os recortes para leitura nas aulas 3 e 4 e explicamos por que as quatro provas específicas de título e quebra de linha precisam da etapa 4. Distinguimos também o comando do atalho escrito pelo aluno.
- `cof_a2` compilou ainda a última aula. Apontou que a consulta individual da oficina de conciliação vinha depois de uma consulta que já acusaria a falha. Movemos o exercício para antes do diagnóstico geral e introduzimos a troca da pessoa no evento, mantendo o inventário intacto.
- `cof_a3` confirmou a recusa do destino ocupado com saída 2. Identificou com o primeiro leitor que era impossível distinguir as falhas depois do 503 e do 201 pela mensagem. Os nomes das fases agora fazem parte da regra. A leitura de `cof_a2` e `cof_a3` também levou a conferir o status exato e os cabeçalhos do download.

Em cópias da aula 7, um 201 com corpo correto e uma resposta sem a diretiva `private` haviam passado. Depois do ajuste, o primeiro caso falhou em `regra leitura`. A falta de `private` ou de `nosniff` falhou em `regra saida`. O cliente do exercício observa os cabeçalhos recebidos. Não executamos um navegador.

Depois das correções, repetimos as duas trocas de texto na etapa 10. A primeira indicou `vias preservadas compensacao` e a segunda, `vias preservadas retomada`. A atribuição intencional do evento de Bia a Ana acionou `regra aceite individual`. A restauração concluiu a etapa com três documentos, três objetos, dois aceites e três recusas 404. Os revisores técnicos reconferiram a fase das comparações, a posição da oficina e as verificações de leitura.

### Confirmação

A segunda turma recebeu as páginas `571614a8a6e5`. As três montagens reproduziram os 38 arquivos distribuídos e as três ensaiaram a falha de pulso e a recuperação com o SDK 10.0.405, saída 42 depois zero. A coordenação assumiu as demais execuções integradas.

- `cof_b1` apontou a duplicação de `docker compose run --rm -T dev bash validar` e `./m validar` no mesmo bloco. O guia apresenta as duas formas como alternativas e separa a cópia do pacote dos passos comuns. O Sumário oferece os dois percursos desde o início.
- `cof_b2` distinguiu as três ligações do desenho inicial, os limites da observação de origem pelo cliente HTTP e a ordem das contagens no banco e no depósito. Explicitamos essas distinções, os dois prazos do plantão e a diferença entre espera e compensação.
- `cof_b3` destacou que repor só a pasta da aula 4 deixaria ativa uma alteração no arquivo herdado da aula 1. Indicamos o arquivo a restaurar e o diagnóstico de uma substituição que não alterou a cópia. Explicamos também onde o usuário do laboratório conserva os pacotes do NuGet.

Dois estudantes observaram que o executor confiava só na saída zero durante a recuperação. Com um montador simulado, isolamos a aula 1. A versão anterior aceitava silêncio e a mensagem da aula 2. A revisada recusou ambos e também uma mensagem correta seguida de saída 9. Somente a combinação da linha da aula certa e saída zero passou.

A segunda turma refez a montagem com as páginas `b4018c19771c`. Os 38 arquivos e as permissões coincidiram nas três pastas novas. Só o executor `validar` mudou no pacote em relação à primeira tentativa dessa turma. B1 e B3 simularam os dez pares de sinais e recusaram respectivamente cinco e seis desvios. B2 conferiu a sintaxe e os dez prefixos. Os três revisores técnicos também conferiram os sinais. A releitura não apontou outra divergência relevante. A verificação editorial detectou que repetir o link da Montagem A no início do Sumário alterava a ordem de navegação. Mantivemos a orientação inicial em texto e o link na posição original. Na versão final `313f9708ada3`, conferimos os 46 destinos locais. Os arquivos do laboratório permaneceram iguais.

### Ensaios e limites

Na primeira execução de `bash .github/validar-livro.sh cofre`, a coordenação testou as dez etapas, a contraprova extra de JSON e as nove oficinas. Repetimos as etapas e as oficinas 7 a 10 após os ajustes na leitura e na conciliação. A imagem de execução concluiu o plantão com o perfil `entrega`, tanto na montagem inicial feita das páginas quanto na repetição com as correções de código. A última mudança em `validar` não entra na imagem de execução.

A execução completa final passou de novo, com 11 falhas intencionais reconhecidas, dez recuperações e nove oficinas bem-sucedidas. O exercício cobre os cenários fictícios ensinados. Não há avaliação com estudantes humanos, teste de serviço externo, certificação ou publicação.
