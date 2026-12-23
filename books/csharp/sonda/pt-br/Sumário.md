# Redes de computadores e HTTP para quem desenvolve APIs

- **Autora:** Tucanuvem
- **Edição:** 1ª edição, 17 de dezembro de 2026
- **Idioma:** Português do Brasil

> **Como esta edição foi feita.** Tucanuvem é a assinatura editorial. Usamos inteligência artificial na escrita e na revisão do texto, nos exemplos de código e na criação da capa. Os exercícios do projeto foram testados em Docker.
>
> Esta é uma publicação independente, sem vínculo, autorização, patrocínio ou aprovação da Microsoft ou dos demais titulares das marcas citadas.
>
> **Licenças.** Texto original de Amsterdan Vasconcelos, publicado pela Tucanuvem sob [CC BY-NC-ND 4.0](https://creativecommons.org/licenses/by-nc-nd/4.0/deed.pt-br). Código próprio dos exemplos e do projeto sob [licença MIT](https://tucanuvem.up.railway.app/codigo-mit.txt). Capas e ilustrações próprias têm direitos reservados. Materiais de terceiros seguem seus próprios termos. Veja [como compartilhar](https://tucanuvem.up.railway.app/termos).

Lia aponta a câmera do celular para o cartaz de uma feira de livros. O nome da feira aparece na tela. O título do livro, que ela queria mostrar a uma amiga, fica em branco. Como a página pôde abrir pela metade?

Vamos acompanhar duas viagens. A primeira traz a página. A segunda busca a ficha do livro 42. Em **Sonda**, você vai construir a feira e uma ferramenta em C# para observar o caminho entre o navegador e o programa que responde. No fim, precisará mostrar a Lia que o cartaz voltou a funcionar.

## Como estudar

Comece em uma pasta vazia. Tenha um editor de texto, um terminal Bash e Docker com Compose para contêineres Linux. A primeira montagem requer acesso à internet. O SDK .NET 10, o navegador de teste e as ferramentas de rede trabalham dentro dos contêineres. Saber ler métodos, condicionais, exceções e chamadas assíncronas em C# ajuda. Nenhum outro projeto da coleção precisa estar ligado.

- **Arquivo** indica o conteúdo completo de um arquivo novo. **Em …, substitua** e **Por** indicam uma troca exata. Crie as subpastas pelo editor e mantenha as mudanças das aulas anteriores.
- **Máquina A** e **Máquina B** são terminais na raiz do projeto. **dev** é um terminal dentro do contêiner. Use a forma longa antes de construir o atalho. Depois escolha uma delas. `./m dotnet` e `./m shell` continuam disponíveis para exploração.
- Faça sua previsão antes de rodar cada prova. Em uma cópia separada, provoque o defeito proposto, confira o motivo do erro, desfaça a mudança e repita. Feche cada investigação com uma evidência e algo que ainda não dá para concluir.
- Guarde uma cópia dos arquivos de cada aula aprovada fora da bancada, sem credenciais nem certificados gerados. Ao retomar um teste, confira qual serviço recebeu o pedido. Restaurar um arquivo no editor pode deixar um processo antigo atendendo até a reinicialização indicada na aula.
- Trabalhe apenas com a rede e os destinos fictícios do laboratório. Não exponha os serviços na internet nem forneça dados reais. O monitor, as rotas de inspeção e o servidor de nomes servem ao estudo local.

## Parte I · Antes de uma requisição existir

- [1. A página abriu. Cadê o livro?](01%20-%20A%20p%C3%A1gina%20abriu.%20Cad%C3%AA%20o%20livro.md) · Reconheça o pedido do documento e o da ficha no Chromium. Compare com o que o servidor recebeu.
- [2. Quem atende em localhost?](02%20-%20Quem%20atende%20em%20localhost.md) · Siga os endereços e as portas de uma chamada real entre dois processos.
- [3. O nome certo e o destino errado](03%20-%20O%20nome%20certo%20e%20o%20destino%20errado.md) · Compare uma resposta em cache com a zona da feira. Demonstre a diferença entre nome ausente e endereço antigo.
- [4. Uma leitura não é uma mensagem](04%20-%20Uma%20leitura%20n%C3%A3o%20%C3%A9%20uma%20mensagem.md) · Recupere mensagens em um fluxo de bytes e investigue o silêncio após um datagrama recebido.
- [5. A porta abriu e a resposta não veio](05%20-%20A%20porta%20abriu%20e%20a%20resposta%20n%C3%A3o%20veio.md) · Separe o custo de estabelecer uma conexão do tempo que o serviço leva para falar.

## Parte II · Transformar bytes em uma página

- [6. Quem está do outro lado?](06%20-%20Quem%20est%C3%A1%20do%20outro%20lado.md) · Diferencie falhas de cadeia e nome e negocie TLS com uma raiz exclusiva do laboratório.
- [7. Os bytes que faltaram](07%20-%20Os%20bytes%20que%20faltaram.md) · Monte uma requisição HTTP/1.1 em bytes e detecte um corpo truncado após o 200.
- [8. Posso enviar de novo?](08%20-%20Posso%20enviar%20de%20novo.md) · Repita POST, PUT, PATCH e DELETE e confira o que realmente mudou na lista.
- [9. Um erro com status 200](09%20-%20Um%20erro%20com%20status%20200.md) · Descubra quando um 200 esconde HTML e separe 404, 405, 406 e 415.
- [10. A resposta veio de onde?](10%20-%20A%20resposta%20veio%20de%20onde.md) · Correlacione seis visitas entre cliente, proxy e Kestrel, incluindo dois 404 de causas diferentes.

## Parte III · Medir e investigar

- [11. A ficha de ontem](11%20-%20A%20ficha%20de%20ontem.md) · Separe cache do navegador, cache compartilhado e revalidação por ETag.
- [12. Uma conexão para duas leituras](12%20-%20Uma%20conex%C3%A3o%20para%20duas%20leituras.md) · Demonstre a reutilização, a renovação e a multiplexação e reproduza uma troca HTTP/3 com o Caddy.
- [13. Funciona no curl e falha na tela](13%20-%20Funciona%20no%20curl%20e%20falha%20na%20tela.md) · Compare a trilha do navegador com a do servidor antes e depois do preflight.
- [14. Os relógios da Sonda](14%20-%20Os%20rel%C3%B3gios%20da%20Sonda.md) · Meça duas chamadas HTTPS reais, encontre a conexão reutilizada e preserve medições indisponíveis.
- [15. O plantão de abertura](15%20-%20O%20plant%C3%A3o%20de%20abertura.md) · Investigue uma URL sorteada, corrija uma configuração e demonstre a recuperação na mesma tela.
