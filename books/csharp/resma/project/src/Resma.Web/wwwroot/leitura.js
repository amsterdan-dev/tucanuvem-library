export const reais = n => (n / 100).toLocaleString("pt-BR", {style:"currency", currency:"BRL"})

export function linha(pai, tag, texto) {
  const no = document.createElement(tag)
  no.textContent = texto
  pai.append(no)
  return no
}

export function leitura(painel, dados) {
  painel.replaceChildren()
  if (dados.aviso) return linha(painel, "p", "Leitura incompleta. Confira a mensagem inteira.")
  if (!dados.itens.length) linha(painel, "p", "Nenhum produto identificado. Confira o pedido.")
  for (const {proposta: p, apoio} of dados.itens) {
    const item = linha(painel, "article", "")
    linha(item, "h3", p.descricao || "Produto a confirmar")
    const caixa = /\bcaixas?\b/i.test(apoio.trecho)
    const resma = /\bresmas?\b/i.test(apoio.trecho)
    if (apoio.inicio != null && caixa !== resma && p.unidade && p.unidade !== (caixa ? "caixa" : "resma"))
      linha(item, "strong", "Confira a unidade. A embalagem sugerida difere do trecho.")
    const partes = [
      p.quantidade == null ? "Quantidade a confirmar" : "Quantidade · " + p.quantidade,
      p.unidade ? "Unidade · " + p.unidade : "Unidade a confirmar"
    ]
    if (p.gramatura != null) partes.push("Gramatura · " + p.gramatura + " g/m²")
    if (p.conteudoInformado != null) partes.push("Conteúdo por embalagem · " + p.conteudoInformado)
    linha(item, "p", partes.join("\n"))
    if (apoio.inicio == null) {
      linha(item, "small", "Trecho ausente ou repetido. Releia a mensagem.")
    } else {
      linha(item, "q", apoio.trecho)
      const origem = apoio.mensagem > 1 ? "Mensagem " + apoio.mensagem : "Trecho do pedido"
      linha(item, "small", origem + " · " + apoio.papel)
    }
  }
  if (dados.perguntas.length) {
    linha(painel, "h3", "Perguntas para conferir")
    const lista = linha(painel, "ul", "")
    for (const pergunta of dados.perguntas) linha(lista, "li", pergunta)
  }
  linha(painel, "small", "Compare com o pedido original. A IA pode errar ou deixar itens de fora.")
}

export function politica(painel, dados) {
  painel.replaceChildren()
  if (dados.usada) {
    linha(painel, "h3", "Resumo da IA")
    linha(painel, "p", dados.usada.frase)
  }
  linha(painel, "strong", dados.aviso)
  if (dados.disponivel) {
    linha(painel, "h3", "Política original · " + dados.disponivel.id)
    linha(painel, "p", dados.disponivel.texto)
  }
}

export function historico(painel, dados) {
  painel.replaceChildren()
  const lista = linha(painel, "ol", "")
  for (const e of dados.eventos.toReversed()) {
    const evento = linha(lista, "li", "")
    linha(evento, "b", e.acao.replace(/^Sugestão .*? \/ itens-v1 /, "Sugestão da IA · "))
    linha(evento, "small", "Revisão " + e.revisao + " · " + (e.nome ?? "Usuário indisponível") +
      " · " + new Date(e.em).toLocaleString("pt-BR"))
  }
  if (dados.recibo) linha(painel, "strong", "Comprovante · " + reais(dados.recibo.total))
}

export function revisao(painel, d) {
  painel.replaceChildren()
  const f = d.foto
  linha(painel, "p", f.comprador + " · " + f.bairro + " · Revisão " + d.revisao)
  for (const {produto: p, linha: l} of f.conta.parcelas) {
    const parte = linha(painel, "article", "")
    linha(parte, "b", p.nome + " · " + p.codigo)
    linha(parte, "p", l.quantidade + " × " + p.unidade + (p.conteudo > 1 ? " com " + p.conteudo + (p.gramas ? " resmas" : " canetas") : "") +
      " · " + reais(p.preco) + " cada")
    linha(parte, "strong", reais(l.total))
  }
  linha(painel, "h3", "Total · " + reais(f.conta.total))
  linha(painel, "p", d.diferenca == null ? "Primeira revisão" :
    "Variação desde a última revisão · " + reais(d.diferenca))
  linha(painel, "p", f.prazo ? "Previsão de entrega · " +
    f.prazo.entrega.split("-").reverse().join("/") : "Retirada no balcão")
  linha(painel, "small", "A aprovação encerra a edição, sem enviar a proposta ou reservar estoque.")
}
