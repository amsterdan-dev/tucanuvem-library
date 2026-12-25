# Resma · mesa de orçamentos

Projeto de referência de [IA generativa em aplicações ASP.NET Core](../pt-br/Sum%C3%A1rio.md), 1ª edição, Tucanuvem. O livro parte de uma pasta vazia. Esta árvore já contém o resultado final, as migrações, os arquivos de dependências e a resolução opcional de manutenção do capítulo 40. Não aplique sobre ela os trechos intermediários. Para refazer a montagem, crie outra pasta e siga as páginas em ordem.

## Primeira execução

Use um diretório exclusivo, Bash, Docker com Compose para Linux e um navegador. A rede é necessária para obter imagens e dependências. O SDK, a CLI, os testes, o PostgreSQL, o navegador automatizado e os dois modelos rodam em contêineres. Não precisa instalar .NET, Python, Node, Ollama nem banco no computador. Execute como usuário comum na raiz deste projeto.

```bash
./m preparar
./m dotnet restore --locked-mode
./m banco
export COMPOSE_PROJECT_NAME="$(cat .nome)" DONO="$(id -u):$(id -g)"
docker compose exec -T db psql -U postgres -d resma -c 'CREATE EXTENSION IF NOT EXISTS vector'
./m migrar
./m dotnet run --project src/Resma.Web -- contas
./m modo manual
```

A restauração lê as versões gravadas e recria os metadados locais de compilação. Repita-a antes de chamar o EF em qualquer cópia limpa. Se aparecer NETSDK1004, confira se o comando de restauração terminou e se você continua na mesma pasta. Para gerar uma nova migração na cópia, execute também `./m dotnet tool restore`. O comando `./m migrar` já restaura a ferramenta ao atualizar a base.

No capítulo 18 o administrador habilita a extensão de vetores uma vez em cada banco de estudo. Aqui, já com todas as migrações, precisamos antecipar essa operação até mesmo no modo manual. O comando de preparação pode ser repetido. Se o migrador parar com 42501 ao criar a extensão, confira o nome da composição e o banco. Execute a preparação acima com o administrador desse banco e repita `./m migrar`. Preserve os privilégios limitados da aplicação.

Espere o anúncio de escuta e abra [a entrada de desenvolvimento](http://127.0.0.1:5080/). Use Clara ou Davi para editar, Nara para ler e Bia para a segunda empresa. O login por nome funciona só em Development. Use dados inventados. A aplicação não envia propostas nem reserva saldo.

## Um atendimento pela tela

1. Entre como Clara. A mesa abre o orçamento #007. Se ele já foi aprovado, use **Novo orçamento**. No celular, abra **Orçamentos**. A lista mostra as trinta últimas fichas editadas na empresa. O campo de número também abre fichas antigas.
2. Selecione Ipê, informe Centro e cole “3 resmas de A4 75g e 2 caixas de canetas azuis. Chega sexta?”. Em Produtos, escolha Papel A4 75 g por resma e indique 3. Use **Adicionar item**, escolha a caixa de canetas azuis e informe 2. O total da escola é R$ 138 no relógio didático das 11h49. Ao trocar para Cedro a estimativa passa a R$ 144. Volte a Ipê e salve.
3. Confira a mensagem, os produtos e o prazo. Em modo assistido, **Analisar pedido** destaca as sugestões e perguntas. **Consultar política de entrega** separa o resumo da fonte. A inferência pode falhar ou trocar a unidade. O preço e a escolha de produtos continuam nas mãos do atendimento.
4. Depois de resolver as dúvidas, marque a conferência e salve. Use **Revisar proposta** e leia cada embalagem. Escape fecha a revisão. **Aprovar internamente** encerra a edição. Volte pelo **Histórico** e confira o comprovante. Se a confirmação se perder, o botão de repetição usa o mesmo documento e a mesma chave enquanto o diálogo estiver aberto.
5. Use **Sair** junto ao nome. Nara consulta a Aurora sem alterar as fichas. Com Bia, a Maré tem seu próprio número 7, cliente Sol, produto P75-R e retirada no Centro. Somente as contas e o catálogo vêm preparados no projeto. Você cria os orçamentos.

A edição e a lista são renderizadas por Razor. Habilite JavaScript para estimativa durante a digitação, assistência, revisão, aprovação e histórico. Sem ele, continuam disponíveis os dez pares do formulário, a gravação manual e a consulta dos valores salvos.

Use Ctrl+C para parar o servidor, `./m parar` para encerrar o estudo conservando os volumes, `./m banco` e `./m modo manual` para voltar. Conserve `.nome` e a pasta de trabalho. Se copiar o projeto, não leve junto `.nome`, `.perfil`, `.entrega`, bin, obj, dumps ou volumes. Em outra cópia, reserve uma porta de host distinta ou pare a primeira. `./m help` lista os atalhos.

## Assistência opcional

```bash
./m modelo texto
./m avaliar gravado
./m avaliar vivo
./m avaliar lote-c
./m avaliar mesa
./m modelo vetores
./m dotnet run --project src/Resma.Web -- medir
./m indexar a
./m ativar a
./m web
```

O estudo em `./m web` permite análise sob demanda. `./m modo regras` mantém a hipótese textual sem inferência. Para observar a recusa da IA no coletor, use `./m observar manual` ou `./m observar regras` como no capítulo 35. A consulta `/catalogo?comprador=Ip%C3%AA&q=sulfite&modo=ambas` exige sessão. Consulte o capítulo 20 para o digest do gerador e a troca de geração. `./m observar` inicia a variante instrumentada. Na máquina de ensaio o download dos dois modelos somou cerca de 1,16 GB, além de imagens, pacotes e espaço de trabalho. Não há garantia de latência ou de notas iguais em outra instalação.

## Provas isoladas

Pare o web antes de compilar novamente na mesma pasta. A tarefa curta pula a jornada com banco. A integração exige zero pulos. A navegação em Chromium simula a sugestão para testar texto literal, conflito de unidade, leitura tardia e correção. O restante da jornada passa pelo banco. A avaliação viva chama o provedor de verdade. São evidências distintas.

```bash
./m testar
./m integrar
./m navegador
./m validar
```

A composição editorial usa `docker compose -f compose.editorial.yaml run --rm -T livro` em um projeto descartável novo. O atalho `./m validar` cria o nome e desmonta só essa prova. Os testes de integração e navegador também ganham bancos próprios. Os testes não devem receber dados reais ou segredos. Para o roteiro completo de implantação use os capítulos 36 a 39.

## Mapa de provas

| Capítulo | O que observar no projeto final ou ao reconstruir a etapa |
| --- | --- |
| [01](../pt-br/01%20-%20A%20primeira%20resposta%20da%20mesa.md) | Separe o arquivo que você edita do processo que responde. |
| [02](../pt-br/02%20-%20Quando%20dois%20significam%20vinte.md) | Teste uma conta que engana quando se vende por unidade. |
| [03](../pt-br/03%20-%20A%20tela%20que%20deixa%20uma%20d%C3%BAvida%20em%20aberto.md) | Faça a mesa preservar o pedido incompleto. |
| [04](../pt-br/04%20-%20A%20regra%20que%20escolheu%20a%20compra%20errada.md) | Construa uma referência barata e encontre a primeira escolha perigosa. |
| [05](../pt-br/05%20-%20Uma%20resposta%20que%20veio%20de%20outro%20processo.md) | Converse com um modelo local e meça o que aconteceu. |
| [06](../pt-br/06%20-%20O%20mesmo%20bot%C3%A3o%2C%20dois%20clientes.md) | Troque o provedor sem trocar a página. |
| [07](../pt-br/07%20-%20Um%20objeto%20bem%20formado%20pode%20estar%20errado.md) | Diferencie transporte, formato, domínio e interpretação. |
| [08](../pt-br/08%20-%20Mostre%20o%20trecho%20de%20onde%20veio%20o%20n%C3%BAmero.md) | Localize um trecho literal e conteste a relação entre os campos. |
| [09](../pt-br/09%20-%20A%20pergunta%20que%20completa%20a%20mensagem.md) | Faça uma pergunta curta e rejeite uma resposta atrasada. |
| [10](../pt-br/10%20-%20Qual%20instru%C3%A7%C3%A3o%20ganhou.md) | Reproduza quarenta pedidos e conte os erros que o HTTP esconde. |
| [11](../pt-br/11%20-%20Amanh%C3%A3%20a%20ficha%20ainda%20estar%C3%A1%20aqui.md) | Siga um orçamento da memória até o disco do PostgreSQL. |
| [12](../pt-br/12%20-%20Duas%20distribuidoras%20t%C3%AAm%20a%20ficha%207.md) | Proteja duas fichas de mesmo número em sessões diferentes. |
| [13](../pt-br/13%20-%20O%20pre%C3%A7o%20que%20vale%20para%20esta%20escola.md) | Calcule o mesmo produto em dois contratos e no limite da vigência. |
| [14](../pt-br/14%20-%20Papel%20e%20canetas%20na%20mesma%20frase.md) | Detecte uma linha esquecida e mantenha a pergunta sobre entrega. |
| [15](../pt-br/15%20-%20A%20resposta%20chegou%20depois%20da%20corre%C3%A7%C3%A3o.md) | Impeça uma gravação antiga e descarte a leitura atrasada. |
| [16](../pt-br/16%20-%20O%20cliente%20diz%20sulfite.md) | Recupere um produto por apelido da loja. |
| [17](../pt-br/17%20-%20Por%20que%20a%20caneta%20passou%20na%20frente%20do%20papel.md) | Calcule a distância de dois vetores antes de confiar em 1.024 coordenadas. |
| [18](../pt-br/18%20-%20A%20vaga%20roubada%20na%20lista%20de%20tr%C3%AAs.md) | Reproduza uma perda de cobertura causada pelo filtro tardio. |
| [19](../pt-br/19%20-%20Vale%20somar%20as%20duas%20buscas.md) | Compare duas listas sem somar escalas incompatíveis. |
| [20](../pt-br/20%20-%20Trocar%20o%20modelo%20sem%20misturar%20os%20vetores.md) | Troque a geração ativa sem expor um lote incompleto. |
| [21](../pt-br/21%20-%20Duas%20pol%C3%ADticas%2C%20uma%20data.md) | Leia a regra vigente preservando a exceção. |
| [22](../pt-br/22%20-%20Primeiro%20busque%2C%20depois%20responda.md) | Separe o erro de recuperação do erro de geração. |
| [23](../pt-br/23%20-%20Uma%20cita%C3%A7%C3%A3o%20verdadeira%20e%20uma%20promessa%20falsa.md) | Desmonte uma promessa falsa apoiada por uma referência real. |
| [24](../pt-br/24%20-%20At%C3%A9%20onde%20uma%20ferramenta%20pode%20ir.md) | Dê ao modelo uma consulta limitada e conte as chamadas. |
| [25](../pt-br/25%20-%20A%20sexta-feira%20da%20escola.md) | Faça um minuto mudar a data sem mudar o saldo. |
| [26](../pt-br/26%20-%20O%20pre%C3%A7o%20mudou%20enquanto%20a%20tela%20estava%20aberta.md) | Congele a revisão comercial e descubra a diferença de três reais. |
| [27](../pt-br/27%20-%20Um%20clique%20com%20consequ%C3%AAncias.md) | Force uma falha depois da primeira gravação e verifique o recuo. |
| [28](../pt-br/28%20-%20Clara%20clicou%20duas%20vezes.md) | Recupere o mesmo recibo depois de perder a resposta. |
| [29](../pt-br/29%20-%20Quem%20escolheu%20dez%20caixas.md) | Reconstrua a diferença entre proposta e escolha sem copiar a conversa para logs. |
| [30](../pt-br/30%20-%20O%20atendimento%20inteiro%20pelo%20teclado.md) | Compare sugestão, citação e embalagem sem expor JSON. Teste foco, preço, resposta atrasada e recibo a 320 pixels. |
| [31](../pt-br/31%20-%20O%20atendimento%20n%C3%A3o%20pode%20esperar%20para%20sempre.md) | Estabeleça um prazo para a inferência e continue o atendimento manual. |
| [32](../pt-br/32%20-%20Uma%20escola%20ocupou%20toda%20a%20fila.md) | Ocupe uma vaga e prove que a outra empresa continua atendida. |
| [33](../pt-br/33%20-%20Onde%20foram%20parar%20os%20segundos.md) | Meça a fila, a consulta da ficha e a assistência sem exportar a conversa. |
| [34](../pt-br/34%20-%20A%20vers%C3%A3o%20nova%20ficou%20mais%20convincente.md) | Recuse uma regressão cara mesmo com a mesma taxa de acerto. |
| [35](../pt-br/35%20-%20Deixar%20ligado%2C%20restringir%20ou%20remover.md) | Compare trabalho humano com e sem ajuda e decida o que manter. |
| [36](../pt-br/36%20-%20A%20imagem%20que%20sai%20da%20m%C3%A1quina%20de%20desenvolvimento.md) | Separe a oficina da imagem que atende Clara. |
| [37](../pt-br/37%20-%20Primeiro%20o%20banco%2C%20depois%20o%20atendimento.md) | Inicie banco, migração, contas e proxy em uma composição independente. |
| [38](../pt-br/38%20-%20Voltar%20sem%20apagar%20o%20que%20aconteceu.md) | Comprove uma restauração em outro volume e escolha como recuar. |
| [39](../pt-br/39%20-%20O%20plant%C3%A3o%20da%20distribuidora.md) | Resolva três incidentes e confirme um turno inteiro por HTTPS. |
| [40](../pt-br/40%20-%20Tr%C3%AAs%20aparelhos%20na%20recep%C3%A7%C3%A3o.md) | Leve o método a uma empresa de manutenção e descubra dois erros com o mesmo total. |

### Dúvidas ao comparar com a montagem

- **Onde procuro o recibo se perdi a aba?** O capítulo 28 testa a repetição pela mesma intenção. O botão de histórico e a consulta por ficha são construídos no 29. No projeto pronto, reabra a ficha e consulte o histórico antes de tomar outra decisão.
- **Estou sem o modelo. Posso gerar a imagem?** Sim. Mantenha a prova `./m avaliar gravado` do capítulo 34. Ela usa casos locais e recompila o avaliador, que depende do projeto web. Se pulou essa prova durante a montagem e viu NU1004 no 36, confira as referências dos projetos, execute a avaliação gravada e revise os três arquivos `packages.lock.json`. A restauração travada deve voltar a passar sem desativar a proteção. Em uma cópia nova do projeto final, as três travas já estão prontas.

## Entrega local

Escolha uma etiqueta livre. A composição usa apenas a imagem local previamente conferida, o proxy, os arquivos de preparação e volumes próprios. Guarde o material de `.entrega` em local privado. O certificado autossinado de ensaio vale trinta dias. O proxy publica HTTPS somente em `127.0.0.1:8443`. O ensaio autenticado acrescenta um orçamento fictício e um recibo por execução.

```bash
./m imagem r2
./m segredos
./m escolher r2
./m conferir-entrega
./m entregar
./m destino run --rm -T --no-deps plantao
./m destino --profile '*' down
```

Guarde a primeira identidade de cada imagem e use uma etiqueta nova a cada construção. O capítulo 37 cobre a renovação do par TLS. O capítulo 38 usa a ficha e o identificador emitidos por `./m destino run --rm -T --no-deps plantao` para testar uma restauração em outro volume. Com esses dois argumentos, na mesma ordem, a rotina apenas consulta a venda.

O modo padrão da entrega é manual. O relógio usa o instante atual de São Paulo. O ensaio de implantação emprega quatro identidades fictícias e arquivos locais de segredo. O ambiente de estudo permite selecionar o usuário e tem credenciais de banco públicas para treinamento. Nenhum deles deve receber dados de clientes reais. Uma operação real precisa de gestão de identidades, cópia e restauração, rotação de segredos, proteção das chaves em repouso, política de retenção, limites por instância e calendário comercial apropriados.

## Licenças

O código próprio segue a [licença MIT](LICENSE-CODE.txt). O texto e a capa seguem os termos do [sumário](../pt-br/Sum%C3%A1rio.md). Imagens de contêiner, bibliotecas e modelos têm licenças próprias. Pesos e bancos não fazem parte desta árvore.
