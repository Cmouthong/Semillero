"""Empaqueta el analizador DTW en Windows con las dependencias del intérprete activo."""
import os
from importlib.util import find_spec
from pathlib import Path
import subprocess
import sys
from tempfile import TemporaryDirectory
from textwrap import dedent


# Windows 10+ aporta UCRT y los API sets. No copies DLL del sistema anfitrión.
RECETA = dedent("""\
    from pathlib import Path
    fuentes = Path(SPECPATH).parent
    a = Analysis([str(fuentes / "comparar_sesiones.py")], pathex=[str(fuentes)])
    a.binaries = [(nombre, origen, tipo) for nombre, origen, tipo in a.binaries
                  if nombre.lower() != "ucrtbase.dll"
                  and not nombre.lower().startswith(("api-ms-win-", "ext-ms-win-"))]
    pyz = PYZ(a.pure)
    exe = EXE(pyz, a.scripts, a.binaries, a.datas,
              name="analizador_mocap_dtw", console=True, upx=False)
    """)


def compilar_analizador():
    if os.name != "nt":
        raise SystemExit("Genera el auxiliar de Windows desde Windows.")
    faltantes = [modulo for modulo in ("PyInstaller", "pandas", "numpy", "scipy", "matplotlib", "fastdtw")
                 if find_spec(modulo) is None]
    if faltantes:
        raise SystemExit("Instala las dependencias de empaquetado: " + ", ".join(faltantes))

    origen = Path(__file__).resolve().parent
    nombre = "analizador_mocap_dtw"
    with TemporaryDirectory(prefix="mocap_dtw_", dir=origen) as temporal:
        trabajo = Path(temporal)
        spec = trabajo / (nombre + ".spec")
        spec.write_text(RECETA, encoding="utf-8")
        subprocess.run([
            sys.executable, "-m", "PyInstaller",
            "--distpath", str(trabajo / "dist"),
            "--workpath", str(trabajo / "build"),
            str(spec),
        ], check=True)
        ejecutable = origen / (nombre + ".exe")
        (trabajo / "dist" / ejecutable.name).replace(ejecutable)
    print(f"Analizador generado: {ejecutable}")


if __name__ == "__main__":
    compilar_analizador()
