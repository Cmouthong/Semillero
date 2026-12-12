import os
import sys
import json
from datetime import datetime
import pandas as pd

from calcular_dtw import CADERA_PROMEDIO, COLUMNAS_SESION, DatosComparacionInvalidos, calcular_dtw


def duracion_legible(tiempo):
    if tiempo is None:
        return "no disponible"
    duracion = float(tiempo[-1]) - float(tiempo[0])
    return f"{duracion:.2f} s" if duracion >= 0.01 else "<0.01 s"


def comparar_sesiones_dtw(csv_ref_path, csv_eval_path, output_img_path):
    # 1. Cargar los datasets con resolución flexible de carpetas
    registros_dir = os.path.dirname(os.path.abspath(output_img_path))
    if os.path.basename(registros_dir).lower() in ["graficos", "csv_referencias"]:
        registros_dir = os.path.dirname(registros_dir)

    def resolver_ruta_csv(ruta_o_nombre):
        if os.path.isabs(ruta_o_nombre):
            return ruta_o_nombre
        # 1. Probar en Registros_MoCap/CSV_Referencias/
        p_csv = os.path.join(registros_dir, "CSV_Referencias", os.path.basename(ruta_o_nombre))
        if os.path.exists(p_csv):
            return p_csv
        # 2. Probar en Registros_MoCap/
        p_root = os.path.join(registros_dir, os.path.basename(ruta_o_nombre))
        if os.path.exists(p_root):
            return p_root
        # 3. Probar ruta directa relativa
        if os.path.exists(ruta_o_nombre):
            return os.path.abspath(ruta_o_nombre)
        return p_csv

    csv_ref_path = resolver_ruta_csv(csv_ref_path)
    csv_eval_path = resolver_ruta_csv(csv_eval_path)

    if not os.path.exists(csv_ref_path) or not os.path.exists(csv_eval_path):
        print("Error: Uno de los archivos no existe en disco.")
        print(f"Ruta Referencia: {csv_ref_path}")
        print(f"Ruta Evaluado: {csv_eval_path}")
        return False

    # Conservar ángulos y tiempos como texto evita que la inferencia por bloques convierta True en 1.
    tipos_csv = dict.fromkeys(COLUMNAS_SESION, str)
    df_ref = pd.read_csv(csv_ref_path, dtype=tipos_csv)
    df_eval = pd.read_csv(csv_eval_path, dtype=tipos_csv)

    try:
        comparacion = calcular_dtw(df_ref, df_eval)
    except DatosComparacionInvalidos as error:
        print(f"Error: {error}")
        return False

    cobertura = (
        f"Cobertura de la referencia: {len(comparacion.articulaciones)} de "
        f"{comparacion.total_series_referencia} series angulares."
    )
    time_ref = comparacion.tiempo_referencia
    time_eval = comparacion.tiempo_evaluada
    duraciones = f"Duración registrada: referencia {duracion_legible(time_ref)}; evaluada {duracion_legible(time_eval)}."
    usar_tiempos = time_ref is not None and time_eval is not None
    imprimir_informe(comparacion, cobertura, duraciones, usar_tiempos)

    eje = "Tiempo (s)" if usar_tiempos else "Muestra"
    if not usar_tiempos:
        time_ref = range(comparacion.muestras_referencia)
        time_eval = range(comparacion.muestras_evaluada)
    nombre_sesion, carpeta_sesion = guardar_graficas(
        registros_dir, comparacion, cobertura, duraciones, time_ref, time_eval, eje
    )

    # Contrato JSON consumido por Unity.
    mocap_json = {
        "similitud": comparacion.similitud,
        "nombre_sesion": nombre_sesion,
        "carpeta_graficos": carpeta_sesion,
        "importancias": {col: resultado.similitud for col, resultado in comparacion.articulaciones.items()}
    }
    print(f"__JSON_DATA__:{json.dumps(mocap_json)}")
    print("======================================================================\n")
    return True


def imprimir_informe(comparacion, cobertura, duraciones, usar_tiempos):
    # Resumen al inicio: lo consume tanto la consola como Resultados de Unity.
    print(f"Similitud angular (DTW): {comparacion.similitud:.2f}%")
    print(cobertura)
    print(duraciones)
    print("El porcentaje mide parecido angular tras alinear las series. No mide el ritmo.")
    print()
    if comparacion.series_sin_comparar:
        nombres = [col.replace("(deg)", "").replace("_", " ") for col in comparacion.series_sin_comparar]
        print(f"Sin comparar de la referencia: {', '.join(nombres)}.")
    if CADERA_PROMEDIO in comparacion.articulaciones:
        print("Cadera: se compara el promedio bilateral una sola vez. No hay resultado por lado.")
    print(f"\nMuestras: {comparacion.muestras_referencia} de referencia y {comparacion.muestras_evaluada} de la sesión evaluada.")
    print("\nSimilitud por articulación:")
    for col, resultado in comparacion.articulaciones.items():
        print(f"  - {col:<20}: {resultado.similitud:.2f}% de parecido (MAE alineado DTW: {resultado.mae:.2f}°)")

    if not usar_tiempos:
        print("\nLas gráficas usan el número de muestra porque no hay tiempos utilizables en ambos CSV.")


def guardar_graficas(registros_dir, comparacion, cobertura, duraciones, time_ref, time_eval, eje):
    import matplotlib
    matplotlib.use("Agg")
    import matplotlib.pyplot as plt

    # Generar y guardar gráficos comparativos en carpeta de sesión dinámica
    graficos_base_dir = os.path.join(registros_dir, "Graficos")
    os.makedirs(graficos_base_dir, exist_ok=True)

    # Determinar nombre dinámico de sesión: Sesion_DD-MM-YYYY_#
    hoy = datetime.now().strftime("%d-%m-%Y")
    prefijo = f"Sesion_{hoy}_"

    indices_existentes = []
    if os.path.exists(graficos_base_dir):
        for item in os.listdir(graficos_base_dir):
            item_path = os.path.join(graficos_base_dir, item)
            if os.path.isdir(item_path) and item.startswith(prefijo):
                num_str = item[len(prefijo):]
                if num_str.isdigit():
                    indices_existentes.append(int(num_str))

    siguiente_num = max(indices_existentes) + 1 if indices_existentes else 1
    nombre_sesion = f"Sesion_{hoy}_{siguiente_num}"
    carpeta_sesion = os.path.join(graficos_base_dir, nombre_sesion)
    while True:
        try:
            os.mkdir(carpeta_sesion)
            break
        except FileExistsError:
            siguiente_num += 1
            nombre_sesion = f"Sesion_{hoy}_{siguiente_num}"
            carpeta_sesion = os.path.join(graficos_base_dir, nombre_sesion)

    print(f"\n* Guardando gráficos comparativos en carpeta de sesión: Graficos/{nombre_sesion}")

    # A. Generar PNGs individuales para cada articulación comparada (señales completas contra sus ejes de tiempo originales)
    print("\n* Generando gráficas comparativas individuales (DTW):")
    for col, resultado in comparacion.articulaciones.items():
        clean_name = col.replace("(deg)", "").replace(" ", "_")
        sim_col = resultado.similitud
        plt.figure(figsize=(10, 5))

        y_ref = resultado.referencia
        y_eval = resultado.evaluada

        plt.plot(time_ref, y_ref, label=f'Referencia (Similitud DTW: {sim_col:.1f}%)', color='#1f77b4', linewidth=2.0)
        plt.plot(time_eval, y_eval, label=f'Evaluado (Similitud DTW: {sim_col:.1f}%)', color='#ff7f0e', linestyle='--', linewidth=2.0)

        plt.title(f"{col} vs {eje} | Similitud DTW: {sim_col:.1f}%", fontsize=13, fontweight='bold')
        plt.xlabel(eje, fontsize=11)
        plt.ylabel(f"{col}", fontsize=11)
        plt.grid(True, linestyle='--', alpha=0.6)
        plt.legend(loc='upper right', framealpha=0.9, fontsize=10)
        plt.tight_layout()

        indiv_path = os.path.join(carpeta_sesion, f"grafica_{clean_name}_vs_Tiempo.png")
        plt.savefig(indiv_path, dpi=150)
        plt.close()
        print(f"  - Guardado: {nombre_sesion}/grafica_{clean_name}_vs_Tiempo.png")

    # Gráfica consolidada con las articulaciones comparadas.
    total_subplots = len(comparacion.articulaciones)
    ncols = 2 if total_subplots <= 4 else 3
    nrows = (total_subplots + ncols - 1) // ncols

    fig, axes = plt.subplots(nrows, ncols, figsize=(6 * ncols, 3.8 * nrows), squeeze=False)

    for idx, (col, resultado) in enumerate(comparacion.articulaciones.items()):
        r = idx // ncols
        c = idx % ncols
        ax = axes[r, c]

        y_ref = resultado.referencia
        y_eval = resultado.evaluada
        sim_col = resultado.similitud

        ax.plot(time_ref, y_ref, label=f'Referencia (DTW: {sim_col:.1f}%)', color='#1f77b4', linewidth=1.8)
        ax.plot(time_eval, y_eval, label=f'Evaluado (DTW: {sim_col:.1f}%)', color='#ff7f0e', linestyle='--', linewidth=1.8)

        ax.set_title(f"{col} vs {eje} (DTW: {sim_col:.1f}%)", fontsize=11, fontweight='bold')
        ax.set_xlabel(eje, fontsize=9)
        ax.set_ylabel(f"{col}", fontsize=9)
        ax.grid(True, linestyle='--', alpha=0.6)
        ax.legend(loc='best', fontsize=8)

    for idx in range(total_subplots, nrows * ncols):
        r = idx // ncols
        c = idx % ncols
        fig.delaxes(axes[r, c])

    plt.suptitle(
        f"Similitud angular (DTW): {comparacion.similitud:.2f}%\n{cobertura}\n{duraciones}",
        fontsize=12,
        fontweight='bold'
    )
    plt.tight_layout()

    consolidada_sesion_path = os.path.join(carpeta_sesion, "comparacion_biomecanica.png")
    plt.savefig(consolidada_sesion_path, dpi=150)
    plt.close()

    print(f"\n* Reporte consolidado guardado en: {nombre_sesion}/comparacion_biomecanica.png")
    print(f"* Ruta completa de sesión: {carpeta_sesion}")

    return nombre_sesion, carpeta_sesion


if __name__ == "__main__":
    sys.stdout.reconfigure(encoding="utf-8")
    sys.stderr.reconfigure(encoding="utf-8")
    if getattr(sys, 'frozen', False):
        base_dir = os.path.dirname(os.path.abspath(sys.executable))
    else:
        base_dir = os.path.dirname(os.path.abspath(__file__))

    csv_ref_name = "Ejemplo_sintetico_referencia.csv"
    csv_eval_name = "Ejemplo_sintetico_evaluado.csv"

    if len(sys.argv) >= 3:
        csv_ref_name = sys.argv[1]
        csv_eval_name = sys.argv[2]

    registros_dir = os.path.abspath(os.environ.get("SINCO_REGISTROS") or os.path.join(base_dir, "../Registros_MoCap"))
    img_out = os.path.join(registros_dir, "comparacion_biomecanica.png")

    sys.exit(0 if comparar_sesiones_dtw(csv_ref_name, csv_eval_name, img_out) else 1)
