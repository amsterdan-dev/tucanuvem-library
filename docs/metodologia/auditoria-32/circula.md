# Circula · reconstrução de C# para backends

## De que evidência precisávamos?

Um aluno começa sem a solução. Ele precisa abrir a biblioteca do bairro, emprestar um exemplar em um balcão e recebê-lo em outro. A última pergunta é o que acontece com o empréstimo novo se a devolução anterior chegar uma segunda vez. Partimos do texto de `bacbdbf`. Um agente recebeu os capítulos e as imagens. Outro examinou o livro e o projeto de controle. Uma terceira tentativa partiu de pasta vazia com os capítulos revistos até o ensaio de integração.

## Onde o percurso se separava

- **Preparação.** O projeto editorial continha exclusões que o comando de criação deixava de fora. A nova sequência do capítulo 1 produziu um `.gitignore` idêntico no SDK 10.0.405. O capítulo 11 explica por que pular o build logo depois de gerar uma migration pode deixar a primeira tabela ausente.
- **Banco de estudo.** Uma colisão de nome no capítulo 10 podia encerrar uma sessão do cliente e deixar o próximo comando do terminal agir sobre a tabela anterior. No banco descartável, preparamos o ID 42. A criação recusada interrompeu o bloco e o 42 permaneceu. Na base limpa, só o 1 sobreviveu à recriação do serviço. O exercício removeu os próprios objetos. Na experiência do capítulo 13, uma espera real por uma transação terminou em conflito após a confirmação e em inserção após a reversão. A restrição protege o estado ativo. A ordem dos horários lidos pela aplicação exige outro cuidado.
- **Retomada.** No fim do capítulo 14 já não há servidor de estudo rodando. As instruções dos capítulos 15 e 18 agora incluem como voltar à bancada, emitir nova credencial local e buscar pelo mesmo ID. O livro também indica como liberar apenas a rede de estudo se o Docker não puder criar outra rede simultaneamente.

## O que o teste aceitaria por engano?

Dois códigos HTTP corretos ainda permitiam esconder o leitor errado ou uma devolução realizada durante a recusa de acesso. A nova prova distingue os candidatos, relê o recibo antes da chamada autorizada e consulta no banco os três empréstimos dos dois exemplares em questão. A consulta se limita aos dois exemplares da rodada. Conferimos título, ID e duas páginas do catálogo.

Em cópias descartáveis fizemos cinco intervenções no ensaio. Esvaziamos o resultado lido, pedimos a primeira página duas vezes, realizamos uma devolução entre o 403 e a consulta, trocamos o código esperado de quem venceu e pedimos o recibo do verde com o ID do azul. Cada intervenção falhou na verificação correspondente. Restaurado o ensaio, duas rodadas passaram e a tentativa de apontar os dois clientes ao mesmo endereço foi recusada. O banco apresentou três empréstimos, dois em aberto depois da repetição tardia e nenhum no fim de cada rodada. Os sete testes também passaram. Ao preservar sete frações de 100 ns acima do instante normalizado, a contraprova independente fez falhar a comparação do relógio.

## Recuperação e equivalência

A primeira tentativa reconstituiu os comandos do SDK, migrações e exemplos do livro, incluindo o ensaio com o emissor local. A comparação com o projeto de controle encontrou 37 arquivos idênticos, cinco diferenças de codificação ou espaços nas bordas, sete projetos XML equivalentes ao descontar o identificador local de segredos e a apresentação, e dois arquivos com os horários de geração das migrations. Dos demais, `Program.cs` tinha uma linha vazia a menos. O modelo de exclusões foi corrigido. Portas da criação da API e configuração de autenticação do ambiente de desenvolvimento são locais. A licença, os arquivos administrativos, os roteiros exclusivos da conferência editorial e os arquivos temporários dos exercícios ficaram fora da exigência de igualdade. Uma solução compilável seria insuficiente para demonstrar a equivalência.

Na segunda montagem, os fontes da etapa 15 conferiram com a nova referência antes de acrescentarmos as mensagens específicas do exercício dos recibos. A experiência usou o comando completo, com redes isoladas. O mesmo exemplar, com título “O mapa da lua”, foi lido por ID antes, depois do ensaio e após desligar e religar a bancada. A consulta ao banco de estudo encontrou um livro e nenhum empréstimo. O primeiro agente confirmou o atalho. A contraprova da troca de ID falhou pelo diagnóstico novo no ensaio completo do revisor.

No capítulo 16, com o banco aceitando conexões, a primeira leitura da prontidão excedeu os três segundos. Vimos `503` tanto na bancada quanto na imagem. Na partida a frio da imagem o novo comando passou por duas conexões recusadas e um `503`, depois chegou a `200` com saída zero. A verificação seguinte mostrou `200` para o processo, `200` para a prontidão e `401` no catálogo anônimo. Com o banco parado, o processo continuou vivo enquanto a prontidão caiu. Voltou a responder com sucesso sem reiniciar a aplicação.

O script SQL aplicou duas migrations e a repetição preservou esse total. Os exemplos de linguagem passaram na compilação rigorosa. As 20 etapas da conferência editorial compilaram. Depois do ajuste do diagnóstico, uma diferença deliberada só no texto apontou `scripts/smoke.sh`. Restaurado o trecho, conferiram os 37 arquivos declarados. O leitor passou nos 32 testes. Na prévia em Docker, 21 páginas, dois recursos e os 180 blocos foram comparados nas duas visualizações, com 81 links internos e 19 operações de cópia em cada uma. O inventário e o verificador editorial passaram.

**Alcance.** Os agentes de leitura são uma prova adicional de execução. Ainda falta observar uma pessoa iniciante aprendendo. Os testes usaram serviços descartáveis em Docker, inclusive os executados com a configuração `Production`. A implantação pública se refere à leitura do livro. O laboratório da biblioteca do bairro não é um serviço público.

**Entrega confirmada.** [Acervo 85ed567](https://github.com/caranguejo-mg/tucanuvem-library/actions/runs/50560479600) · [Leitura pública](https://tucanuvem.up.railway.app/livros/c-para-backends-1-edicao-2026-12-14/pt-br/sumario). 21 páginas 2 recursos e 2 rotas 404 confirmados. Catálogo `c6f8c22e93d26f65fe75e2d2cad33096f72e94ea60d7167a976f7d24103046bb`. 8 objetos enviados, 7 páginas indexadas, 31 edições reutilizadas.
