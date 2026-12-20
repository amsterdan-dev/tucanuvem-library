# Radar

**Tentativa independente.** Apliquei em memória as criações e substituições das 15 aulas em português a partir da ficha, obtendo 24 arquivos. No capítulo 10 refiz no papel as duas leituras da vaga e o confronto entre uma venda e duas vendas com saldo zero. O exercício levanta a questão da titularidade. A prova com um único inteiro não consegue distinguir o vencedor de uma gravação tardia do nome de quem perdeu.

**Confronto e correção.** Os 24 arquivos conferiam com a referência. O capítulo 10 agora compara a troca atômica de um inteiro com a proteção do par saldo e titular por `System.Threading.Lock`. A contraprova faz quem perdeu escrever o próprio nome sem receber uma vaga. O sinal esperado muda mesmo com o saldo e a quantidade de recibos corretos. Restaurar a guarda protege a identidade dentro de um processo. A disputa não simula armazenamento durável.
