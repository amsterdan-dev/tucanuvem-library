# Razão · caderno de engenharia

Uma feira fictícia vende vales para as barracas. Dois caixas trabalham ao mesmo tempo. Sobram dez unidades monetárias de saldo e dois pedidos diferentes de sete. Será preciso ainda conferir o arquivo de vendas quando uma confirmação se perder. Razão evoca o livro-razão e a explicação de cada saldo. Troco reduziria a história ao caixa físico. Traga familiaridade com SQL, C# e tarefas assíncronas.

## Prova planejada antes da escrita

| Capítulo | Decisão | Defeito e recuperação | Transferência |
| --- | --- | --- | --- |
| 01 | Explicar diferenças | Ligar o recibo à alteração de duas posições | Pontos |
| 02 | Representar unidade menor | Rejeitar terceira casa decimal e estouro | Medição |
| 03 | Repartir resto | Conservar soma em divisão desigual | Frete |
| 04 | Orientar débito e crédito | Detectar partida invertida que ainda equilibra | Estoque |
| 05 | Definir contas | Conferir natureza e sentido dos saldos | Benefícios |
| 06 | Impedir meia partida | Bloquear lançamento inválido no banco | Diário |
| 07 | Gravar atomicamente | Interromper entre recibo e transferência | Reservas |
| 08 | Serializar a decisão | Disputar 700 contra saldo de 1.000 | Capacidade |
| 09 | Identificar uma tentativa | Concorrência da mesma chave e colisão de valor | Inscrição |
| 10 | Tratar confirmação incerta | Repetir depois do commit com conexão nova | Integração |
| 11 | Estornar por inversão | Impedir segunda compensação | Cancelamento |
| 12 | Separar permissão de alteração | Recusar alteração e exclusão pelo operador | Auditoria |
| 13 | Formar extrato | Provar saldo corrente e final | Medidores |
| 14 | Conciliar por chave | Valores trocados com total igual | Faturas |
| 15 | Disputa, repetição e fechamento | Validar vencedora, aplicação única, dupla partida e fonte independente | Operação |

## Reconstrução e material

Leia o [sumário](../pt-br/Sum%C3%A1rio.md) e extraia o pacote em uma pasta vazia. O script editorial compara os arquivos e todos os blocos C# com o que o estudante recebe. O exercício reconstrói o banco descartável em rede interna de confiança. Não conecte a dados reais. Um vale, uma moeda e uma única organização fictícia. Execute um capítulo por vez.

```bash
export COMPOSE_PROJECT_NAME=razao_estudo
docker compose build dev
docker compose up -d --wait db
docker compose run --rm -T dev bash montar 01 aula
docker compose run --rm -T dev bash validar
```

A versão abreviada preserva `./m dotnet`, `./m shell`, `./m aula NN`, `./m erro NN` e `./m sql`. Na raiz do acervo execute `bash .github/validar-livro.sh razao`. Para remontar o pacote a partir da referência, execute em `project` a lista positiva. O código gerado de terceiros permanece no ambiente de construção, fora do pacote.

```bash
docker run --rm --network none --user "$(id -u):$(id -g)" \
  -v "$PWD:/livro:ro" -v "$PWD/../pt-br/arquivos:/saida" -w /livro \
  mcr.microsoft.com/dotnet/sdk:10.0.405 bash -eco pipefail \
  'bash scripts/arquivos | tar --mtime=@0 --owner=0 --group=0 --numeric-owner -T - -cf - | gzip -n > /saida/razao.tar.gz'
```

## Conferência de estorno, conciliação e fechamento

- Na aula 11, tanto a chave da compra como a da devolução precisam ter conteúdo. A tentativa com chave em branco mantém o saldo em 600. A devolução válida seguinte recupera os 1.000.
- Na aula 14, o modo `erro` encerra a comparação da primeira dupla cedo demais. Os totais iguais escondem a troca dos valores de a e b. A comparação seguinte continua mostrando as ausências de a e c. O fechamento da aula 15 sempre usa as chaves.
- A validação completa exige as aulas de 01 a 15 antes de iniciar a compilação. Para repetir apenas parte da bancada, use `docker compose run --rm -T dev bash validar 11 14 15`. O ensaio editorial também omite a última aula em uma cópia e exige retorno 2.

## Parecer técnico e pedagógico de 19/12/2026

- **Execução.** SDK 10.0.405, Npgsql 10.0.4 e PostgreSQL 18.7. Forçamos a leitura do mesmo saldo de 1.000 por dois pedidos de 700. O caminho desprotegido deixou −400. Ao bloquear a conta antes da nova consulta em Read Committed, sobrou 300, com uma venda recusada. A barreira sincroniza tarefas e a prova aceita as duas ordens de chegada. Repetir 400 sob a mesma chave deixou 600. Mudar para 399 acusou conflito.
- **Persistência.** Verificação complementar pelo psql de três movimentos, seis pernas e soma nula por lançamento. Posições assinadas 1.000, −200 e −800. A reversão tem vínculo único com a origem. Recusa de alteração com SQLSTATE 42501 sob o papel de conferência. O dono do banco mantém privilégios. A falha de confirmação é uma exceção simulada após gravar. A conciliação usa uma fonte externa fictícia e detectou dois valores permutados apesar do total igual.
- **Revisão.** A gaveta e os direitos sobre o dinheiro precedem débito e crédito. Distinguidos sinal e natureza, igualdade das somas e correção do destino, chave repetida e intenção diferente, estorno e exclusão. As referências de bancos e contratos nas aulas fundamentam o exercício. Não é orientação financeira ou contábil nem uma integração com um meio de pagamento. Quatro diagramas Mermaid originais revisados. Revisão técnica e didática com IA sem leitura-piloto humana.
- **Pacote e leitor.** A receita editorial reconstituiu a instalação em volumes novos, comparou os fontes com o pacote e os exemplos em C# com cada página. Passaram as 15 sequências de funcionamento, falha esperada e recuperação. Leitor com 32 testes aprovados. No Chromium em Docker foram conferidos 16 artigos, 39 blocos de código, 89 destinos internos com repetições e cópia por teclado nos 15 capítulos em 360 px claro e 1.280 px escuro. Capivara em fundo #0097CB na estante. Conferidos foco, Enter, mouse, saída, pausa, movimento reduzido, toque, busca, tela sem JavaScript e sem imagem.

## Prova de distribuição

Em 03 a unidade de negócio continua em `long`. A soma da prova usa `Int128` e verifica também quantidade, ordem, não negatividade e distância entre as cotas, inclusive no teto da unidade de negócio.
