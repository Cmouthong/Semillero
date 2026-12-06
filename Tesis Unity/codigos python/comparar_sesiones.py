import os
import sys
import json
from datetime import datetime
import pandas as pd
import numpy as np
from fastdtw import fastdtw
from scipy.spatial.distance import euclidean as _scipy_euclidean
import matplotlib
matplotlib.use("Agg")
import matplotlib.pyplot as plt

def euclidean(u, v):
    """
    Calcula la distancia euclidiana garantizando compatibilidad con escalares 0-D
    (NumPy 2.x / SciPy) cuando fastdtw evalúa series temporales unidimensionales.
    """
    if np.ndim(u) == 0 and np.ndim(v) == 0:
        return float(abs(u - v))
    return float(_scipy_euclidean(np.atleast_1d(u), np.atleast_1d(v)))


def comparar_sesiones_dtw(csv_ref_path, csv_eval_path, output_img_path):
    print("======================================================================")
    print("   INICIANDO ANÁLISIS BIOMECÁNICO CON DYNAMIC TIME WARPING (DTW)      ")
    print("======================================================================")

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

    cadera_promedio = "Cadera(deg)"
    caderas_laterales = ["Cadera_Izq(deg)", "Cadera_Der(deg)"]
    otras_articulaciones = [
        "Rodilla_Izq(deg)", "Tobillo_Izq(deg)", "Rodilla_Der(deg)", "Tobillo_Der(deg)",
        "Hombro_Izq(deg)", "Codo_Izq(deg)", "Hombro_Der(deg)", "Codo_Der(deg)"
    ]
    # Conservar los ángulos como texto evita que la inferencia por bloques convierta True en 1.
    tipos_angulares = dict.fromkeys([cadera_promedio, *caderas_laterales, *otras_articulaciones], str)
    df_ref = pd.read_csv(csv_ref_path, dtype=tipos_angulares)
    df_eval = pd.read_csv(csv_eval_path, dtype=tipos_angulares)

    columnas_comunes = df_ref.columns.intersection(df_eval.columns)
    caderas_comparables = [col for col in caderas_laterales if col in columnas_comunes]
    if len(caderas_comparables) < len(caderas_laterales) and all(
        cadera_promedio in df.columns or all(col in df.columns for col in caderas_laterales)
        for df in (df_ref, df_eval)
    ):
        caderas_comparables = [cadera_promedio]

    columnas_biomecanicas = caderas_comparables + [col for col in otras_articulaciones if col in columnas_comunes]

    if not columnas_biomecanicas:
        print("Error: No se encontraron columnas biomecánicas comunes entre ambos archivos CSV.")
        return False

    print(f"* Cargadas {len(df_ref)} muestras de referencia y {len(df_eval)} muestras a evaluar.")
    print(f"* Articulaciones analizadas: {', '.join(columnas_biomecanicas)}")
    if cadera_promedio in columnas_biomecanicas:
        print("* Cadera: se compara el promedio bilateral una sola vez. No hay resultado por lado.")

    for df, etiqueta in [(df_ref, "referencia"), (df_eval, "evaluada")]:
        if df.empty:
            print(f"Error: la sesión {etiqueta} no contiene muestras con ángulos para comparar.")
            return False
        derivar_cadera = cadera_promedio in caderas_comparables and cadera_promedio not in df.columns
        columnas_origen = columnas_biomecanicas
        if derivar_cadera:
            columnas_origen = caderas_laterales + [col for col in columnas_biomecanicas if col != cadera_promedio]
        datos = df[columnas_origen].apply(pd.to_numeric, errors="coerce")
        if not np.isfinite(datos.to_numpy()).all():
            print(f"Error: la sesión {etiqueta} contiene muestras con ángulos no numéricos o no finitos.")
            return False
        if derivar_cadera:
            izquierda, derecha = caderas_laterales
            datos[cadera_promedio] = datos[izquierda] / 2 + datos[derecha] / 2
        df[columnas_biomecanicas] = datos[columnas_biomecanicas]

    # 2. Pipeline de Comparación Elástica por Articulación mediante Dynamic Time Warping (DTW)
    similitudes_individuales = {}
    maes_dtw = {}

    for col in columnas_biomecanicas:
        y_ref = df_ref[col].values
        y_eval = df_eval[col].values

        # Alineación temporal no lineal mediante FastDTW
        _, path = fastdtw(y_ref, y_eval, dist=euclidean)

        # Error Absoluto Medio (MAE) sobre los pares óptimamente alineados en el camino de warping
        mae_alineado = float(np.mean([abs(y_ref[i] - y_eval[j]) for i, j in path]))

        # Tolerancia dinámica basada en el Rango de Movimiento (ROM) de la referencia
        rom_ref = float(np.max(y_ref) - np.min(y_ref))
        desviacion_maxima = max(5.0, rom_ref * 0.3)  # 30% del ROM, mínimo 5°

        sim_articular = float(max(0.0, min(100.0, (1.0 - (mae_alineado / desviacion_maxima)) * 100.0)))

        similitudes_individuales[col] = sim_articular
        maes_dtw[col] = mae_alineado

    similitud = float(np.mean(list(similitudes_individuales.values())))

    # Reporte en consola
    print("\n----------------------------------------------------------------------")
    print(f" RESULTADO DEL ANÁLISIS DTW Y CONGRUENCIA POSTURAL: {similitud:.2f}%")
    print("----------------------------------------------------------------------")

    print("\n* PORCENTAJE DE SIMILITUD POSTURAL POR ARTICULACIÓN (DTW):")
    for col in columnas_biomecanicas:
        print(f"  - {col:<20}: {similitudes_individuales[col]:.2f}% de parecido (MAE alineado DTW: {maes_dtw[col]:.2f}°)")

    print("\n* El porcentaje describe el parecido angular con la referencia elegida.")
    time_ref = df_ref['Tiempo(s)'].values if 'Tiempo(s)' in df_ref.columns else np.arange(len(df_ref))
    time_eval = df_eval['Tiempo(s)'].values if 'Tiempo(s)' in df_eval.columns else np.arange(len(df_eval))
    eje_ref = "Tiempo (s)" if 'Tiempo(s)' in df_ref.columns else "Muestra"
    eje_eval = "Tiempo (s)" if 'Tiempo(s)' in df_eval.columns else "Muestra"
    if eje_ref != eje_eval:
        time_ref, time_eval = np.arange(len(df_ref)), np.arange(len(df_eval))
    eje = eje_ref if eje_ref == eje_eval else "Muestra"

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
    os.makedirs(carpeta_sesion, exist_ok=True)

    print(f"\n* Guardando gráficos comparativos en carpeta de sesión: Graficos/{nombre_sesion}")

    # A. Generar PNGs individuales para cada articulación comparada (señales completas contra sus ejes de tiempo originales)
    print("\n* Generando gráficas comparativas individuales (DTW):")
    for col in columnas_biomecanicas:
        clean_name = col.replace("(deg)", "").replace(" ", "_")
        sim_col = similitudes_individuales[col]
        plt.figure(figsize=(10, 5))

        y_ref = df_ref[col].values
        y_eval = df_eval[col].values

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
    total_subplots = len(columnas_biomecanicas)
    ncols = 2 if total_subplots <= 4 else 3
    nrows = (total_subplots + ncols - 1) // ncols

    fig, axes = plt.subplots(nrows, ncols, figsize=(6 * ncols, 3.8 * nrows), squeeze=False)

    for idx, col in enumerate(columnas_biomecanicas):
        r = idx // ncols
        c = idx % ncols
        ax = axes[r, c]

        y_ref = df_ref[col].values
        y_eval = df_eval[col].values
        sim_col = similitudes_individuales[col]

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
        f"Comparación Biomecánica Temporal con Dynamic Time Warping (DTW)\n"
        f"Similitud Global DTW: {similitud:.2f}%",
        fontsize=14,
        fontweight='bold'
    )
    plt.tight_layout()

    consolidada_sesion_path = os.path.join(carpeta_sesion, "comparacion_biomecanica.png")
    plt.savefig(consolidada_sesion_path, dpi=150)
    plt.close()

    print(f"\n* Reporte consolidado guardado en: {nombre_sesion}/comparacion_biomecanica.png")
    print(f"* Ruta completa de sesión: {carpeta_sesion}")

    # Contrato JSON consumido por Unity.
    mocap_json = {
        "similitud": float(similitud),
        "nombre_sesion": nombre_sesion,
        "carpeta_graficos": carpeta_sesion,
        "importancias": similitudes_individuales
    }
    print(f"__JSON_DATA__:{json.dumps(mocap_json)}")
    print("======================================================================\n")
    return True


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

    registros_dir = os.path.abspath(os.path.join(base_dir, "../Registros_MoCap"))
    img_out = os.path.join(registros_dir, "comparacion_biomecanica.png")

    sys.exit(0 if comparar_sesiones_dtw(csv_ref_name, csv_eval_name, img_out) else 1)
