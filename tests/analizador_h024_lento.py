"""Auxiliar de prueba onefile para el banco de Comparación; no distribuye resultados."""

import os
from pathlib import Path
import sys
from time import sleep


def main():
    carpeta = Path(sys.executable).parent
    if (carpeta / "h024-modo.txt").read_text(encoding="utf-8") == "fallo":
        print("Fallo controlado del auxiliar H-024", file=sys.stderr)
        return 23

    # Escribir más que la capacidad de ambos pipes. Si no se drenan en paralelo,
    # el marcador de PID no llega a aparecer.
    sys.stderr.write("e" * 262_144 + "\n")
    sys.stderr.flush()
    print('RESULTADO TARDÍO\n__JSON_DATA__:{"importancias":{"Codo_Izq(deg)":1}}')
    sys.stdout.write("s" * 262_144 + "\n")
    sys.stdout.flush()
    with (carpeta / "h024-procesos.txt").open("a", encoding="utf-8") as registro:
        registro.write(f"{os.getppid()}\n{os.getpid()}\n{os.environ['TEMP']}\n")
    sleep(45)
    return 0


if __name__ == "__main__":
    sys.exit(main())
