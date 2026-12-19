"""Reconstrói os arquivos ensinados sem executar o texto livre nem os terminais."""
from pathlib import Path
import re
import tarfile
import shlex
import sys

root = Path(__file__).resolve().parents[1]
book = Path("/pt-br")
allowed = [
    '.gitattributes .gitignore Reembolsos.slnx compose.yaml dev/Dockerfile global.json m src/Api/Api.csproj src/Api/Program.cs tests/Checks/BalcaoTests.cs tests/Checks/Cenario.cs tests/Checks/Checks.csproj',
    'src/Dominio/Despesa.cs src/Dominio/Dominio.csproj tests/Checks/DespesaTests.cs',
    'src/Aplicacao/Aplicacao.csproj src/Aplicacao/Solicitacoes/Solicitar.cs src/Infra/Infra.csproj src/Infra/Memoria.cs tests/Checks/SolicitarTests.cs',
    'tests/Checks/AcessoTests.cs',
    'src/Importacao/Importacao.csproj src/Importacao/Importar.cs tests/Checks/ImportarTests.cs',
    "'amostras/turno A.jsonl' src/Lote/Entrada.cs src/Lote/Lote.csproj tests/Checks/EntradaTests.cs",
    'src/Infra/Banco.cs src/Infra/Registro.cs tests/Checks/CanaisTests.cs',
    'tests/Checks/AuditoriaTests.cs',
    'tests/Checks/FalhaTests.cs',
    'src/Infra/Extrato.cs tests/Checks/ExtratoTests.cs',
    'src/Aplicacao/Comprovantes/Emitir.cs src/Infra/Pagamentos.cs src/Infra/Simples.cs tests/Checks/EmitirTests.cs',
    'src/Infra/DecimalBrasileiro.cs tests/Checks/FormatoTests.cs tests/Checks/MapaTests.cs',
    '.dockerignore Dockerfile compose.rede.yaml scripts/rede.sh tests/Checks/ContratoTests.cs',
]
files = re.compile(r'^\*\*Arquivo `([^`]+)`\*\*\n\n```\w+\n(.+?)^```$', re.M | re.S)
patches = re.compile(r'^\*\*Em `([^`]+)`, substitua\*\*\n\n```\w+\n(.+?)^```\n\n'
                     r'\*\*Por\*\*\n\n```\w+\n(.+?)^```$', re.M | re.S)


def reconstruct():
    current = {}
    for i, names in enumerate(allowed, 1):
        key = f'{i:02}'
        page, = book.glob(key + ' - *.md')
        text = page.read_text(encoding='utf-8')
        expected = set(shlex.split(names))
        blocks = files.findall(text)
        if len(blocks) != len(expected) or set(dict(blocks)) != expected:
            raise ValueError(f'Arquivos inesperados no capítulo {key}')
        current.update(blocks)
        edits = patches.findall(text)
        if len(edits) != text.count('`, substitua**'):
            raise ValueError(f'Confira as substituições do capítulo {key}')
        for name, old, new in edits:
            if name not in current or current[name].count(old) != 1:
                raise ValueError(f'Trecho ausente ou ambíguo em {key} / {name}')
            current[name] = current[name].replace(old, new)
        yield key, current.copy()


def write(path, data):
    path.mkdir(parents=True, exist_ok=False)
    for name, body in data.items():
        dest = path / name
        dest.parent.mkdir(exist_ok=True, parents=True)
        dest.write_text(body, encoding='utf-8')
        if name == 'm':
            dest.chmod(0o755)


if __name__ == '__main__':
    stages = dict(reconstruct())
    for name, data in stages['13'].items():
        if (root / name).read_text(encoding='utf-8') != data:
            raise ValueError('Referência diferente do livro em ' + name)
    for folder in ['src','tests']:
        for source in (root / folder).rglob('*.cs'):
            name = source.relative_to(root)
            if not {'bin', 'obj'}.intersection(name.parts) and name.as_posix() not in stages['13']:
                raise ValueError('Fonte sem capítulo em ' + str(name))
    print(len(stages['13']), 'arquivos conferidos com a referência.')
    for key in ('06', '10'):
        with tarfile.open(book / 'arquivos' / f'reembolsos-{key}.tar.gz') as tar:
            expected = {**stages[key], 'LICENSE-CODE.txt': (root / 'LICENSE-CODE.txt').read_text()}
            assert sorted(tar.getnames()) == sorted(expected), key
            for item in tar:
                assert item.isfile() and item.mode == (0o755 if item.name == 'm' else 0o644)
                if tar.extractfile(item).read().decode() != expected[item.name]:
                    raise ValueError('Retomada divergente em ' + key + ' / ' + item.name)
    if len(sys.argv) == 2:
        for key, data in stages.items():
            write(Path(sys.argv[1]) / key, data)
    else:
        raise SystemExit('Informe um diretório novo para as etapas.')
