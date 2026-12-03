import os
import sys
import json
import io
import shutil
from datetime import datetime
import pandas as pd
import numpy as np
from fastdtw import fastdtw
from scipy.spatial.distance import euclidean as _scipy_euclidean
import matplotlib.pyplot as plt

# Forzar codificación UTF-8 en la salida estándar y de error para soportar caracteres en español
sys.stdout = io.TextIOWrapper(sys.stdout.buffer, encoding='utf-8')
sys.stderr = io.TextIOWrapper(sys.stderr.buffer, encoding='utf-8')


def euclidean(u, v):
    """
    Calcula la distancia euclidiana garantizando compatibilidad con escalares 0-D
    (NumPy 2.x / SciPy) cuando fastdtw evalúa series temporales unidimensionales.
    """
    if np.ndim(u) == 0 and np.ndim(v) == 0:
        return float(abs(u - v))
    return float(_scipy_euclidean(np.atleast_1d(u), np.atleast_1d(v)))


try:
    from scipy.signal import find_peaks
except ImportError:
    def find_peaks(x, distance=1, prominence=0):
        peaks = []
        n = len(x)
        for i in range(1, n - 1):
            if x[i] > x[i - 1] and x[i] >= x[i + 1]:
                if prominence > 0:
                    left_min = np.min(x[max(0, i - distance):i]) if i > 0 else x[i]
                    right_min = np.min(x[i + 1:min(n, i + distance + 1)]) if i < n - 1 else x[i]
                    if (x[i] - max(left_min, right_min)) < prominence:
                        continue
                if len(peaks) == 0 or (i - peaks[-1]) >= distance:
                    peaks.append(i)
        return np.array(peaks, dtype=int), {}


def calcular_cadencia_serie(time_arr, angle_arr):
    """
    Calcula la serie temporal continua de cadencia instantánea (RPM) y métricas globales
    (media, desviación estándar, número de ciclos) mediante detección de picos en la señal articular.
    """
    if len(time_arr) < 20 or len(angle_arr) < 20:
        return np.zeros_like(time_arr), 0.0, 0.0, 0

    dt_mean = float(np.mean(np.diff(time_arr)))
    if dt_mean <= 0:
        dt_mean = 0.05

    # Filtro de media móvil para atenuar ruido de alta frecuencia
    window = max(3, int(0.15 / dt_mean))
    smoothed = np.convolve(angle_arr, np.ones(window) / window, mode='same')

    # Restricción de frecuencia de pedaleo: máx ~170 RPM -> período mínimo ~0.35s
    min_dist = max(3, int(0.35 / dt_mean))
    rom = float(np.max(smoothed) - np.min(smoothed))
    prominence = max(4.0, rom * 0.20)

    peaks, _ = find_peaks(smoothed, distance=min_dist, prominence=prominence)

    if len(peaks) < 2:
        return np.zeros_like(time_arr), 0.0, 0.0, len(peaks)

    peak_times = time_arr[peaks]
    intervals = np.diff(peak_times)  # Segundos entre pedaladas consecutivas

    # Filtrar intervalos fuera del rango fisiológico de ciclismo (15 a 220 RPM)
    valid_mask = (intervals >= 0.27) & (intervals <= 4.0)
    if np.sum(valid_mask) < 1:
        return np.zeros_like(time_arr), 0.0, 0.0, 0

    valid_intervals = intervals[valid_mask]
    valid_mid_times = ((peak_times[:-1] + peak_times[1:]) / 2.0)[valid_mask]

    # Cadencia instantánea en revoluciones por minuto (RPM)
    inst_rpm = 60.0 / valid_intervals

    # Interpolar a lo largo de todo el vector de tiempo continuo
    rpm_series = np.interp(time_arr, valid_mid_times, inst_rpm)

    mean_rpm = float(np.mean(inst_rpm))
    std_rpm = float(np.std(inst_rpm))
    ciclos = int(len(valid_intervals))

    return rpm_series, mean_rpm, std_rpm, ciclos


def comparar_sesiones_dtw(csv_ref_path, csv_eval_path, output_img_path, target_col=None):
    print("======================================================================")
    print("   INICIANDO ANÁLISIS BIOMECÁNICO CON DYNAMIC TIME WARPING (DTW)      ")
    print("======================================================================")

    # 1. Cargar los datasets con resolución flexible de carpetas
    registros_dir = os.path.dirname(os.path.abspath(output_img_path))
    if os.path.basename(registros_dir).lower() in ["graficos", "csv_referencias"]:
        registros_dir = os.path.dirname(registros_dir)

    def resolver_ruta_csv(ruta_o_nombre):
        if os.path.isabs(ruta_o_nombre) and os.path.exists(ruta_o_nombre):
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
        return

    df_ref = pd.read_csv(csv_ref_path)
    df_eval = pd.read_csv(csv_eval_path)

    # Normalizar columnas de cadera para compatibilidad hacia atrás
    for df in [df_ref, df_eval]:
        if "Cadera(deg)" in df.columns:
            if "Cadera_Izq(deg)" not in df.columns:
                df["Cadera_Izq(deg)"] = df["Cadera(deg)"]
            if "Cadera_Der(deg)" not in df.columns:
                df["Cadera_Der(deg)"] = df["Cadera(deg)"]

    # Articulaciones posibles a analizar
    articulaciones_posibles = [
        "Cadera_Izq(deg)", "Cadera_Der(deg)", "Rodilla_Izq(deg)", "Tobillo_Izq(deg)", "Rodilla_Der(deg)", "Tobillo_Der(deg)",
        "Hombro_Izq(deg)", "Codo_Izq(deg)", "Hombro_Der(deg)", "Codo_Der(deg)"
    ]

    columnas_biomecanicas = [col for col in articulaciones_posibles if col in df_ref.columns and col in df_eval.columns]

    if len(columnas_biomecanicas) < 1:
        print("Error: No se encontraron columnas biomecánicas comunes entre ambos archivos CSV.")
        return

    print(f"* Cargadas {len(df_ref)} muestras de referencia y {len(df_eval)} muestras a evaluar.")
    print(f"* Articulaciones analizadas: {', '.join(columnas_biomecanicas)}")

    if target_col is None or target_col not in columnas_biomecanicas:
        target_col = "Rodilla_Izq(deg)" if "Rodilla_Izq(deg)" in columnas_biomecanicas else columnas_biomecanicas[0]

    # 2. Pipeline de Comparación Elástica por Articulación mediante Dynamic Time Warping (DTW)
    similitudes_individuales = {}
    maes_dtw = {}
    distancias_dtw = {}

    for col in columnas_biomecanicas:
        y_ref = df_ref[col].values
        y_eval = df_eval[col].values

        # Alineación temporal no lineal mediante FastDTW
        distancia_dtw, path = fastdtw(y_ref, y_eval, dist=euclidean)

        # Error Absoluto Medio (MAE) sobre los pares óptimamente alineados en el camino de warping
        mae_alineado = float(np.mean([abs(y_ref[i] - y_eval[j]) for i, j in path]))

        # Tolerancia dinámica basada en el Rango de Movimiento (ROM) de la referencia
        rom_ref = float(np.max(y_ref) - np.min(y_ref))
        desviacion_maxima = max(5.0, rom_ref * 0.3)  # 30% del ROM, mínimo 5°

        sim_articular = float(max(0.0, min(100.0, (1.0 - (mae_alineado / desviacion_maxima)) * 100.0)))

        similitudes_individuales[col] = sim_articular
        maes_dtw[col] = mae_alineado
        distancias_dtw[col] = float(distancia_dtw)

    # 3. Consolidación de Similitud Global y Variables de Compatibilidad JSON
    similitud = float(np.mean(list(similitudes_individuales.values())))

    # Variables legacy mantenidas en 0.0 para no romper las keys del JSON que recibe Unity
    r2 = 0.0
    mae_regression = 0.0
    rmse_regression = 0.0
    best_lag = 0

    if csv_ref_path == csv_eval_path or similitud >= 99.8:
        similitud = 100.0
        for col in columnas_biomecanicas:
            similitudes_individuales[col] = 100.0
            maes_dtw[col] = 0.0

    articulaciones_ordenadas = sorted(similitudes_individuales.items(), key=lambda x: x[1])
    desviacion_maxima_col = articulaciones_ordenadas[0][0]
    min_similitud = articulaciones_ordenadas[0][1]

    # Reporte en consola
    print("\n----------------------------------------------------------------------")
    print(f" RESULTADO DEL ANÁLISIS DTW Y CONGRUENCIA POSTURAL: {similitud:.2f}%")
    print("----------------------------------------------------------------------")

    print("\n* PORCENTAJE DE SIMILITUD POSTURAL POR ARTICULACIÓN (DTW):")
    for col in columnas_biomecanicas:
        print(f"  - {col:<20}: {similitudes_individuales[col]:.2f}% de parecido (MAE alineado DTW: {maes_dtw[col]:.2f}°)")

    print("\n* DIAGNÓSTICO ERGONÓMICO:")
    if similitud >= 90.0:
        print("  [PATRÓN ÓPTIMO] El pedaleo es cinemáticamente consistente con la referencia.")
    elif similitud >= 75.0:
        print(f"  [PATRÓN ESTÁNDAR] Desviaciones leves. Foco crítico en: {desviacion_maxima_col} ({min_similitud:.1f}%).")
    else:
        print(f"  [ANOMALÍA DETECTADA] Desviaciones severas. Articulación crítica: {desviacion_maxima_col} ({min_similitud:.1f}%).")
        print("  Se recomienda ajuste postural en la bicicleta (altura del sillín, retroceso o reach).")

    # 4. Cálculo de Cadencia de Pedaleo (RPM) y Análisis de Potencia
    time_ref = df_ref['Tiempo(s)'].values if 'Tiempo(s)' in df_ref.columns else (np.arange(len(df_ref)) * 0.05)
    time_eval = df_eval['Tiempo(s)'].values if 'Tiempo(s)' in df_eval.columns else (np.arange(len(df_eval)) * 0.05)

    # Seleccionar la articulación óptima para detección de ciclos de pedaleo
    col_cadencia = None
    for cand in ["Rodilla_Izq(deg)", "Rodilla_Der(deg)", "Cadera_Izq(deg)", "Cadera_Der(deg)", "Tobillo_Izq(deg)"]:
        if cand in df_ref.columns and cand in df_eval.columns:
            col_cadencia = cand
            break
    if col_cadencia is None:
        col_cadencia = target_col

    rpm_ref_full, ref_cad_mean, ref_cad_std, ref_cycles = calcular_cadencia_serie(time_ref, df_ref[col_cadencia].values)
    rpm_eval_full, eval_cad_mean, eval_cad_std, eval_cycles = calcular_cadencia_serie(time_eval, df_eval[col_cadencia].values)

    # Si es exactamente la misma sesión
    if csv_ref_path == csv_eval_path:
        eval_cad_mean = ref_cad_mean
        eval_cad_std = ref_cad_std
        eval_cycles = ref_cycles
        rpm_eval_full = rpm_ref_full.copy()

    delta_cad = eval_cad_mean - ref_cad_mean

    print("\n----------------------------------------------------------------------")
    print(" ANÁLISIS DE CADENCIA Y DINÁMICA DE PEDALEO")
    print("----------------------------------------------------------------------")
    print(f"* Articulación base de ciclo : {col_cadencia}")
    print(f"* Cadencia Sesión Referencia : {ref_cad_mean:.1f} ± {ref_cad_std:.1f} RPM ({ref_cycles} ciclos detectados)")
    print(f"* Cadencia Sesión Evaluada   : {eval_cad_mean:.1f} ± {eval_cad_std:.1f} RPM ({eval_cycles} ciclos detectados)")
    print(f"* Variación de Cadencia (Δ) : {delta_cad:+.1f} RPM")

    if eval_cad_mean >= 75.0 and eval_cad_mean <= 95.0:
        print("  [RANGO ÓPTIMO] La cadencia se ubica dentro de la zona de máxima eficiencia biomecánica y neuromuscular (75-95 RPM).")
    elif eval_cad_mean < 75.0 and eval_cad_mean > 0.0:
        print("  [CADENCIA BAJA] Cadencia inferior a 75 RPM. Se asocia a mayor torque/tensión articular patelofemoral por pedaleo atrancado.")
    elif eval_cad_mean > 95.0:
        print("  [CADENCIA ELEVADA] Cadencia superior a 95 RPM. Mayor requerimiento cardiovascular; vigilar rebotes pélvicos en el sillín.")
    else:
        print("  [AVISO] No se detectaron ciclos de pedaleo rítmicos suficientes para una estimación confiable.")

    print("\n----------------------------------------------------------------------")
    print(" ESTIMACIÓN DE POTENCIA MECÁNICA (WATTS)")
    print("----------------------------------------------------------------------")
    print("  [LIMITACIÓN DE HARDWARE - KINÉTICA VS CINEMÁTICA]")
    print("  La potencia mecánica instantánea (Potencia = Torque × Velocidad Angular)")
    print("  NO puede ser calculada directamente a partir de las grabaciones actuales.")
    print("  * Razón técnica: El sistema MoCap de la tesis utiliza sensores IMU inerciales")
    print("    que miden magnitudes CINEMÁTICAS (ángulos articulares, aceleraciones lineales y")
    print("    velocidades angulares). Sin embargo, la potencia requiere registrar magnitudes KINÉTICAS")
    print("    (fuerza tangencial aplicada o torque en Newtons-metro).")
    print("  * Requerimiento para medir Watts: Se requiere integrar potenciómetros con galgas")
    print("    extensométricas instalados en las bielas o pedales (ej. Favero Assioma, Garmin Rally,")
    print("    SRM) o un rodillo inteligente (smart trainer) con freno dinamométrico calibrado.")

    # 5. Generar y guardar gráficos comparativos en carpeta de sesión dinámica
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

        plt.title(f"{col} vs Tiempo(s) | Similitud DTW: {sim_col:.1f}%", fontsize=13, fontweight='bold')
        plt.xlabel("Tiempo(s)", fontsize=11)
        plt.ylabel(f"{col}", fontsize=11)
        plt.grid(True, linestyle='--', alpha=0.6)
        plt.legend(loc='upper right', framealpha=0.9, fontsize=10)
        plt.tight_layout()

        indiv_path = os.path.join(carpeta_sesion, f"grafica_{clean_name}_vs_Tiempo.png")
        plt.savefig(indiv_path, dpi=150)
        plt.close()
        print(f"  - Guardado: {nombre_sesion}/grafica_{clean_name}_vs_Tiempo.png")

    # B. Generar gráfica individual dedicada para Cadencia de Pedaleo vs Tiempo (ejes originales)
    plt.figure(figsize=(10, 5))
    plt.plot(time_ref, rpm_ref_full, label=f'Referencia (Media: {ref_cad_mean:.1f} RPM)', color='#1f77b4', linewidth=2.0)
    plt.plot(time_eval, rpm_eval_full, label=f'Evaluado (Media: {eval_cad_mean:.1f} RPM)', color='#ff7f0e', linestyle='--', linewidth=2.0)
    plt.axhspan(75, 95, color='green', alpha=0.15, label='Zona Óptima de Eficiencia (75-95 RPM)')
    if ref_cad_mean > 0:
        plt.axhline(ref_cad_mean, color='#1f77b4', linestyle=':', alpha=0.6)
    if eval_cad_mean > 0:
        plt.axhline(eval_cad_mean, color='#ff7f0e', linestyle=':', alpha=0.6)

    plt.title(f"Cadencia de Pedaleo vs Tiempo | Ref: {ref_cad_mean:.1f} RPM vs Eval: {eval_cad_mean:.1f} RPM (Δ: {delta_cad:+.1f} RPM)", fontsize=13, fontweight='bold')
    plt.xlabel("Tiempo(s)", fontsize=11)
    plt.ylabel("Cadencia (RPM)", fontsize=11)
    plt.grid(True, linestyle='--', alpha=0.6)
    plt.legend(loc='upper right', framealpha=0.9, fontsize=9)
    plt.tight_layout()

    cadencia_path = os.path.join(carpeta_sesion, "grafica_Cadencia_vs_Tiempo.png")
    plt.savefig(cadencia_path, dpi=150)
    plt.close()
    print(f"  - Guardado: {nombre_sesion}/grafica_Cadencia_vs_Tiempo.png")

    # C. Generar gráfica consolidada con subplots de todas las articulaciones + Cadencia de Pedaleo
    num_cols = len(columnas_biomecanicas)
    total_subplots = num_cols + 1  # Articulaciones + Cadencia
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

        ax.set_title(f"{col} vs Tiempo(s) (DTW: {sim_col:.1f}%)", fontsize=11, fontweight='bold')
        ax.set_xlabel("Tiempo(s)", fontsize=9)
        ax.set_ylabel(f"{col}", fontsize=9)
        ax.grid(True, linestyle='--', alpha=0.6)
        ax.legend(loc='best', fontsize=8)

    # Subplot específico para la Cadencia de Pedaleo
    r_cad = num_cols // ncols
    c_cad = num_cols % ncols
    ax_cad = axes[r_cad, c_cad]
    ax_cad.plot(time_ref, rpm_ref_full, label=f'Ref: {ref_cad_mean:.1f} RPM', color='#1f77b4', linewidth=1.8)
    ax_cad.plot(time_eval, rpm_eval_full, label=f'Eval: {eval_cad_mean:.1f} RPM', color='#ff7f0e', linestyle='--', linewidth=1.8)
    ax_cad.axhspan(75, 95, color='green', alpha=0.15, label='Óptimo (75-95 RPM)')
    ax_cad.set_title(f"Cadencia (RPM) vs Tiempo [Δ: {delta_cad:+.1f} RPM]", fontsize=11, fontweight='bold')
    ax_cad.set_xlabel("Tiempo(s)", fontsize=9)
    ax_cad.set_ylabel("Cadencia (RPM)", fontsize=9)
    ax_cad.grid(True, linestyle='--', alpha=0.6)
    ax_cad.legend(loc='best', fontsize=8)

    for idx in range(total_subplots, nrows * ncols):
        r = idx // ncols
        c = idx % ncols
        fig.delaxes(axes[r, c])

    plt.suptitle(
        f"Comparación Biomecánica Temporal con Dynamic Time Warping (DTW)\n"
        f"Similitud Global DTW: {similitud:.2f}% | Cadencia Eval: {eval_cad_mean:.1f} RPM",
        fontsize=14,
        fontweight='bold'
    )
    plt.tight_layout()

    consolidada_sesion_path = os.path.join(carpeta_sesion, "comparacion_biomecanica.png")
    plt.savefig(consolidada_sesion_path, dpi=150)
    plt.close()

    print(f"\n* Reporte consolidado guardado en: {nombre_sesion}/comparacion_biomecanica.png")
    print(f"* Ruta completa de sesión: {carpeta_sesion}")

    # 6. Exportar JSON estructurado para Unity / Frontend (manteniendo keys intactas)
    mocap_json = {
        "similitud": float(similitud),
        "r2_score": float(r2),
        "mae_regression": float(mae_regression),
        "rmse_regression": float(rmse_regression),
        "target_analizado": target_col,
        "lag_optimo": int(best_lag),
        "cadencia_referencia_rpm": round(float(ref_cad_mean), 1),
        "cadencia_evaluado_rpm": round(float(eval_cad_mean), 1),
        "cadencia_delta_rpm": round(float(delta_cad), 1),
        "potencia_disponible": False,
        "potencia_nota": "Requiere sensores de torque kinéticos (galgas extensométricas)",
        "nombre_sesion": nombre_sesion,
        "carpeta_graficos": carpeta_sesion,
        "importancias": similitudes_individuales
    }
    print(f"__JSON_DATA__:{json.dumps(mocap_json)}")
    print("======================================================================\n")


if __name__ == "__main__":
    if getattr(sys, 'frozen', False):
        base_dir = os.path.dirname(os.path.abspath(sys.executable))
    else:
        base_dir = os.path.dirname(os.path.abspath(__file__))

    csv_ref_name = "Sesion_Referencia.csv"
    csv_eval_name = "Sesion_Evaluado.csv"

    if len(sys.argv) >= 3:
        csv_ref_name = sys.argv[1]
        csv_eval_name = sys.argv[2]

    registros_dir = os.path.abspath(os.path.join(base_dir, "../Registros_MoCap"))
    img_out = os.path.join(registros_dir, "comparacion_biomecanica.png")

    comparar_sesiones_dtw(csv_ref_name, csv_eval_name, img_out)
