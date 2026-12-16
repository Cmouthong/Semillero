"""Comprueba la navegación de docs/wiki sin red ni paquetes externos."""

import re
import unittest
from pathlib import Path
from tempfile import TemporaryDirectory
from urllib.parse import unquote, urlsplit


ENLACE = re.compile(r'\[[^\]\n]*\]\((<[^>]+>|(?:[^()\s]|\([^()]*\))+)(?:\s+"[^"]*")?\)')


def lineas(ruta):
    cerca = None
    for numero, linea in enumerate(ruta.read_text(encoding="utf-8-sig").splitlines(), 1):
        if cerca:
            if linea.strip() == cerca:
                cerca = None
        elif marca := re.match(r"^ {0,3}(`{3,}|~{3,})", linea):
            cerca = marca[1]
        else:
            yield numero, linea


def anclas(ruta):
    ids = set()
    for _, linea in lineas(ruta):
        titulo = re.match(r"^ {0,3}#{1,6}\s+(.+)", linea)
        if titulo:
            base = re.sub(r"[^\w -]", "", titulo[1].strip().lower()).replace(" ", "-")
            nombre = base
            sufijo = 0
            while nombre in ids:
                sufijo += 1
                nombre = f"{base}-{sufijo}"
            ids.add(nombre)
    return ids


def errores(raiz):
    wiki = raiz / "docs/wiki"
    indice = wiki / "index.md"
    if not indice.is_file():
        return ["Falta docs/wiki/index.md"]

    fallos = []
    paginas = set(wiki.rglob("*.md"))
    entradas = {indice}
    for pagina in sorted(paginas):
        for numero, linea in lineas(pagina):
            texto = re.sub(r"`[^`]*`", "", linea)
            for enlace in ENLACE.finditer(texto):
                url = urlsplit(enlace[1].strip("<>"))
                if url.scheme or url.netloc:
                    continue
                ruta = unquote(url.path)
                lugar = f"{pagina.relative_to(raiz).as_posix()}:{numero}: {enlace[1]}"
                if ruta.startswith(("/", "\\")) or Path(ruta).drive:
                    fallos.append(f"{lugar}: se espera una ruta relativa")
                    continue
                destino = (pagina.parent / ruta).resolve() if ruta else pagina
                if not destino.is_relative_to(raiz):
                    fallos.append(f"{lugar}: fuera del repositorio")
                elif not destino.exists():
                    fallos.append(f"{lugar}: destino inexistente")
                elif (
                    url.fragment
                    and destino.suffix.lower() == ".md"
                    and unquote(url.fragment) not in anclas(destino)
                ):
                    fallos.append(f"{lugar}: ancla inexistente")
                elif pagina == indice and not texto[:enlace.start()].endswith("!"):
                    entradas.add(destino)
    for pagina in sorted(paginas - entradas):
        fallos.append(f"Sin entrada en index.md: {pagina.relative_to(wiki).as_posix()}")
    return fallos


class Navegacion(unittest.TestCase):
    def test_repositorio(self):
        self.assertEqual(errores(Path(__file__).resolve().parents[1]), [])

    def test_wiki_aislada(self):
        with TemporaryDirectory() as carpeta:
            raiz = Path(carpeta).resolve()
            wiki = raiz / "docs/wiki"
            wiki.mkdir(parents=True)
            indice = wiki / "index.md"
            pagina = wiki / "tema.md"
            indice.write_text("[Tema](./tema.md#secci%C3%B3n-1)", encoding="utf-8")
            (raiz / "Guía breve.md").write_text("## 8. Cómo probar", encoding="utf-8")
            pagina.write_text(
                "# Sección\n## Sección\n[Local](#sección)\n"
                "[Guía](../../Guía%20breve.md#8-cómo-probar)\n"
                "[Web](https://example.invalid/) `[ejemplo](no.md)`\n"
                "```\n[ejemplo](no.md)\n```", encoding="utf-8")
            self.assertEqual(errores(raiz), [])

            for destino, motivo in [
                ("falta.md", "destino inexistente"),
                ("#falta", "ancla inexistente"),
                ("../../../fuera.md", "fuera del repositorio"),
                ("/tema.md", "se espera una ruta relativa"),
            ]:
                with self.subTest(destino=destino):
                    pagina.write_text(f"# Sección\n## Sección\n[x]({destino})", encoding="utf-8")
                    self.assertEqual(errores(raiz), [f"docs/wiki/tema.md:3: {destino}: {motivo}"])

            pagina.write_text("[Tema](tema.md)", encoding="utf-8")
            indice.write_text("`[Tema](tema.md)`", encoding="utf-8")
            self.assertEqual(errores(raiz), ["Sin entrada en index.md: tema.md"])
            indice.unlink()
            self.assertEqual(errores(raiz), ["Falta docs/wiki/index.md"])


if __name__ == "__main__":
    unittest.main(verbosity=2)
