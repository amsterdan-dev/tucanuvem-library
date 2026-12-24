# Legado · caderno de engenharia

Uma lavanderia continua atendendo durante a mudança da consulta de retirada. O programa herdado é uma fatia original executável, com consumidor por HTTP e gravador por fora da aplicação. Legado descreve a obrigação de preservar um serviço recebido. Reforma esconderia a importância da história dos dados. Requer C#, HTTP e SQL básicos. Evidência principal em PostgreSQL, com processos diferentes representados por conexões ou servidores de loopback. Referências específicas ao longo das aulas.

## Prova planejada antes da escrita

| Capítulo | Decisão | Defeito e recuperação | Transferência |
| --- | --- | --- | --- |
| 01 | Executar o sistema herdado | Descobrir a resposta para a ficha 42 | Bilhete |
| 02 | Localizar o outro escritor | Reproduzir mudança sem passar pela API | Importação |
| 03 | Registrar o comportamento | Detectar remoção indevida de espaço à esquerda | Frete |
| 04 | Interceptar a consulta | Preservar o corpo e o código de ausência | Agenda |
| 05 | Traduzir sem inventar | Conservar códigos sem explicação | Estoque |
| 06 | Expandir o esquema | Recusar valor inválido sem fingir conversão | Cadastro |
| 07 | Proteger escritas antigas | Derivar na mesma transação e testar aborto | Pagamento |
| 08 | Processar lotes | Retomar após uma linha bloqueada | Busca |
| 09 | Resolver a exceção | Conferir a ficha, validar restrições e rejeitar novidade | Inspeção |
| 10 | Comparar a mesma observação | Separar erro de versão de erro de resposta | Cotação |
| 11 | Ativar por coorte | Evitar misturar grupos e reverter o tráfego | Frota |
| 12 | Proteger a retirada | Autorizar só um entre dois atendentes | Ingresso |
| 13 | Reverter a leitura | Voltar sem esquecer o que saiu | Farmácia |
| 14 | Eliminar a dependência do gravador novo | Manter a escrita funcionando nos dois esquemas | Reserva |
| 15 | Contrair o esquema | Provar o limite da volta e remover referências | Catálogo |
| 16 | Executar plantão com dados contínuos | Recuar após divergência, reparar e concluir sem recriar a base | Processo de mudança |

## Reconstrução e material

Leia o [sumário](../pt-br/Sum%C3%A1rio.md) e extraia o pacote em uma pasta vazia. O script de validação compara os arquivos e todos os blocos C# com o que o estudante recebe. O serviço HTTP é local ao contêiner. O banco usa confiança na rede interna. As aulas recriam ficha e funções temporárias dentro do banco exclusivo do estudo. Sem dados reais ou conexão à infraestrutura de uma lavanderia. Anote o nome exibido e mantenha esse terminal. Para retomar a mesma bancada, exporte `COMPOSE_PROJECT_NAME` com o nome anotado. Dê um nome diferente a cada cópia, pois as execuções reiniciam os dados de estudo.

```bash
sufixo=$(docker run --rm --network none --entrypoint cat mcr.microsoft.com/dotnet/sdk:10.0.405 /proc/sys/kernel/random/uuid) || exit 1
export COMPOSE_PROJECT_NAME="legado-${sufixo:?}"
echo "$COMPOSE_PROJECT_NAME"
docker compose build dev
docker compose up -d --wait db
docker compose run --rm -T dev bash montar 01 aula
docker compose run --rm -T dev bash validar
```

A versão abreviada preserva `./m dotnet`, `./m shell`, `./m aula NN`, `./m erro NN` e `./m sql`. Na raiz do acervo execute `bash .github/validar-livro.sh legado`. Para remontar o pacote a partir da referência, execute em `project` a lista positiva. O código gerado de terceiros permanece no ambiente de construção, fora do pacote.

```bash
docker run --rm --network none --user "$(id -u):$(id -g)" \
  -v "$PWD:/livro:ro" -v "$PWD/../pt-br/arquivos:/saida" -w /livro \
  mcr.microsoft.com/dotnet/sdk:10.0.405 bash -eco pipefail \
  'bash scripts/arquivos | tar --mtime=@0 --owner=0 --group=0 --numeric-owner -T - -cf - | gzip -n > /saida/legado.tar.gz'
```

## Parecer técnico e pedagógico de 19/12/2026

- **Execução.** SDK 10.0.405, Npgsql 10.0.4, PostgreSQL 18.7 e clientes HTTP em loopback. Capturados 200 com SIM e NAO e 404 sem corpo. Selo com espaço inicial diverge na normalização excessiva. Uma conexão representa um processo externo de turno. Observação concorrente em transação, bloqueio intencional da 41 e varredura com três conversões, duas lacunas, uma retomada e conferência da 44.
- **Plantão.** Duas baixas concorrentes receberam 204 e 409. No erro a resposta foi 204 duas vezes. Encontradas as divergências 42 e 43 com exposição só dos pares. Confirmamos que reler a versão anterior preserva a retirada da 42. O novo gravador atualiza a 41. Verificação independente pelo psql após a última etapa com três entregues, uma lavando e uma pronta. Restaram id e estado obrigatórios, sem gatilhos. A consulta antiga falhou com 42703 depois da contração.
- **Limites.** O servidor troca sem distribuir uma configuração entre réplicas. Simulamos um turno atrasado e a leitura de uma informação antiga sem restaurar uma base. A troca de gravador exige coordenação. A proteção do caminho novo não autentica clientes nem impede escrita arbitrária pelo dono da tabela. As cinco linhas não medem uma janela de manutenção real.
- **Revisão.** Os fatos da lavanderia precedem os nomes dos padrões. A preparação separa comportamento observado, autorização para corrigir, recuo da leitura e mudança dos escritores. Foram revisados quatro diagramas Mermaid originais e confrontados os mecanismos com as referências de Feathers, Fowler, Microsoft, PostgreSQL e Npgsql citadas nos capítulos. Criação e revisão assistidas por IA, sem leitura-piloto humana.
- **Pacote e leitor.** A receita editorial reconstituiu a instalação em volumes novos, comparou os fontes com o pacote e os exemplos em C# com cada página. Passaram as 16 sequências de funcionamento, falha esperada e recuperação. Leitor com 32 testes aprovados. No Chromium em Docker foram conferidos 17 artigos, 44 blocos de código, 96 destinos internos com repetições e cópia por teclado nos 16 capítulos em 360 px claro e 1.280 px escuro. Garça-branca em fundo #018745 na estante. Conferidos foco, Enter, mouse, saída, pausa, movimento reduzido, toque, busca, tela sem JavaScript e sem imagem.

## Evolução HTTP

A aula 04 mantém a versão herdada para caracterização e declara os dois resultados no adaptador novo. A prova de `no-store` cobre sucesso e ausência. O banco continua decidindo a retirada na aula 12.
