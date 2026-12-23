#!/usr/bin/env python3
"""Confere o projeto com o livro e, opcionalmente, monta uma etapa em pasta nova."""
from argparse import ArgumentParser
from pathlib import Path
import re
import shutil
from textwrap import indent
import xml.etree.ElementTree as ET

ROOT = Path(__file__).resolve().parents[1]
BOOK = ROOT.parent / "pt-br"
ORDER = "01 02 02b 03 04 05 06 07 08 09 09b 10 11 12 13 14 15 16 17 18".split()
BLOCK = re.compile(r"^\*\*Arquivo `([^`]+)`\*\*\s+^```\w+\n(.*?)^```", re.M | re.S)


def insert_once(source, anchor, content):
    if source.count(anchor) != 1:
        raise ValueError(f"Esperava um único ponto de inserção em {anchor!r}")
    return source.replace(anchor, content + anchor)


def sources(last):
    # Só lê blocos de arquivo e os acréscimos assinalados. Não executa o Markdown.
    result = {}
    for chapter in ORDER[:ORDER.index(last) + 1]:
        page, = BOOK.glob(f"{chapter} - *.md")
        text = page.read_text(encoding="utf-8")
        blocks = BLOCK.findall(text)
        if len(blocks) != text.count("**Arquivo `"):
            raise ValueError(f"Bloco de arquivo incompleto em {page.name}")
        for name, content in blocks:
            path = Path(name)
            if path.is_absolute() or ".." in path.parts or not (ROOT / path).is_file():
                raise ValueError(f"Arquivo desconhecido em {page.name} — {name}")
            result[name] = content
        if chapter in {"07", "08", "10", "11", "14", "15", "16"}:
            marker = "Substitua o ramo `test` de `m`" if chapter == "15" else "Acrescente em `m`"
            pattern = rf"^\*\*{marker}\*\*\s+^```sh\n(.*?)^```"
            branch, = re.findall(pattern, text, re.M | re.S)
            line, = re.findall(r"^\*\*Ajuda de `m`\*\*\s+^```text\n(.*?)^```", text, re.M | re.S)
            script = result["m"]
            if chapter == "15":
                previous, = re.findall(r"^    test\).*\n", script, re.M)
                script = script.replace(previous, branch)
            else:
                script = insert_once(script, "    help|-h|--help)", branch)
            result["m"] = insert_once(script, "HELP\n", line)
        if chapter == "11":
            index, = re.findall(r"^```csharp\n(loan\.HasIndex.*?)^```", text, re.M | re.S)
            db = "src/Circula.Infrastructure/CirculaDb.cs"
            result[db] = insert_once(result[db], "    }\n}\n", indent(index, "        "))
        if chapter == "16":
            _, services, routes = re.findall(r"^```csharp\n(.*?)^```", text, re.M | re.S)
            check, = re.findall(r"^\*\*Prontidão no ensaio\*\*\s+^```bash\n(.*?)^```", text, re.M | re.S)
            test = "scripts/integracao.sh"
            result[test] = insert_once(result[test], "    anonymous=$(curl", check)
            host = "src/Circula.Api/Program.cs"
            result[host] = insert_once(result[host], "var app = builder.Build();", services + "\n")
            result[host] = insert_once(result[host], "app.Run();", routes)
    return result


def check():
    final = sources("18")
    errors = [name for name, code in final.items()
              if (ROOT / name).read_text(encoding="utf-8-sig") != code]
    for folder in ("src", "tests", "laboratorio"):
        for path in (ROOT / folder).rglob("*.cs"):
            relative = path.relative_to(ROOT)
            if not {"bin", "obj", "Migrations"}.intersection(relative.parts):
                if relative.as_posix() not in final:
                    errors.append(f"Sem bloco no livro — {relative}")
    if not (ROOT / "m").stat().st_mode & 0o111:
        errors.append("Falta permissão de execução em m")
    if errors:
        raise SystemExit("Divergências entre o livro e o projeto\n" + "\n".join(errors))
    print(f"{len(final)} arquivos conferidos com os blocos do livro.")


def save_xml(tree, dest):
    ET.indent(tree, space="  ")
    dest.write_text(ET.tostring(tree.getroot(), encoding="unicode") + "\n", encoding="utf-8")


def export(chapter, dest):
    files = sources(chapter)
    dest.mkdir(exist_ok=False)
    for name, code in files.items():
        target = dest / name
        target.parent.mkdir(parents=True, exist_ok=True)
        target.write_text(code, encoding="utf-8")
        if name == "m":
            target.chmod(0o755)

    # Reutiliza as versões e os artefatos do SDK. Só inclui o que já existia na etapa.
    def copy(name):
        out = dest / name
        out.parent.mkdir(parents=True, exist_ok=True)
        shutil.copyfile(ROOT / name, out)

    copy("global.json")
    copy(".gitignore")
    if chapter >= "06":
        copy("entrada.txt")
    if chapter >= "08":
        for path in (ROOT / "src/Circula.Api").glob("appsettings*.json"):
            copy(path.relative_to(ROOT))
    if chapter >= "11":
        copy("dotnet-tools.json")
        for path in (ROOT / "src/Circula.Infrastructure/Migrations").glob("*.cs"):
            copy(path.relative_to(ROOT))

    solution = ET.parse(ROOT / "Circula.slnx")
    for folder in list(solution.getroot()):
        for item in list(folder):
            name = item.attrib["Path"]
            if not (dest / name).parent.is_dir():
                folder.remove(item)
                continue
            project = ET.parse(ROOT / name)
            for group in project.findall("ItemGroup"):
                for dep in list(group):
                    if dep.tag == "PackageReference" and name.startswith("src/"):
                        since = "11" if "EntityFrameworkCore" in dep.get("Include") else "14"
                        if chapter < since:
                            group.remove(dep)
                    if dep.tag == "ProjectReference" and chapter < "04":
                        group.remove(dep)
                    if dep.tag == "ProjectReference" and chapter == "08" and "/Circula.Api/" in name:
                        group.remove(dep)
                if len(group) == 0:
                    project.getroot().remove(group)
            if chapter == "08" and "/Circula.Api/" in name:
                group = ET.SubElement(project.getroot(), "ItemGroup")
                ET.SubElement(group, "ProjectReference", Include="../Circula.Domain/Circula.Domain.csproj")
            save_xml(project, dest / name)
        if len(folder) == 0:
            solution.getroot().remove(folder)
    save_xml(solution, dest / "Circula.slnx")
    print(f"Etapa {chapter} gravada em {dest.resolve()}")


if __name__ == "__main__":
    parser = ArgumentParser(description=__doc__)
    parser.add_argument("capitulo", choices=ORDER, nargs="?")
    parser.add_argument("destino", type=Path, nargs="?")
    args = parser.parse_args()
    if bool(args.capitulo) != bool(args.destino):
        parser.error("Indique o capítulo e uma pasta que ainda não exista.")
    check()
    if args.capitulo:
        export(args.capitulo, args.destino)
