"""Interpreta os blocos de arquivo revisados. Nunca executa comandos do texto."""
import hashlib
import json
import os
from pathlib import Path, PurePosixPath
import re
import sys
import tarfile
from avisos import aviso, conferir, NOME

book = sys.argv[1]
source = Path('/livro/pt-br')
out = Path('/etapas')
project = {}
manifest = {}
licenca = aviso(book, source.parent)
for pacote in (source / 'arquivos').glob('*.tar.gz'):
    conferir(pacote, licenca)


def write(name, data):
    path = PurePosixPath(name)
    if path.is_absolute() or '..' in path.parts or not path.parts:
        raise ValueError(f'Caminho inválido {name}')
    project[str(path)] = data.encode() if isinstance(data, str) else data


def change(name, before, after):
    content = project[name].decode()
    if content.count(before) != 1:
        raise ValueError(f'Trecho ambíguo em {name}')
    write(name, content.replace(before, after))


def archive(ch, text, package=None):
    if package is None:
        package, = (source / 'arquivos').glob(f'*-capitulo-{ch:02}*.tar.gz')
    if f'arquivos/{package.name})' not in text:
        raise ValueError(f'Falta o link do anexo em {ch}')
    manifest[package.name] = hashlib.sha256(package.read_bytes()).hexdigest()
    seen = set()
    size = 0
    with tarfile.open(package, 'r:gz') as tar:
        for member in tar:
            if member.isdir():
                continue
            name = str(PurePosixPath(member.name))
            size += member.size
            if not member.isfile() or member.linkname or name in seen or size > 16_000_000:
                raise ValueError(f'Entrada inválida em {package.name}')
            seen.add(name)
            write(name, tar.extractfile(member).read())
    if not seen:
        raise ValueError('Anexo vazio')


def commands(blocks, title):
    # Blocos adicionais do roteiro. Não interprete comandos de terminal.
    originals = []
    for block in blocks:
        label = re.search(rf'^# {title} · (.*)$', block, re.M)
        if not label:
            originals.append(block)
        elif label[1] == 'comando':
            change('m', '  *) echo', block + '  *) echo')
        elif label[1] in ('m', 'scripts/local-key.sh'):
            write(label[1], block)
        elif label[1] != 'exercício':
            raise ValueError('Bloco de comando desconhecido')
    return originals


def shop(ch, blocks):
    api = 'src/Shop.Api/'
    cs = api + 'Shop.Api.csproj'
    main = api + 'Program.cs'
    props = 'Directory.Packages.props'
    web = 'apps/storefront/'
    files = {
        1: (2, [main, cs, 'Directory.Build.props', 'Shop.slnx', 'global.json', props,
                api + 'packages.lock.json', 'Dockerfile.api', '.dockerignore', 'compose.yaml', 'compose.dev.yaml']),
        3: (1, ['src/Shop.Domain/Shop.Domain.csproj', 'src/Shop.Domain/Catalog/Product.cs',
                'tests/Shop.Tests/ProductTests.cs', 'tests/Shop.Tests/Shop.Tests.csproj', props,
                None, cs, 'Shop.slnx', main]),
        4: (1, [cs, props, api + 'Persistence/ShopDb.cs', api + 'Persistence/DatabaseHealth.cs',
                api + 'Persistence/DatabaseTasks.cs', main, '.config/dotnet-tools.json',
                None, '.gitignore', 'compose.yaml', 'scripts/setup-local.sh']),
        5: (1, [api + 'Catalog/CatalogEndpoints.cs', api + 'HttpErrors.cs', main]),
        6: (0, [props, cs, main, None, 'package.json', web + 'package.json', web + 'tsconfig.json',
                None, web + 'orval.config.ts', web + 'src/api/http.ts']),
        7: (1, [web + name for name in ('vite.config.ts', 'src/router.tsx', 'src/start.ts',
                'src/routes/__root.tsx', 'src/api/backend.server.ts', 'src/api/queries.ts',
                'src/components/CatalogGrid.tsx', 'src/routes/index.tsx', 'src/styles.css')]
                + [None, 'Dockerfile.storefront', 'compose.yaml', 'compose.dev.yaml']),
        8: (0, [web + 'src/' + name for name in ('api/catalog-input.ts', 'api/queries.ts',
                'components/CatalogGrid.tsx', 'routes/index.tsx', 'routes/produto.$productId.tsx',
                'routes/catalog.css')] + [None, None, 'compose.browser.yaml', 'playwright.config.ts',
                                          'tests/e2e/catalog.spec.ts']),
    }
    offset, names = files.get(ch, (0, []))
    for index, name in enumerate(names, offset):
        if name:
            write(name, blocks[index])
    if ch == 3:
        test = 'tests/Shop.Tests/ProductTests.cs'
        write(test, project[test].decode().rstrip().removesuffix('}') + blocks[12] + '}\n')
    if ch == 6:
        if web + 'orval.config.ts' not in project or 'orval.config.ts' in project:
            raise ValueError('A configuração do Orval deve ficar em apps/storefront')
        probe, = [b for b in blocks if 'function readFirstPage()' in b]
        write('.prova/catalog-probe.ts', probe)
        write('.gitignore', project['.gitignore'] + blocks[7].encode())


def meetings(ch, blocks):
    # Equivalentes aos templates dotnet new e às adições de referências do texto.
    api = 'src/MyMeetings.Api/'
    db = 'src/MyMeetings.DatabaseMigrator/'
    prefix = 'src/Modules/Meetings/MyMeetings.Meetings.'
    app = 'Application'
    infra = 'Infrastructure'
    program = api + 'Program.cs'

    def csproj(path, packages='', refs=(), extra='', sdk='', kind='Library'):
        name = path.split('/')[-1]
        content = f"""<Project Sdk="Microsoft.NET.Sdk{sdk}">
<PropertyGroup><TargetFramework>net10.0</TargetFramework><OutputType>{kind}</OutputType>
<ImplicitUsings>enable</ImplicitUsings><Nullable>enable</Nullable></PropertyGroup><ItemGroup>"""
        for package in packages.split():
            key, version = package.split('@')
            content += f'<PackageReference Include="{key}" Version="{version}" />'
        for ref in refs:
            target = f'{prefix}{ref}/MyMeetings.Meetings.{ref}.csproj'
            content += f'<ProjectReference Include="{os.path.relpath(target, path)}" />'
        write(f'{path}/{name}.csproj', content + '</ItemGroup>' + extra + '</Project>\n')

    if ch == 1:
        for index, name in enumerate(['global.json', None, db + 'Migrations/001_create_module_schemas.sql',
                                      None, db + 'Program.cs', program, api + 'DatabaseReadinessCheck.cs',
                                      'Dockerfile', 'compose.yaml'], 1):
            if name:
                write(name, blocks[index])
        for name in ('.gitignore', '.dockerignore'):
            end = name[1:].upper()
            fragment, = re.findall(rf"^cat > {re.escape(name)} <<'{end}'\n(.*?)^{end}$", blocks[2], re.M | re.S)
            write(name, fragment)
        csproj(db[:-1], 'Npgsql@10.0.4 dbup-postgresql@7.0.1', extra=blocks[4], kind='Exe')
        csproj(api[:-1], 'Npgsql@10.0.4', sdk='.Web', kind='Exe')
    if ch == 4:
        csproj(prefix + app)
        csproj(prefix + infra, 'Autofac@9.3.5', [app])
        csproj(api[:-1], 'Npgsql@10.0.4 Autofac.Extensions.DependencyInjection@11.0.3',
               [app, infra], sdk='.Web', kind='Exe')
        write(program, blocks[6])
        write('Dockerfile', re.sub(r'COPY global.json.*?RUN dotnet restore[^\n]*\n', blocks[7],
                                    project['Dockerfile'].decode(), flags=re.S))
    if ch == 5:
        csproj(prefix + 'Domain')
        change('Dockerfile', 'RUN dotnet restore MyMeetings.slnx -p:NuGetAuditMode=all\n', blocks[3])
        write('tests/MyMeetings.Meetings.Domain.Tests/MyMeetings.Meetings.Domain.Tests.csproj', blocks[1])
    if ch == 6:
        csproj(prefix + app, refs=['Domain'])
        change('Dockerfile', 'RUN dotnet restore src/MyMeetings.Api',
               blocks[13] + 'RUN dotnet restore src/MyMeetings.Api')
    if ch == 7:
        csproj(prefix + app, 'MediatR@12.5.0', ['Domain'])
        csproj(prefix + infra, 'Autofac@9.3.5 FluentValidation@12.2.0 Microsoft.Extensions.Logging.Abstractions@10.0.16',
               [app], blocks[17])
        write(program, blocks[12].encode() + project[program])
        change(program, 'var app = builder.Build();', blocks[13] + 'var app = builder.Build();')
        write('tests/MyMeetings.Meetings.Infrastructure.Tests/MyMeetings.Meetings.Infrastructure.Tests.csproj', blocks[18])
    classes = {4: range(1, 6), 5: range(4, 10), 6: range(1, 13), 7: [*range(1, 12), 14, 15, 19]}
    for index in classes.get(ch, []):
        code = blocks[index]
        ns = re.search(r'namespace ([\w.]+);', code)[1]
        name = re.search(r'(?:class|enum|record(?: struct)?|interface) (\w+)', code)[1]
        if ns.endswith('.Tests'):
            folder = 'tests/' + ns
        elif ns.startswith('MyMeetings.Api.'):
            folder = api + 'Modules/Meetings'
        else:
            folder = prefix + ns.removeprefix('MyMeetings.Meetings.').replace('.', '/')
        write(folder + '/' + name + '.cs', code)
    entries = ''.join(f'<Project Path="{p}" />\n' for p in sorted(project) if p.endswith('.csproj'))
    write('MyMeetings.slnx', f'<Solution>\n{entries}</Solution>\n')


first, last, prepare = {'mymeetings': (8, 26, meetings), 'eshop-on-web': (9, 25, shop)}[book]
for ch in range(1, last + 1):
    chapter, = source.glob(f'{ch:02} -*.md')
    text = chapter.read_text()
    blocks = re.findall(r'^```[^\n]*\n(.*?)^```', text, re.S | re.M)
    manifest[chapter.name] = hashlib.sha256(json.dumps(blocks).encode()).hexdigest()
    previous = project.copy()
    if book == 'eshop-on-web':
        blocks = commands(blocks, 'Balcão')
        if ch == 7:
            archive(ch, text, source / 'arquivos/balcao-catalogo.tar.gz')
    else:
        blocks = commands(blocks, 'Encontros')
    if ch < first:
        prepare(ch, blocks)
    else:
        archive(ch, text)
        if book == 'eshop-on-web' and ch == 17:
            test, = [b for b in blocks if 'class HoldBoundaryTests' in b]
            write('.prova/HoldBoundaryTests.cs', test)
    if book == 'mymeetings' and ch == 7:
        # Primeiro ponto de retomada, antes dos anexos incrementais.
        write(NOME, licenca)
    # Só as alterações. Preserve arquivos gerados em capítulos anteriores.
    folder = out / f'{ch:02}'
    folder.mkdir()
    for name, data in project.items():
        if previous.get(name) != data:
            target = folder / name
            target.parent.mkdir(parents=True, exist_ok=True)
            target.write_bytes(data)
            if name == 'm':
                target.chmod(0o755)
    if book == 'mymeetings' and ch in (7, 14, 20):
        name = f'encontros-retomada-{ch:02}.tar.gz'
        if f'arquivos/{name})' not in (source / 'Sumário.md').read_text():
            raise ValueError('Retomada ausente no sumário')
        package = source / 'arquivos' / name
        if '--montar' in sys.argv:
            import gzip
            import io
            with package.open('wb') as file, gzip.GzipFile(fileobj=file, filename='', mode='wb', mtime=0) as gz:
                with tarfile.open(fileobj=gz, mode='w') as tar:
                    for path, data in sorted(project.items()):
                        info = tarfile.TarInfo(path)
                        info.size = len(data)
                        info.mode = 0o755 if path == 'm' else 0o644
                        tar.addfile(info, io.BytesIO(data))
        with tarfile.open(package) as tar:
            members = tar.getmembers()
            if sorted(m.name for m in members) != sorted(project):
                raise ValueError(f'Inventário divergente em {name}')
            for m in members:
                parts = PurePosixPath(m.name).parts
                if (not m.isfile() or m.linkname or m.size != len(project[m.name])
                        or {'.env', '.local', '.lab-auth', 'node_modules', 'bin', 'obj'} & set(parts)
                        or m.name.endswith(('.pem', '.key', '.dump')) or m.mode != (0o755 if m.name == 'm' else 0o644)
                        or tar.extractfile(m).read() != project[m.name]):
                    raise ValueError(f'Arquivo divergente ou privado em {name}: {m.name}')
        manifest[name] = hashlib.sha256(package.read_bytes()).hexdigest()

if book == 'eshop-on-web':
    index = (source / 'Sumário.md').read_text()
    for n in ('08', '14', '20'):
        name = f'balcao-retomada-{n}.tar.gz'
        if f'arquivos/{name})' not in index:
            raise ValueError('Retomada ausente no sumário')
        package = source / 'arquivos' / name
        manifest[name] = hashlib.sha256(package.read_bytes()).hexdigest()
        if n == '08':
            # Fixe também as dependências transitivas usadas na geração do cliente.
            with tarfile.open(package) as tar:
                lock = tar.getmember('package-lock.json')
                if not lock.isfile() or lock.size > 2_000_000:
                    raise ValueError('Lockfile npm ausente ou inválido')
                (out / '06/package-lock.json').write_bytes(tar.extractfile(lock).read())
if {f.name for f in (source / 'arquivos').glob('*.tar.gz')} != {f for f in manifest if f.endswith('.tar.gz')}:
    raise ValueError('Confira a sequência dos anexos')
expected = Path(__file__).with_name(book + '.json')
if '--registrar' in sys.argv:
    print(json.dumps(manifest, ensure_ascii=False, indent=2))
elif json.loads(expected.read_text()) != manifest:
    old = json.loads(expected.read_text())
    for key in set(manifest) | set(old):
        if old.get(key) != manifest.get(key):
            print('Revise os blocos e anexos em', key, file=sys.stderr)
    sys.exit('Consulte docs/validacao.md antes de atualizar o registro.')
