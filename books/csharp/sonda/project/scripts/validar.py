"""Reconstrói blocos de arquivo. Nunca executa uma cerca de comandos do livro."""
import re
import shutil
import subprocess
import sys
import time
from contextlib import contextmanager
from pathlib import Path

raiz = Path('/work')
texto = Path('/pt-br')
tmp = Path('/tmp')
arquivos = {
    '01': {'dev/Dockerfile', 'compose.yaml', '.gitignore', 'Feira/Feira.csproj',
           'Feira/Program.cs', 'testes/tela.cjs', 'm'},
    '02': {'Feira/Program.cs', 'm', 'Sonda/Sonda.csproj', 'Sonda/Program.cs', 'Sonda/Pontas.cs'},
    '03': {'m', 'dns/feira.zone', 'dns/autoridade.conf', 'dns/resolvedor.conf', 'dns/prova.sh'},
    '04': {'m', 'Sonda/Program.cs', 'Sonda/Fluxo.cs', 'Sonda/Datagramas.cs'},
    '05': {'m', 'Sonda/Program.cs', 'Sonda/Conexao.cs', 'Sonda/Cenarios.cs'},
    '06': {'compose.yaml', 'Feira/Program.cs', 'm', 'Sonda/Program.cs', 'Feira/Certificados.cs', 'Sonda/Canal.cs'},
    '07': {'Feira/Program.cs', 'm', 'Sonda/Program.cs', 'Sonda/Bytes.cs'},
    '08': {'Feira/Program.cs', 'm', 'Feira/Interesses.cs', 'testes/metodos.cjs'},
    '09': {'Feira/Program.cs', 'm', 'Feira/FichasController.cs', 'testes/contrato.cjs'},
    '10': {'Feira/Program.cs', 'm', 'Feira/Passagens.cs', 'testes/borda.cjs', 'testes/proxy.cjs'},
    '11': {'Feira/Program.cs', 'm', 'Feira/Mural.cs', 'testes/cache.cjs'},
    '12': {'Feira/Program.cs', 'm', 'Sonda/Program.cs', 'Feira/Encontro.cs', 'Sonda/Versoes.cs',
           'scripts/http3.sh'},
    '13': {'Feira/Program.cs', 'm', 'Feira/Origens.cs', 'testes/cors.cjs'},
    '14': {'m', 'Sonda/Program.cs', 'Sonda/Rede.cs', 'Sonda/Relatorio.cs'},
    '15': {'Feira/Program.cs', 'm', 'Sonda/Program.cs', 'Feira/Plantao.cs', 'testes/plantao.cjs'},
}
bloco = re.compile(
    r'^\*\*(Arquivo|Em) `([^`\n]+)`(, substitua)?\*\*\n\n'
    r'```\w+\n(.*?)\n```$'
    r'(?:\n\n\*\*Por\*\*\n\n```\w+\n(.*?)\n```$)?', re.M | re.S)


def montar(pasta, etapa):
    aula, = texto.glob(etapa + ' - *.md')
    lidos = set()
    for modo, nome, marca, antes, depois in bloco.findall(aula.read_text()):
        if nome not in arquivos[etapa]:
            raise ValueError(f'{etapa}: arquivo inesperado {nome}')
        alvo = pasta / nome
        if modo == 'Arquivo' and not marca and not depois and not alvo.exists():
            alvo.parent.mkdir(parents=True, exist_ok=True)
            alvo.write_text(antes + '\n')
        elif modo == 'Em' and marca and depois and alvo.is_file():
            trocar(alvo, antes, depois)
        else:
            raise ValueError(f'{etapa}: instrução ambígua em {nome}')
        lidos.add(nome)
    if lidos != arquivos[etapa]:
        raise ValueError(f'{etapa}: blocos ausentes {arquivos[etapa] - lidos}')
    (pasta / 'm').chmod(0o755)


def trocar(alvo, antes, depois):
    fonte = alvo.read_text()
    if fonte.count(antes) != 1:
        raise ValueError(f'Trecho ausente ou ambíguo em {alvo}: {antes}')
    alvo.write_text(fonte.replace(antes, depois))


def executar(pasta, *args, codigo=0, sinal=''):
    p = subprocess.run(args, cwd=pasta, text=True, stdout=subprocess.PIPE,
                       stderr=subprocess.STDOUT, timeout=100)
    if p.returncode != codigo or sinal not in p.stdout:
        raise RuntimeError(f'{args}: esperado {codigo} e {sinal!r}, obtido {p.returncode}\n{p.stdout[-2300:]}')
    return p.stdout


def aguardar(condicao):
    for _ in range(200):
        if condicao():
            return
        time.sleep(.1)
    log = tmp / 'feira.log'
    raise TimeoutError(log.read_text()[-1500:] if log.exists() else 'Verifique o serviço feira')


@contextmanager
def servir(pasta):
    saida = tmp / 'binario'
    if saida.exists():
        shutil.rmtree(saida)
    executar(pasta, 'dotnet', 'publish', 'Feira', '-o', str(saida), '-warnaserror')
    pedido, ativo = tmp / 'iniciar', tmp / 'ativo'
    pedido.touch()
    try:
        aguardar(ativo.exists)
        aguardar(lambda: subprocess.run(
            ['curl', '--noproxy', '*', '-fs', '--max-time', '1', 'http://feira:8080/livros/42'],
            stdout=subprocess.DEVNULL).returncode == 0)
        yield
    finally:
        pedido.unlink()
        aguardar(lambda: not ativo.exists())


def investigar(pasta, etapa):
    def exigir(saida, *sinais):
        for sinal in sinais:
            if sinal not in saida:
                raise ValueError(f'{etapa}: faltou {sinal!r} em {saida[-1350:]}')

    def cli(*args, rc=0):
        return executar(pasta, 'dotnet', 'Sonda/bin/Debug/net10.0/Sonda.dll', *args, codigo=rc)

    def node(arquivo, *args):
        return executar(pasta, 'node', 'testes/' + arquivo + '.cjs', *args)

    def agora(numero):
        return etapa in (numero, '15')

    if agora('06'):
        exigir(cli('tls', 'cadeia', rc=22), 'RemoteCertificateChainErrors')
        exigir(cli('tls', 'nome', rc=21), 'RemoteCertificateNameMismatch')
        exigir(cli('tls', 'ok'), 'TLS aceito', 'ALPN=h2')
        print('06: emissor e nome recusados, negociação h2 recuperada')
    if agora('07'):
        exigir(cli('bytes', 'corte', rc=23), 'Cabeçalhos 200 recebidos', 'Corpo interrompido')
        exigir(cli('bytes', 'ok'), 'HTTP/1.1 200', 'Content-Length: 6', '4 unidades UTF-16, 6 bytes')
        print('07: truncamento após 200 detectado, seis octetos íntegros')
    if agora('08'):
        exigir(node('metodos'), 'dois interesses', 'DELETE 204/404, saldo 0')
        print('08: endereço do POST, substituição por PUT, repetição e saldo final conferidos')
    if agora('09'):
        exigir(node('contrato'), '302 seguido de 200 HTML recusado', '404 405 406 415 conferidos')
        print('09: tipo e estrutura recusados, contrato recuperado')
    if agora('10'):
        exigir(node('proxy'), 'local 404 chegou=false', 'ausente 404 chegou=true',
               'corte 502 chegou=true', 'espera 504 chegou=true', 'retorno 200 chegou=true')
        print('10: seis visitas correlacionadas, interrupção e prazo diferenciados')
    if agora('11'):
        exigir(node('cache'), 'Chromium reutilizou', '200 → 304 → 200', 'cópia antiga substituída')
        print('11: cache privado, compartilhado, variantes e revalidação')
    if agora('12'):
        saida = cli('versoes')
        exigir(saida, 'Pedido isolado recebeu 409',
               'HTTP/1.1 reutilizado e renovado, HTTP/2 com dois pedidos em voo')
        if saida.count('conexão=') != 7:
            raise ValueError('12: esperava sete observações no Kestrel')
        print('12: conexão renovada, reutilizada e multiplexada')
    if agora('13'):
        exigir(node('cors'), '8082 GET Sem leitura', '8082 OPTIONS Sem leitura',
               '8081 OPTIONS+GET A terceira margem', '8080 GET A terceira margem')
        print('13: quatro trilhas CORS no Chromium')
    if agora('14'):
        base = 'https://feira:8443/api/livros/'
        exigir(cli('probe', base + '43', rc=24), 'HTTP/2.0 404')
        relatorio = cli('probe', base + '42')
        visitas = re.split(r'(?m)^Visita ', relatorio)[1:]
        if len(visitas) != 2:
            raise ValueError('14: esperava duas visitas')
        conexoes = []
        for n, (visita, uso) in enumerate(zip(visitas, ('nova', 'reutilizada')), 1):
            if not visita.startswith(f'{n} {base}42 IP='):
                raise ValueError(f'14: confira o destino da visita {n}')
            dados = re.search(r'IP=(\S+)\nConexão (\d+) ' + uso + r'\n', visita)
            if not dados or dados[1] == 'indisponível':
                raise ValueError(f'14: conexão ou IP ausente na visita {n}')
            conexoes.append(dados.groups())
            exigir(visita, 'HTTP/2.0 200 ', 'Até cabeçalhos ', 'Total ', ', 38 bytes')
            for fase in ('DNS', 'TCP', 'TLS'):
                exigir(visita, fase + (' [' if n == 1 else ' dispensado pelo pool'))
        exigir(visitas[0], 'TLS negociado')
        if conexoes[0] != conexoes[1]:
            raise ValueError('14: o IP e o identificador precisam se repetir')
        print('14: fases da primeira conexão, reuso, corpo e 404')
    if etapa == '15':
        exigir(node('plantao', 'prova'), 'Recuperado: livro', 'Recuperado: rota', 'Recuperado: porta')
        plantao = pasta / 'testes/plantao.cjs'
        salvo = plantao.read_bytes()
        try:
            marca = 'assert.equal(await estado.isVisible()'
            trocar(plantao, marca, 'await estado.evaluate(e => e.hidden = true)\n        ' + marca)
            executar(pasta, 'node', 'testes/plantao.cjs', 'prova',
                     codigo=1, sinal='o parágrafo está oculto')
        finally:
            plantao.write_bytes(salvo)
        exigir(node('plantao', 'prova'), 'Recuperado: livro', 'Recuperado: rota', 'Recuperado: porta')
        print('15: três incidentes, parágrafo oculto detectado e recuperação visível')


def provar(pasta, etapa):
    executar(pasta, 'bash', '-n', 'm')
    if etapa >= '12':
        executar(pasta, 'bash', '-n', 'scripts/http3.sh')
    executar(pasta, './m', 'help', sinal='dotnet')
    executar(pasta, './m', 'ausente', codigo=2, sinal='Comando desconhecido')
    with servir(pasta):
        print(executar(pasta, 'node', 'testes/tela.cjs', sinal='Ficha indisponível (404)').strip())
        executar(pasta, 'curl', '--noproxy', '*', '-fsS', 'http://feira:8080/api/livros/43', codigo=22, sinal='404')
        if etapa >= '02':
            executar(pasta, 'curl', '--noproxy', '*', '-fsS', '--max-time', '3',
                     'http://127.0.0.1:8080/conexao', codigo=7, sinal='port 8080')
            executar(pasta, 'dotnet', 'build', 'Sonda', '-warnaserror')
            print(executar(pasta, 'dotnet', 'run', '--no-build', '--project', 'Sonda',
                           '--', 'pontas', sinal='HTTP pediu feira:8080').strip())
        if etapa >= '06':
            investigar(pasta, etapa)
        if etapa == '03':
            saida = executar(pasta, 'bash', 'dns/prova.sh', sinal='nova ainda NXDOMAIN')
            for trecho in ['status: NOERROR', 'status: NXDOMAIN', 'ANSWER: 0',
                           'curl: (7)', 'Cache novo', '"id":42']:
                if trecho not in saida:
                    raise ValueError(f'03: não demonstrou {trecho}')
            print('03: cache positivo e negativo, recusa e recuperação da ficha 42')
        if etapa == '05':
            cmd = ['dotnet', 'run', '--no-build', '--project', 'Sonda', '--', 'tcp']
            for modo, rc, mensagem in [
                ('feira', 0, 'TCP conectado'),
                ('recusada', 10, 'TCP recusado'),
                ('silencio', 12, 'Prazo na leitura da saudação'),
                ('fim', 13, 'Fim sem saudação'),
                ('pronta', 0, 'Primeiro byte 2A')
            ]:
                r = executar(pasta, *cmd, modo, codigo=rc, sinal=mensagem)
                if modo in {'silencio', 'fim', 'pronta'}:
                    if 'Servidor aceitou' not in r or 'TCP conectado' not in r:
                        raise ValueError(f'05: faltou confirmar a conexão em {modo}')
                if modo == 'recusada' and 'TCP conectado' in r:
                    raise ValueError('05: recusa classificada como conexão')
                print(f'05: {modo} → {rc} ({mensagem})')
    if etapa == '05':
        emissor = pasta / 'Sonda/Cenarios.cs'
        trocar(emissor, '0x2A', '0x2B')
        executar(pasta, 'dotnet', 'run', '--project', 'Sonda', '--', 'tcp', 'pronta',
                 codigo=14, sinal='Primeiro byte 2B')
        trocar(emissor, '0x2B', '0x2A')
        executar(pasta, 'dotnet', 'run', '--project', 'Sonda', '--', 'tcp', 'pronta',
                 sinal='Primeiro byte 2A')
        print('05: byte inválido detectado (14), restaurado e conferido')
    if etapa in ('08', '09', '11'):
        # Cada desvio viola uma só regra. Exija o sintoma correto e a recuperação.
        casos = {
            '08': ('Feira/Interesses.cs', 'Aviso([property: JsonRequired] bool Avisar)',
                   'Aviso(bool Avisar)', 'metodos', ['PATCH', '204', '400'], 'Omissão recusada'),
            '09': ('testes/contrato.cjs', 'livro?.id !== 42 || ', '',
                   'contrato', ['Missing expected rejection'], 'contrato recuperado'),
            '11': ('Feira/Mural.cs', '{idioma}-{versao}', '{versao}',
                   'cache', ['304', '200'], 'cópia antiga substituída')
        }
        nome, original, desvio, teste, sinais, recuperado = casos[etapa]
        alvo = pasta / nome
        salvo = alvo.read_bytes()
        comando = ['node', f'testes/{teste}.cjs']
        try:
            trocar(alvo, original, desvio)
            with servir(pasta):
                resultado = executar(pasta, *comando, codigo=1, sinal='ERR_ASSERTION')
                if not all(s in resultado for s in sinais):
                    raise ValueError(f'{etapa}: falha inesperada na contraprova')
        finally:
            alvo.write_bytes(salvo)
        with servir(pasta):
            executar(pasta, *comando, sinal=recuperado)
        print(etapa, 'desvio detectado e versão original recuperada')
    if etapa == '09':
        host = pasta / 'Feira/Program.cs'
        salvo = host.read_bytes()
        try:
            trocar(host, 'RespectRequiredConstructorParameters = true',
                   'RespectRequiredConstructorParameters = false')
            with servir(pasta):
                erro = executar(pasta, 'node', 'testes/contrato.cjs', codigo=1,
                                sinal='identificador ausente ou duplicado')
                if not all(t in erro for t in ['404', '400', 'ERR_ASSERTION']):
                    raise ValueError('09: falha inesperada ao omitir o identificador')
        finally:
            host.write_bytes(salvo)
        with servir(pasta):
            executar(pasta, 'node', 'testes/contrato.cjs', sinal='entrada ambígua 400')
        print('09: omissão confundida com ficha ausente, depois recusada')
    if etapa == '01':
        programa = pasta / 'Feira/Program.cs'
        trocar(programa, 'fetch("/api/livros/{{id}}")', 'fetch("/api/livros/43")')
        with servir(pasta):
            executar(pasta, 'node', 'testes/tela.cjs', codigo=1, sinal='par documento/ficha')
        trocar(programa, 'fetch("/api/livros/43")', 'fetch("/api/livros/{{id}}")')
        with servir(pasta):
            executar(pasta, 'node', 'testes/tela.cjs', sinal='A terceira margem')
        print('01: identificador trocado detectado e restaurado')

    if etapa == '02':
        print('02: a chamada por loopback falhou apenas no cliente isolado')

    if etapa in ('04', '05', '15'):
        cmd = ['dotnet', 'run', '--no-build', '--project', 'Sonda', '--', 'eco']
        executar(pasta, *cmd, 'curto', codigo=1, sinal='Linhas incompletas')
        fluxo = executar(pasta, *cmd, 'tcp', sinal='TCP recebeu Ação e 42, eco íntegro')
        if fluxo.count('TCP leu ') < 5:
            raise ValueError('04: esperava pelo menos cinco leituras')
        udp = executar(pasta, *cmd, 'udp', sinal='UDP sem eco 2 dentro do prazo')
        for trecho in ['UDP eco 1:abriu', 'Simulador suprimiu a resposta 2', 'UDP eco 3:fechou']:
            if trecho not in udp:
                raise ValueError(f'04: falta {trecho}')
        print('04: corte detectado, UTF-8 recomposto, datagramas 1 e 3 confirmados')


def main():
    recuperar = sys.argv[1:]
    if recuperar and (len(recuperar) != 1 or recuperar[0] not in arquivos):
        raise SystemExit('Informe uma etapa disponível com dois algarismos')
    if not recuperar and len(list(texto.glob('[0-9][0-9] - *.md'))) != len(arquivos):
        raise ValueError('Atualize o roteiro de reconstrução para a quantidade de capítulos')
    pasta = tmp / 'montagem'
    pasta.mkdir()
    for etapa in arquivos:
        print('Capítulo', etapa, flush=True)
        montar(pasta, etapa)
        if recuperar:
            if etapa == recuperar[0]:
                shutil.copytree(pasta, raiz / 'etapas' / etapa)
                return
        else:
            provar(pasta, etapa)
    for nome in sorted(set.union(*arquivos.values())):
        if (pasta / nome).read_bytes() != (raiz / nome).read_bytes():
            raise ValueError(f'Divergência entre aula e referência em {nome}')
    print('Arquivos do leitor idênticos aos da referência')


if __name__ == '__main__':
    main()
