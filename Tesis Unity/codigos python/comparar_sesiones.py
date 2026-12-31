import os
import sys
import json
import csv
import math
import re
from datetime import datetime
import pandas as pd
import numpy as np

from analizar_repeticiones import VARIABLE_PERFIL, analizar_sesion, cobertura_insuficiente
from calcular_dtw import CADERA_PROMEDIO, COLUMNAS_SESION, MARCA_CONTINUIDAD, DatosComparacionInvalidos, calcular_dtw


CAPACIDAD_CONTINUIDAD = "__SINCO_CONTINUIDAD_V1__"
NUMERO_CSV = re.compile(r"[+-]?(?:[0-9]+(?:\.[0-9]*)?|\.[0-9]+)(?:[eE][+-]?[0-9]+)?")
ID_CONTINUIDAD = re.compile(r"[0-9a-f]{32}")
SUFIJOS_EULER = ("_EulerX(deg)", "_EulerY(deg)", "_EulerZ(deg)")
CAMPO_CSV = r'(?:[^",\r\n]*|"(?:[^"]|"")*")'
REGISTRO_CSV = re.compile(CAMPO_CSV + "(?:," + CAMPO_CSV + ")*")


def leer_csv(ruta, etiqueta):
    # pandas puede tomar el primer campo sobrante como índice implícito.
    # Para ContinuidadV1 se leen y validan los registros sin esa inferencia.
    with open(ruta, encoding="utf-8-sig", newline="") as archivo:
        muestra = next((linea for linea in archivo if linea.strip()), "")
        archivo.seek(0)
        lector = registros_csv(archivo)
        columnas = []
        try:
            columnas, cabecera = next(lector, ([], ""))
            if MARCA_CONTINUIDAD in columnas:
                if not REGISTRO_CSV.fullmatch(cabecera):
                    raise ValueError("cabecera")
                return leer_continuidad(lector, columnas)
        except (csv.Error, ValueError) as error:
            if MARCA_CONTINUIDAD in columnas or any(c.strip('"\r\n') == MARCA_CONTINUIDAD for c in muestra.split(",")):
                raise DatosComparacionInvalidos(f"la sesión {etiqueta} tiene un CSV ContinuidadV1 inválido.") from error
    tipos_csv = dict.fromkeys(COLUMNAS_SESION, str)
    return pd.read_csv(ruta, dtype=tipos_csv, keep_default_na=False)


def registros_csv(archivo):
    partes = []

    def lineas():
        for linea in archivo:
            partes.append(linea)
            yield linea

    for fila in csv.reader(lineas(), strict=True):
        texto = "".join(partes).rstrip("\r\n")
        partes.clear()
        if texto.strip():
            yield fila, texto


def leer_continuidad(lector, columnas):
    if len(set(columnas)) != len(columnas) or "Tiempo(s)" not in columnas or any("\0" in c for c in columnas):
        raise ValueError("cabecera")
    indices = {nombre: i for i, nombre in enumerate(columnas)}
    tiempo = indices["Tiempo(s)"]
    marca = indices[MARCA_CONTINUIDAD]
    carga = indices.get("SinCargaExterna")
    id_columna = indices.get("IdContinuidad")
    medidas = [i for i, nombre in enumerate(columnas)
               if nombre in COLUMNAS_SESION[1:] or nombre.endswith(SUFIJOS_EULER)]
    if not medidas:
        raise ValueError("sin columnas de medida")
    ultimo = 0.0
    id_toma = None
    filas = []
    for fila, texto in lector:
        if len(fila) != len(columnas) or "\0" in texto or not REGISTRO_CSV.fullmatch(texto):
            raise ValueError("anchura o carácter NUL")
        presente = numero_continuidad(fila[tiempo])
        if presente < ultimo or fila[marca] != "1" or (carga is not None and fila[carga] != "1"):
            raise ValueError("reloj o marca")
        ultimo = presente
        fila[tiempo] = presente
        if id_columna is not None:
            actual = fila[id_columna]
            if not ID_CONTINUIDAD.fullmatch(actual) or (id_toma is not None and id_toma != actual):
                raise ValueError("identificador")
            id_toma = actual
        for i in medidas:
            if fila[i] != "":
                fila[i] = numero_continuidad(fila[i])
        filas.append(fila)
    return pd.DataFrame(filas, columns=columnas)


def numero_continuidad(valor):
    if not NUMERO_CSV.fullmatch(valor.strip(" \t\r\n\v\f")):
        raise ValueError("número inválido")
    numero = float(valor)
    if not math.isfinite(numero):
        raise ValueError("número no finito")
    return numero


MOTIVOS_REPETICIONES = {
    "sin_definicion": "no hay perfil con articulación y fases declaradas",
    "definicion_invalida": "la definición del perfil no es válida",
    "tiempo_ausente_o_invalido": "falta tiempo de sesión utilizable",
    "brecha_tiempo": "el tiempo de sesión contiene una brecha superior a 0.25 s",
    "principal_ausente": "falta la serie principal declarada",
    "principal_incompleta": "la serie principal tiene muestras ausentes o inválidas",
    "fila_desborda_cabecera": "hay filas con más campos que la cabecera",
    "sin_base": "no se observó la posición base declarada",
    "csv_no_legible": "no se pudo leer la señal para segmentar",
    "limite_salida": "el detalle excede el tamaño de reporte del auxiliar",
}
TITULO_MOVIMIENTO = "Rango de movimiento y diferencia bilateral (sesión evaluada)"
PREFIJO_MOVIMIENTO = "------SINCO_MOVIMIENTO_V1:"
PRESUPUESTO_EXTENSION = 48 * 1024
MOTIVOS_ROM = {
    "columna_ausente": "columna ausente",
    "cabecera_ambigua": "columna repetida en la cabecera",
    "muestras_invalidas": "faltan muestras o hay valores inválidos (requiere 0–180° finitos)",
}


def informe_repeticiones(datos):
    lineas = ["Repeticiones y tempo (sesión evaluada)"]
    principal = datos["principal"]
    if principal:
        origen = " · promedio de ambos lados" if datos["origen"] == "promedio_bilateral" else ""
        lineas.append(f"Serie principal: {principal}{origen}.")
    if datos["estado"] == "cobertura_insuficiente":
        lineas.append(f"Cobertura insuficiente: {MOTIVOS_REPETICIONES[datos['motivo']]}.")
    else:
        lineas.append(f"Cobertura disponible para la serie principal. Repeticiones completas: {len(datos['repeticiones'])}.")
        for borde in ("inicial", "final"):
            if datos[f"parcial_{borde}"]:
                lineas.append(f"Trayectoria parcial {borde} excluida.")
        for numero, repeticion in enumerate(datos["repeticiones"], 1):
            fases = repeticion["fases"]
            # Si alguna fase dura menos de 1 ms, conservar también los límites sin redondearlos a milisegundos.
            formato = "" if any(fase["duracion"] < 0.001 for fase in fases) else ".3f"
            tempo = " · ".join(f"{fase['etiqueta']} {fase['duracion']:{formato}} s" for fase in fases)
            lineas.append(f"{numero}. {repeticion['inicio']:{formato}}–{repeticion['fin']:{formato}} s"
                          f" ({repeticion['duracion']:{formato}} s): {tempo}.")
    lineas.append("Métricas descriptivas de una serie angular del avatar.")
    return "\n".join(lineas)


def publicar_repeticiones(mocap_json, csv_evaluado, configuracion):
    movimiento = None
    try:
        definicion = json.loads(configuracion)
    except (ValueError, RecursionError):
        datos = cobertura_insuficiente("definicion_invalida")
    else:
        datos, movimiento = analizar_sesion(csv_evaluado, definicion, COLUMNAS_SESION[1:])
    informe = informe_repeticiones(datos)
    # Dejar margen para las cuatro claves base dentro del límite de stdout de Unity (128 KiB).
    if len(informe.encode("utf-8")) + len(json.dumps(datos)) > PRESUPUESTO_EXTENSION:
        datos = cobertura_insuficiente("limite_salida", datos["principal"], datos["origen"])
        informe = informe_repeticiones(datos)
        movimiento = None
    print("\n" + informe)
    mocap_json["repeticiones"] = datos
    publicar_movimiento(datos, movimiento, csv_evaluado)


def informe_ciclo(numero, ciclo):
    muestras = ciclo["muestras"]
    lineas = [f"Repetición {numero} · {muestras} muestras (inicio y fin incluidos)"]
    for columna, rango in ciclo["series"].items():
        nombre = columna
        if columna == CADERA_PROMEDIO and rango.get("motivo") not in ("columna_ausente", "cabecera_ambigua"):
            nombre += " (promedio publicado)"
        cobertura = f"{rango['validas']}/{muestras}"
        if "motivo" in rango:
            detalle = f"sin ROM: {MOTIVOS_ROM[rango['motivo']]}"
        else:
            detalle = f"ROM mín. {rango['minimo']:.2f}°, máx. {rango['maximo']:.2f}°, amplitud {rango['amplitud']:.2f}°"
        lineas.append(f"  {nombre} · {cobertura}: {detalle}.")
    for articulacion, par in ciclo["pares"].items():
        cobertura = f"{par['validas']}/{muestras}"
        if "diferencia_media" in par:
            detalle = f"{par['diferencia_media']:.2f}°"
        else:
            lados = [f"{lado}: {MOTIVOS_ROM[rango['motivo']]}" for lado in ("Izq", "Der")
                     if "motivo" in (rango := ciclo["series"][f"{articulacion}_{lado}(deg)"])]
            detalle = "no disponible (" + "; ".join(lados) + ")"
        lineas.append(f"  {articulacion} · diferencia bilateral media · {cobertura}: {detalle}.")
    return "\n".join(lineas)


def publicar_movimiento(tempo, ciclos, csv_evaluado):
    nombre = json.dumps(os.path.basename(csv_evaluado), ensure_ascii=False)
    lineas = [
        TITULO_MOVIMIENTO,
        f"Origen: CSV de la sesión evaluada {nombre}. Métricas descriptivas; no evalúan técnica ni seguridad.",
        "Se exige cobertura completa por serie o par dentro de cada ciclo. "
        "La diferencia bilateral promedia |izquierda − derecha| de la misma fila, sin DTW ni ponderación por tiempo. "
        "El promedio de cadera no sustituye lados.",
    ]
    datos = {"estado": "disponible", "repeticiones": []}
    if ciclos is None:
        datos = {"estado": "sin_cobertura_repeticiones"}
        lineas.append("Sin métricas: no hay límites de repeticiones con cobertura disponible.")
    elif not tempo["repeticiones"]:
        lineas.append("Sin métricas: cero repeticiones completas.")
    else:
        detalle = []
        presupuesto = PRESUPUESTO_EXTENSION - len("\n".join(lineas).encode("utf-8")) - 256
        for numero, ciclo in enumerate(ciclos, 1):
            texto = informe_ciclo(numero, ciclo)
            presupuesto -= len(texto.encode("utf-8")) + len(json.dumps(ciclo)) + 3
            if presupuesto < 0:
                datos = {"estado": "limite_salida"}
                lineas.append("Sin métricas: el detalle excede el tamaño de reporte del auxiliar.")
                break
            datos["repeticiones"].append(ciclo)
            detalle.append(texto)
        else:
            lineas.extend(detalle)
    print("\n" + PREFIJO_MOVIMIENTO + json.dumps(datos))
    print("\n".join(lineas))


def duracion_legible(tiempo):
    if tiempo is None:
        return "no disponible"
    duracion = float(tiempo[-1]) - float(tiempo[0])
    return f"{duracion:.2f} s" if duracion >= 0.01 else "<0.01 s"


def comparar_sesiones_dtw(csv_ref_path, csv_eval_path, output_img_path, configuracion_repeticiones=None):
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

    try:
        df_ref = leer_csv(csv_ref_path, "referencia")
        df_eval = leer_csv(csv_eval_path, "evaluada")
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
    if configuracion_repeticiones is not None:
        publicar_repeticiones(mocap_json, csv_eval_path, configuracion_repeticiones)
    print(f"__JSON_DATA__:{json.dumps(mocap_json)}")
    print("======================================================================\n")
    return True


def imprimir_informe(comparacion, cobertura, duraciones, usar_tiempos):
    # Resumen al inicio: lo consume tanto la consola como Resultados de Unity.
    print(f"Similitud angular (DTW): {comparacion.similitud:.2f}%")
    print(cobertura)
    print(duraciones)
    print("El porcentaje mide parecido angular tras alinear las series. No mide el ritmo.")
    con_huecos = any(np.isnan(serie.referencia).any() or np.isnan(serie.evaluada).any()
                    for serie in comparacion.articulaciones.values())
    if con_huecos:
        print("DTW excluye las celdas sin muestras; las gráficas conservan esos huecos.")
    print()
    if comparacion.series_sin_comparar:
        nombres = [col.replace("(deg)", "").replace("_", " ") for col in comparacion.series_sin_comparar]
        print(f"Sin comparar de la referencia: {', '.join(nombres)}.")
    if CADERA_PROMEDIO in comparacion.articulaciones:
        print("Cadera: se compara el promedio bilateral una sola vez. No hay resultado por lado.")
    unidad = "Filas registradas" if con_huecos else "Muestras"
    print(f"\n{unidad}: {comparacion.muestras_referencia} de referencia y {comparacion.muestras_evaluada} de la sesión evaluada.")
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

        plt.plot(time_ref, y_ref, label=f'Referencia (Similitud DTW: {sim_col:.1f}%)', color='#1f77b4',
                 linewidth=2.0, marker='.' if np.isnan(y_ref).any() else None, markersize=3)
        plt.plot(time_eval, y_eval, label=f'Evaluado (Similitud DTW: {sim_col:.1f}%)', color='#ff7f0e',
                 linestyle='--', linewidth=2.0, marker='.' if np.isnan(y_eval).any() else None, markersize=3)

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

        ax.plot(time_ref, y_ref, label=f'Referencia (DTW: {sim_col:.1f}%)', color='#1f77b4', linewidth=1.8,
                marker='.' if np.isnan(y_ref).any() else None, markersize=3)
        ax.plot(time_eval, y_eval, label=f'Evaluado (DTW: {sim_col:.1f}%)', color='#ff7f0e', linestyle='--', linewidth=1.8,
                marker='.' if np.isnan(y_eval).any() else None, markersize=3)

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

    if len(sys.argv) == 5 and sys.argv[1] == "--continuidad-v1":
        print(CAPACIDAD_CONTINUIDAD, flush=True)
        csv_ref_name, csv_eval_name = sys.argv[3:5]
    elif len(sys.argv) >= 3:
        csv_ref_name = sys.argv[1]
        csv_eval_name = sys.argv[2]

    registros_dir = os.path.abspath(os.environ.get("SINCO_REGISTROS") or os.path.join(base_dir, "../Registros_MoCap"))
    img_out = os.path.join(registros_dir, "comparacion_biomecanica.png")

    sys.exit(0 if comparar_sesiones_dtw(csv_ref_name, csv_eval_name, img_out, os.environ.get(VARIABLE_PERFIL)) else 1)
