"""Empaqueta el analizador DTW en Windows con las dependencias del intérprete activo."""
import os
from importlib.util import find_spec
from pathlib import Path
import subprocess
import sys
from tempfile import TemporaryDirectory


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
        subprocess.run([
            sys.executable, "-m", "PyInstaller", "--onefile", "--name", nombre,
            "--distpath", str(trabajo / "dist"),
            "--workpath", str(trabajo / "build"),
            "--specpath", temporal,
            str(origen / "comparar_sesiones.py"),
        ], check=True)
        ejecutable = origen / (nombre + ".exe")
        (trabajo / "dist" / ejecutable.name).replace(ejecutable)
    print(f"Analizador generado: {ejecutable}")


if __name__ == "__main__":
    compilar_analizador()
