# (7/34) Cotador · Padrões de projeto para backends em C#

A partir de `09c1007`, três agentes examinaram regras e testes, persistência, comandos e reprodução do [projeto](../../books/csharp/cotador/project/README.md). Outros três analisaram a versão corrigida. A coordenação fez os ensaios em cópias locais. As políticas comerciais da referência foram preservadas.

## O que os 72 exemplos deixavam escapar

Combinamos três alterações em uma cópia inicial e **todos os 72 casos passaram**. Depois de reforçar as observações, isolamos cada erro e recompilamos entre as trocas.

- Ao retirar os quatro reais adicionais de 1.001 g na serra, as duas rotas continuavam concordando. Agora `ExtensionTests.PreservaRotasExistentes` espera a oferta do Norte a 1.681 centavos e denuncia os 1.321 recebidos. A comparação inclui também recusa e transição entre fornecedores.
- Trocar a seleção de pendentes por todas as cotações que não foram recusadas não alterava a lista de exemplo. Uma oferta aceita de 200 centavos agora desloca uma das duas respostas se esse erro reaparecer. Ele derrubou as três implementações de `QueryTests.MesmoPedidoTresImplementacoes`. Com a condição correta, os cinco casos da classe passaram. Observamos três consultas e dois limites no SQL.
- Sem a guarda de ação, escrever `acietar` podia recusar o pedido. O teste de API exige 404, a leitura posterior de `Pending` e nenhuma coleta. O cliente da imagem Release também verifica essa tentativa. As duas cotações de 10.001 g puderam tomar decisões opostas. A repetição confirmou cada uma e a inversão retornou 409.

As três alterações entraram como controles em `scripts/validar.sh`. Repostas as regras, passaram 72 de 72. Em duas execuções do servidor com o mesmo perfil descartável, uma cotação de 2.859 centavos permaneceu aceita e o segundo aceite conservou um único registro de envio.

## Retomada e conferência

O extrator antigo aprovou um arquivo C# com erro em uma subpasta de testes, ausente do livro. O novo acusou o caminho, ignorando os gerados em `bin` e `obj`. Após retirar o arquivo extra, a etapa 09 foi extraída e comparada. Repetir a extração na mesma pasta falhou sem alterar os arquivos. O manual distingue uma cópia limpa de uma sessão em andamento e os ensaios de rede receberam identificadores próprios.

Conferimos a ajuda e a sintaxe das 13 etapas, os exemplos de cada capítulo com `bash .github/validar-livro.sh cotador`, os 20 defeitos esperados e a imagem Release em rede isolada. As páginas revisadas após o diagnóstico geraram novamente os mesmos arquivos nas 13 etapas.

## Diagnóstico de leitura · `4a2ab6356fcb`

Cada estudante começou pelo sumário em uma pasta separada. As três tentativas congeladas reproduziram os 39 arquivos ensinados, sem depender dos cinco arquivos auxiliares exclusivos da referência. O diagrama não integrou a cópia de texto. A tabela do capítulo 7 bastou para reconstruir a decisão e a imagem existe na edição.

- `cot_a1` encontrou um par de adicionais sem identificação no capítulo 3. Nomeamos os dois exemplos. A aproximação da onça falhou só em 567 g e a precisão contratada recuperou os 12 casos.
- `cot_a2` distinguiu a receita de montagem de uma cadeia do reuso dos objetos. A diferença entre os limites de massa nunca chega a 1 g em 700 onças. O desafio pede agora um peso inteiro entre os cortes. A troca por 28,35 reproduziu 20 em vez de 21 onças, com recuperação dos 12 casos.
- `cot_a3` localizou no capítulo 2 as duas chamadas a inverter dentro do mesmo teste. Alterar o retorno do segundo clique derrubou as duas provas de estado. A restauração recuperou ambas.

O exercício do capítulo 12 agora acontece com o servidor ativo e o mesmo identificador em B. A nova política hipotética do capítulo 13 inclui embalagem também na Serra. Compilamos a seleção por menor preço numa cópia independente usando os adaptadores ensinados. Para 10 kg na cidade venceu o Sul a 5.950 centavos. Para 10.001 g na serra, a Serra cobrou 3.009. Com 1.367 g na cidade o Norte ganhou o empate em 1.650 e com 1.368 g o Sul ganhou por um centavo.

## Confirmação · `2cc96d2933be`

Três novos agentes fizeram transcrições automatizadas com conferência da ordem. As três árvores coincidiram novamente nos 39 arquivos e nas permissões. As 23 substituições encaixaram. O primeiro ponto de dúvida comum foi a função do capítulo 5. A variação do frete gratuito agora indica duas asserções temporárias em um método identificado, preservando o exemplo do meio centavo. No capítulo 05 extraído, passaram os três testes aumentados. Ao substituir a ausência por zero, vimos o preço indevido de 150. Voltamos à etapa original com 30 casos aprovados.

- `cot_b1` compilou os três projetos e falhou apenas em 567 g com a conversão aproximada. Recuperou os 12 casos. O capítulo 1 esclarece onde está o verificador editorial em Python.
- `cot_b2` montou um executável para 11 casos do domínio, errou a onça de 567 g com a aproximação e acertou ao restaurá-la. Explicamos quando dois aceites podem resultar em conflito por leitura antiga. Os dois retornos 200 da tabela cobrem a repetição sequencial.
- `cot_b3` criou 17 verificações. A aproximação também aceitou 19.845 g sem cobertura. Restaurada a precisão, todas passaram. O estudante previu a falha provocada por uma melhoria na consulta genérica. No SQLite da etapa 09, recebemos os mesmos preços e apareceu `WHERE` sem ordenação ou limite no banco. Só o caminho genérico falhou na comparação da forma do SQL. Repostos os arquivos, voltaram os cinco acertos.

## Decisão · `33aa872cdc04`

Na etapa 10 sem o marcador de concorrência, o segundo aceite esbarrou no índice de remessa e a recusa antiga sobrescreveu a decisão sem lançar a exceção esperada. O texto distingue os testes pelo nome. Reposto o marcador, passaram os sete casos. A coordenação verificou a intercalação por contextos do EF Core e o tratamento da exceção pela API. Não simulamos carga simultânea por HTTP.

Os três últimos estudantes releram os cinco capítulos ajustados e remontaram a obra inteira. Não ficou passo essencial presumido ou dúvida relevante. A extração final preservou os 13 estados provados e cada nova montagem reproduziu os 39 arquivos. A alteração do seletor de menor preço ficou restrita ao exercício. Esta decisão se baseia em agentes, parceiros simulados e laboratório local, sem leitura-piloto humana, envio ao GitHub ou acesso à produção.
