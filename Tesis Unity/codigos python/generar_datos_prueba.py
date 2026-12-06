"""Genera dos señales articulares sintéticas para probar el recorrido de comparación."""
import argparse
import csv
from math import cos, tau
from pathlib import Path


def guardar_ejemplo(ruta, duracion, desplazamiento):
    # Valores arbitrarios para ejercitar el analizador; no describen un patrón validado.
    columnas = ("Tiempo(s)", "Hombro_Izq(deg)", "Codo_Izq(deg)", "Hombro_Der(deg)", "Codo_Der(deg)")
    with ruta.open("x", newline="", encoding="utf-8") as archivo:
        escritor = csv.writer(archivo)
        escritor.writerow(columnas)
        for i in range(121):
            tiempo = duracion * i / 120
            fase = (1 - cos(tau * i / 60)) / 2
            escritor.writerow([
                f"{tiempo:.3f}", f"{52 + 24 * fase:.2f}", f"{18 + 66 * fase + desplazamiento:.2f}",
                f"{53 + 23 * fase:.2f}", f"{20 + 64 * fase:.2f}",
            ])


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--salida", type=Path,
                        default=Path(__file__).resolve().parent.parent / "Registros_MoCap")
    carpeta = parser.parse_args().salida
    carpeta.mkdir(parents=True, exist_ok=True)
    referencia = carpeta / "Ejemplo_sintetico_referencia.csv"
    evaluado = carpeta / "Ejemplo_sintetico_evaluado.csv"
    if referencia.exists() or evaluado.exists():
        parser.exit(1, "Ya existe un ejemplo sintético; elige otra carpeta con --salida.\n")
    guardar_ejemplo(referencia, duracion=4.0, desplazamiento=0)
    guardar_ejemplo(evaluado, duracion=4.6, desplazamiento=6)
    print(f"Ejemplos sintéticos en {carpeta.resolve()}")
