# 9. O plantão em que trocamos as chaves

Às nove Ana entrou no serviço. Às nove e dez a operação criou uma chave de proteção. Às nove e onze ela ainda conseguia baixar seu recibo. Um colega concluiu que a rotação falhou. Outro pediu para apagar a chave anterior. Antes de aprovar qualquer ação, separe os prazos que estão em jogo.

## Faça um inventário por consumidor

| Material | Quem precisa dele | O que muda quando trocamos |
| --- | --- | --- |
| Senha de Ana | Verificador de novos logins | A senha anterior deve deixar de validar |
| Cookie de sessão | Esquema de autenticação | Um bilhete já emitido pode continuar dentro do prazo |
| Anel de proteção | API que protege bilhetes e recibos | Leituras antigas ainda dependem de material anterior |
| Credencial do PostgreSQL | Conexões do serviço | Novas conexões precisam conseguir entrar durante a migração |

A palavra rotação costuma esconder quatro operações diferentes. A equipe pode estar tentando limitar a vida de um segredo, substituir uma credencial exposta, retirar uma sessão específica ou migrar dados antigos. Escreva o efeito esperado antes de escolher o comando.

## O leitor que chega depois

Abra `aulas/09/Program.cs`. A bancada obtém `IKeyManager` do contêiner de serviços. `GetAllKeys` mede o estado inicial. `CreateNewKey` acrescenta uma chave com ativação solicitada para agora e vencimento em noventa dias. No laboratório há um escritor por vez. Não há relógios de máquinas diferentes para coordenar.

```csharp
var anel = new DirectoryInfo("/chaves");
var segundo = DataProtectionProvider.Create(anel, o => o.SetApplicationName("Cofre.Lab"));
var acesso = segundo.CreateProtector("Cofre.Recibo.v1", id.ToString("N"));
```

O segundo provedor acaba de chegar. Ele abre o conteúdo que o primeiro protegeu antes da mudança. Depois produz outro envelope que o primeiro precisa abrir. A leitura nos dois sentidos controla uma hipótese enganosa. O primeiro processo poderia parecer saudável apenas por ter material antigo na memória. A segunda abertura consulta o anel compartilhado com o mesmo nome de aplicação e a mesma finalidade.

Pela [gestão de chaves do ASP.NET Core 10](https://learn.microsoft.com/en-us/aspnet/core/security/data-protection/implementation/key-management?view=aspnetcore-10.0), uma chave expirada pode continuar útil para abrir dados anteriores. Revogar altera a aceitação. Excluir pode tornar dados irrecuperáveis. Criar uma chave também não reescreve automaticamente os objetos guardados. A prova observa o aumento do anel e a leitura cruzada. Ela não identifica qual chave cada réplica usaria para todas as novas escritas durante uma propagação real.

## Uma senha nova e um bilhete antigo

Agora abra a nova versão de `Identidade.cs`. `Renovar` gera uma credencial nova e substitui o registro de verificação na conta fictícia. `Conferir` testa os dois segredos sem imprimi-los. Para evitar que o limite da aula anterior mascare o resultado, esta comparação usa diretamente o verificador. O caminho HTTP que vem depois reutiliza o cookie já emitido.

```bash
docker compose run --rm -T dev bash montar 09 aula
```

Pelo atalho, `./m aula 09` executa a mesma prova. Procure `OK 09 · anel ampliado, leitura cruzada e sessão anterior` e saída zero.

A antiga senha falha, a nova passa e o cookie anterior ainda permite ler o documento. Isso é coerente com bilhetes autossuficientes. Se a troca foi motivada por suspeita de uso indevido, trinta minutos podem ser demais. Uma alternativa é guardar uma versão da sessão por conta, incluí-la no bilhete e conferi-la na validação da identidade. Alterá-la invalida bilhetes antigos depois que a mudança chega ao verificador. Orce o custo da consulta e a duração de caches antes de prometer invalidação imediata.

`./m erro 09` exige duas chaves novas depois de uma única criação. A falha `regra rotacao` precisa aparecer sem apagar chave alguma. Repita `./m aula 09`. O anel pode crescer entre execuções. Por isso comparamos uma diferença, sem supor um total inicial fixo.

## Oficina de credenciais

Faça a prova da troca simétrica. A rotação de Ana não deve trocar o verificador de Bia. Adicione a linha abaixo logo após “senha renovada” em `Program.cs` da aula 09.

```csharp
Exigir(identidade.Conferir("bia", senhaBia), "conta preservada");
```

Esse controle é barato e tem outro significado. Os testes de Ana comparam dois instantes da mesma conta. O de Bia pergunta se o alcance da operação coincide com a decisão administrativa.

## O que fazer com o segredo do banco

A senha de `preparar` é gerada quando falta o arquivo no volume. O PostgreSQL usa o segredo inicial durante a criação da base. Editar o arquivo depois não implica mudar uma conta já criada. Para uma troca planejada, em um ambiente de operação separado, prepare uma segunda identidade com as permissões necessárias, distribua a nova referência ao serviço, valide uma conexão nova e uma operação representativa, deixe as antigas drenarem e só então retire a anterior. Revise conexões abertas e o plano de retorno. Esse roteiro não foi executado na bancada. Nenhuma senha real pertence a estes exercícios.

## O relógio de Ana

Preveja o que acontece às 9h31, sem renovação deslizante. Depois considere duas réplicas às 9h11. Uma reconhece o bilhete e outra pede login. Que comparação faria primeiro?

**Comentário.** Às 9h31 o prazo de trinta minutos do bilhete inicial passou. Esperamos 401 ao exigir autenticação. Esse é um raciocínio sobre configuração, sem avançar o relógio no teste. Às 9h11 compare o mesmo bilhete nas duas réplicas, mantendo horário, esquema, nome de aplicação e finalidade sob controle. Verifique se ambas enxergam o anel certo antes de forçar outra troca de senha. Quem preserva chaves precisa também provar que os objetos e seus registros ainda correspondem. É o chamado que chega no último plantão.

---

[Duas entregas para a última vaga](08%20-%20Duas%20entregas%20para%20a%20%C3%BAltima%20vaga.md) · [Sumário](Sum%C3%A1rio.md) · [Uma caixa a mais no inventário](10%20-%20Uma%20caixa%20a%20mais%20no%20invent%C3%A1rio.md)
