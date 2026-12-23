#!/usr/bin/env bash
# Uso editorial, com os fontes e o livro montados somente para leitura.
set -euo pipefail
cd /work
python3 scripts/etapas.py
bash scripts/testar-m.sh
work=$(mktemp -d)
trap 'rm -r -- "$work"' EXIT
for chapter in 01 02 02b 03 04 05 06 07 08 09 09b 10 11 12 13 14 15 16 17 18; do
    dir="$work/$chapter"
    python3 scripts/etapas.py "$chapter" "$dir"
    (
        cd "$dir"
        test -x ./m
        sh -n ./m
        dotnet build Circula.slnx -v:q -warnaserror
        case "$chapter" in
            01) dotnet run --no-build --project src/Circula.Cli | grep -F 'Circula — biblioteca de bairro' ;;
            02) dotnet run --file laboratorio/02a-inteiros.cs | grep -F 'sem checagem: 4'
                dotnet run --file laboratorio/02a-medidas.cs | grep -F 'Média: 3.5' ;;
            02b) dotnet run --file laboratorio/02b-texto.cs
                 status=0
                 dotnet run --no-build --project src/Circula.Cli -- abc || status=$?
                 test "$status" = 2 ;;
            03) dotnet run --file laboratorio/03-lacos.cs
                dotnet run --file laboratorio/03-parametros.cs
                dotnet run --no-build --project src/Circula.Cli -- 1 2 1 | grep -F 'Restam 0.' ;;
            04) dotnet run --file laboratorio/04-copia.cs
                dotnet run --no-build --project src/Circula.Cli | grep -F 'primeira devolução? True' ;;
            05) dotnet run --no-build --project src/Circula.Cli | grep -F 'nova enumeração: 2' ;;
            06) dotnet run --file laboratorio/06-leitura.cs
                dotnet run --file laboratorio/06-cancelamento.cs | grep -F 'cancelada.'
                dotnet run --no-build --project src/Circula.Cli -- entrada.txt | grep -F 'Importados: 2'
                printf 'A\n\n%0201d\n' 1 > lote-invalido.txt
                status=0
                dotnet run --no-build --project src/Circula.Cli -- lote-invalido.txt > saida 2> erro || status=$?
                test "$status" = 2 && test ! -s saida || exit 1
                grep -F 'Linha 3 inválida' erro
                printf 'Primeiro\nP\343o\n' > lote.txt
                status=0
                dotnet run --no-build --project src/Circula.Cli -- lote.txt > saida 2> erro || status=$?
                test "$status" = 2 && test ! -s saida || exit 1
                grep -Fx 'Sequência de bytes inválida para a codificação do arquivo.' erro
                printf 'Primeiro\nPão\n' > lote.txt
                dotnet run --no-build --project src/Circula.Cli -- lote.txt > saida
                printf 'Importados: 2\nPrimeiro\nPão\n' | diff - saida
                python3 - <<'PYTHON'
from pathlib import Path
import subprocess
import signal

cli = ['dotnet', 'src/Circula.Cli/bin/Debug/net10.0/Circula.Cli.dll']
pipe = subprocess.run(cli + ['/dev/stdin'], input='A', capture_output=True, text=True, timeout=20)
assert (pipe.returncode, pipe.stdout, pipe.stderr) == (
    2, '', 'Use um arquivo que permita voltar ao início.\n'), pipe

# O lote supera a capacidade do pipe. Só drenamos a saída depois de sinalizar.
Path('longo.txt').write_text('Biblioteca comunitária\n' * 100000)
with subprocess.Popen(cli + ['longo.txt'], stdout=subprocess.PIPE, stderr=subprocess.PIPE) as proc:
    try:
        assert proc.stdout.readline() == b'Importados: 100000\n'
        proc.send_signal(signal.SIGINT)
        out, err = proc.communicate(timeout=20)
        assert proc.returncode == 130 and out.count(b'\n') < 100000
        assert b'Importa' in err and b'cancelada.' in err
    finally:
        if proc.poll() is None:
            proc.kill()

def importar(dados, codigo, saida):
    Path('marcado.txt').write_bytes(dados)
    r = subprocess.run(['dotnet', 'src/Circula.Cli/bin/Debug/net10.0/Circula.Cli.dll',
                        'marcado.txt'], capture_output=True, text=True)
    assert (r.returncode, r.stdout) == (codigo, saida), r
    assert r.stderr == ('Sequência de bytes inválida para a codificação do arquivo.\n' if codigo else ''), r

importar(b'', 0, 'Importados: 0\n')
importar(b'A', 0, 'Importados: 1\nA\n')
for formato in ['utf-8-sig', 'utf-16-le', 'utf-16-be', 'utf-32-le', 'utf-32-be']:
    marca = '' if formato == 'utf-8-sig' else '\ufeff'
    dados = (marca + 'Primeiro\nPão📚').encode(formato)
    importar(dados[:-1], 2, '')
    importar(dados, 0, 'Importados: 2\nPrimeiro\nPão📚\n')
print('Lotes curtos e cinco assinaturas conferidos, inclusive truncamento.')
PYTHON
                ;;
            07|13|18) dotnet test Circula.slnx --no-build ;;
            17) dotnet run --file laboratorio/boxing.cs | grep -F 'Mesmo objeto: False'
                dotnet run --file laboratorio/csharp14.cs | grep -Fx '[infantil]' ;;
        esac
    )
    echo "Etapa $chapter OK"
done
