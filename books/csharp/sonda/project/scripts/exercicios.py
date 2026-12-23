"""Ensaio complementar dentro de dev, com feira resolvida para o loopback."""
import os
import signal
import subprocess
import tempfile
from pathlib import Path

from validar import montar, trocar, executar, aguardar

# Arquivo, trecho, substituição, argumentos, diagnóstico do desvio e da recuperação.
casos = {
    '06': ('Feira/Certificados.cs', 'nomes.AddDnsName("feira.test");', '',
           ['tls', 'ok'], ['RemoteCertificateNameMismatch'], 'TLS aceito'),
    '07': ('Sonda/Bytes.cs', 'Content-Length: 6', 'Content-Length: 1',
           ['bytes', 'corte'], ['Cabeçalhos 200 recebidos'], 'Corpo interrompido'),
    '08': ('Feira/Interesses.cs', 'itens.TryAdd(chave, pedido)', 'itens.TryAdd(Guid.NewGuid(), pedido)',
           ['metodos'], ['ERR_ASSERTION', 'GET', '404', '200'], 'saldo 0'),
    '09': ('Feira/Program.cs', 'ReturnHttpNotAcceptable = true', 'ReturnHttpNotAcceptable = false',
           ['contrato'], ['ERR_ASSERTION', '200', '406'], 'contrato recuperado'),
    '10': ('testes/borda.cjs', '["content-type", "x-origem"]', '["content-type"]',
           ['proxy'], ['ERR_ASSERTION', 'false', 'true'], 'retorno 200 chegou=true'),
    '11': ('Feira/Mural.cs', '{idioma}-{versao}', '{idioma}-1',
           ['cache'], ['ERR_ASSERTION', '304', '200'], 'cópia antiga substituída'),
    '12': ('Sonda/Versoes.cs', 'Task.WhenAll(Ver(dois, rota), Ver(dois, rota))',
           'Task.FromResult(new[] { await Ver(dois, rota), await Ver(dois, rota) })',
           ['versoes'], ['HttpRequestException', '409'], 'pedidos em voo'),
    '13': ('Feira/Origens.cs', 'WithOrigins("http://feira:8081")', 'WithOrigins("http://feira:8082")',
           ['cors'], ['ERR_ASSERTION', '8082 GET A terceira margem', 'Sem leitura'], '8081 OPTIONS+GET'),
    '14': ('Sonda/Rede.cs', '"System.Net.NameResolution" or ', '',
           ['probe', 'https://feira:8443/api/livros/42'],
           ['DNS indisponível', 'DNS dispensado pelo pool'], 'DNS [')
}


def rodar(pasta, etapa, alterado):
    _, _, _, args, sinais, recuperacao = casos[etapa]
    executar(pasta, 'dotnet', 'build', 'Feira', '-warnaserror')
    if args[0] in {'tls', 'bytes', 'versoes', 'probe'}:
        executar(pasta, 'dotnet', 'build', 'Sonda', '-warnaserror')
        cmd = ['dotnet', 'Sonda/bin/Debug/net10.0/Sonda.dll', *args]
    else:
        cmd = ['node', 'testes/' + args[0] + '.cjs']
    origem = subprocess.Popen(['dotnet', 'Feira/bin/Debug/net10.0/Feira.dll'],
                              cwd=pasta, stdout=subprocess.DEVNULL)
    try:
        aguardar(lambda: subprocess.run(
            ['curl', '--noproxy', '*', '-fs', '--max-time', '1', 'http://feira:8080/livros/42'],
            stdout=subprocess.DEVNULL).returncode == 0)
        resultado = subprocess.run(cmd, cwd=pasta, stdout=subprocess.PIPE,
                                   stderr=subprocess.STDOUT, text=True, timeout=60)
        # No Linux, o .NET encerra o processo com SIGABRT na exceção não tratada.
        falhas = {'06': 21, '12': -signal.SIGABRT, '14': 0}
        codigo = falhas.get(etapa, 1) if alterado else (23 if etapa == '07' else 0)
        esperados = sinais if alterado else [recuperacao]
        if resultado.returncode != codigo or not all(t in resultado.stdout for t in esperados):
            raise RuntimeError(f'{etapa} retorno {resultado.returncode}, esperado {codigo} '
                               f'com {esperados}: {resultado.stdout[-1200:]}')
    finally:
        origem.terminate()
        origem.wait(timeout=15)


def main():
    with tempfile.TemporaryDirectory() as local:
        pasta = Path(local)
        os.environ['SONDA_CACHE'] = str(pasta / '.cache')
        for i in range(1, 15):
            etapa = f'{i:02}'
            montar(pasta, etapa)
            if etapa not in casos:
                continue
            nome, antes, depois, *_ = casos[etapa]
            arquivo = pasta / nome
            original = arquivo.read_bytes()
            trocar(arquivo, antes, depois)
            rodar(pasta, etapa, True)
            arquivo.write_bytes(original)
            rodar(pasta, etapa, False)
            print(etapa, 'desvio confirmado e original recuperado', flush=True)


if __name__ == '__main__':
    main()
