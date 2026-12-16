"""Contrato estático del catálogo de ejercicios, sin importar el proyecto."""

import csv
from pathlib import Path
import re
from tempfile import TemporaryDirectory
import unittest

import yaml


ASSETS = Path(__file__).resolve().parents[1] / "Tesis Unity/Assets"


def leer_yaml(ruta):
    # BaseLoader conserva los GUID numéricos y admite la etiqueta !u!114 de Unity.
    with ruta.open(encoding="utf-8-sig") as archivo:
        return yaml.load(archivo, Loader=yaml.BaseLoader)


def verificar_perfil(perfil, referencias):
    datos = leer_yaml(perfil)["MonoBehaviour"]
    ref = datos["referenciaCsv"]
    if not isinstance(ref, dict) or ref.get("fileID") != "4900000" or ref.get("type") != "3":
        raise ValueError(f"{perfil}: referenciaCsv no es un TextAsset externo: {ref}")
    guid = ref.get("guid")
    if guid not in referencias:
        raise ValueError(f"{perfil}: referenciaCsv sin CSV para GUID {guid}")
    ruta = referencias[guid]
    with ruta.open(encoding="utf-8-sig", newline="") as archivo:
        filas = csv.reader(archivo)
        columnas = set(next(filas, []))
        if not any(any(celda.strip() for celda in fila) for fila in filas):
            raise ValueError(f"{perfil}: {ruta} sin muestras")

    # H-010: el analizador puede calcular el promedio para una toma legada.
    if {"Cadera_Izq(deg)", "Cadera_Der(deg)"} <= columnas:
        columnas.add("Cadera(deg)")
    destacadas = datos.get("articulacionesDestacadas")
    if not isinstance(destacadas, list):
        raise ValueError(f"{perfil}: articulacionesDestacadas debe ser una lista")
    for columna in destacadas:
        if not isinstance(columna, str) or not columna.endswith("(deg)") or columna not in columnas:
            raise ValueError(f"{perfil}: falta la articulación destacada {columna!r} en {ruta}")


def verificar_catalogo(catalogo, assets):
    referencias = {}
    for ruta in assets.rglob("*.csv"):
        meta = Path(str(ruta) + ".meta")
        if not meta.is_file():
            continue
        guid = leer_yaml(meta)["guid"]
        if not re.fullmatch("[0-9a-f]{32}", guid) or guid in referencias:
            raise ValueError(f"{meta}: GUID inválido o duplicado: {guid}")
        referencias[guid] = ruta
    perfiles = sorted(catalogo.rglob("*.asset"))
    if not perfiles:
        raise ValueError(f"{catalogo}: sin perfiles")
    for perfil in perfiles:
        verificar_perfil(perfil, referencias)
    print(f"{catalogo.name}: {len(perfiles)} perfiles verificados")


class Referencias(unittest.TestCase):
    def test_catalogo_real(self):
        verificar_catalogo(ASSETS / "Resources/PerfilesEjercicio", ASSETS)

    def test_variante_h045(self):
        variante = Path(__file__).parent / "fixtures/h045"
        verificar_catalogo(variante, variante)

    def test_referencia_y_destacadas(self):
        with TemporaryDirectory() as carpeta:
            raiz = Path(carpeta)
            perfil = raiz / "Ejercicio.asset"
            tabla = raiz / "Otra referencia.csv"
            meta = raiz / "Otra referencia.csv.meta"
            guid = "01234567890123456789012345678901"
            contenido = f"""MonoBehaviour:
  referenciaCsv: {{type: 3, guid: {guid}, fileID: 4900000}}
  articulacionesDestacadas: ['Cadera(deg)', "Codo_Der(deg)"]
"""
            perfil.write_text(contenido, encoding="utf-8")
            tabla.write_text('Tiempo(s),Cadera_Izq(deg),"Codo_Der(deg)"\n0,1,2\n', encoding="utf-8-sig")
            meta.write_text(f"guid: {'a' * 32}\n", encoding="utf-8")
            with self.assertRaisesRegex(ValueError, guid):
                verificar_catalogo(raiz, raiz)
            meta.write_text(f"guid: {guid}\n", encoding="utf-8")
            with self.assertRaisesRegex(ValueError, "Cadera"):
                verificar_catalogo(raiz, raiz)
            tabla.write_text("Tiempo(s),Cadera(deg),Codo_Izq(deg)\n0,1,2\n", encoding="utf-8")
            with self.assertRaisesRegex(ValueError, "Codo_Der"):
                verificar_catalogo(raiz, raiz)
            tabla.write_text('Tiempo(s),Cadera(deg),"Codo_Der(deg)"\n0,1,2\n', encoding="utf-8-sig")
            verificar_catalogo(raiz, raiz)
            perfil.write_text(contenido.replace("4900000", "0"), encoding="utf-8")
            with self.assertRaisesRegex(ValueError, "TextAsset"):
                verificar_catalogo(raiz, raiz)


if __name__ == "__main__":
    unittest.main(verbosity=2)
