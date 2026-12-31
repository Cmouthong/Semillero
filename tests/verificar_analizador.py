"""Verifica el analizador DTW con archivos sintéticos en una carpeta aislada."""
import argparse
from concurrent.futures import ThreadPoolExecutor
from contextlib import redirect_stderr, redirect_stdout
import csv
from io import StringIO
import json
import math
import os
from pathlib import Path
import shutil
import subprocess
import sys
from tempfile import TemporaryDirectory

from verificar_repeticiones import PERFIL, SERIE, escribir_csv, verificar_repeticiones


def ejecutar(comando, *argumentos, codigo=0, registros=None, perfil=None):
    entorno = dict(os.environ, PYTHONIOENCODING="utf-8")
    entorno.pop("SINCO_REGISTROS", None)
    entorno.pop("SINCO_PERFIL_REPETICIONES", None)
    if perfil is not None:
        entorno["SINCO_PERFIL_REPETICIONES"] = perfil
    if registros is not None:
        entorno["SINCO_REGISTROS"] = str(registros)
    resultado = subprocess.run([*comando, *map(str, argumentos)], capture_output=True, encoding="utf-8", env=entorno)
    assert resultado.returncode == codigo, resultado.stdout + resultado.stderr
    return resultado.stdout


def verificar(comando, articulaciones, *argumentos, mensajes=(), sin_mensajes=(), registros=None, perfil=None):
    reporte = ejecutar(comando, *argumentos, registros=registros, perfil=perfil)
    for mensaje in mensajes:
        assert mensaje in reporte, reporte
    for mensaje in sin_mensajes:
        assert mensaje not in reporte, reporte
    prefijo = "__JSON_DATA__:"
    datos = json.loads(next(linea[len(prefijo):] for linea in reporte.splitlines() if linea.startswith(prefijo)))
    campos = {"similitud", "nombre_sesion", "carpeta_graficos", "importancias"}
    assert set(datos) == (campos | {"repeticiones"} if perfil is not None else campos), datos
    assert list(datos["importancias"]) == articulaciones, datos
    assert all(0 <= valor <= 100 for valor in datos["importancias"].values()), datos
    graficas = {ruta.name for ruta in Path(datos["carpeta_graficos"]).glob("*.png")}
    esperadas = {f"grafica_{col.removesuffix('(deg)')}_vs_Tiempo.png" for col in articulaciones}
    assert graficas == esperadas | {"comparacion_biomecanica.png"}, graficas
    assert "cadencia" not in reporte.casefold() and "pedaleo" not in reporte.casefold()
    return datos


def verificar_cli_repeticiones(comando, registros):
    evaluada = escribir_csv(registros / "Evaluada_repeticiones.csv")
    referencia = escribir_csv(registros / "Referencia_repeticiones.csv", [valor + 2 for valor in SERIE[:9]])
    columnas = [PERFIL["columnaPrincipal"]]
    legado = verificar(comando, columnas, referencia, evaluada)
    assert 0 < legado["similitud"] < 100, legado
    datos = verificar(comando, columnas, referencia, evaluada, perfil=json.dumps(PERFIL), mensajes=[
        "Repeticiones completas: 3.", "Trayectoria parcial inicial excluida.", "Trayectoria parcial final excluida.",
        "0.250–1.000 s (0.750 s): Descenso 0.250 s · Pausa 0.250 s · Ascenso 0.250 s.",
    ])
    assert len(datos["repeticiones"]["repeticiones"]) == 3, datos
    iguales = (datos["similitud"], datos["importancias"])
    assert iguales == (legado["similitud"], legado["importancias"]), datos
    # La referencia solo interviene en DTW, aunque su CSV tuviera otro número de ciclos.
    otra_ref = escribir_csv(registros / "Referencia_quieta.csv", [10] * 5)
    otra = verificar(comando, columnas, otra_ref, evaluada, perfil=json.dumps(PERFIL))
    assert otra["repeticiones"] == datos["repeticiones"] and otra["similitud"] != datos["similitud"], otra
    for configuracion, motivo, aviso in [
        ("{}", "sin_definicion", "no hay perfil"),
        ("{", "definicion_invalida", "la definición del perfil no es válida"),
        (json.dumps({**PERFIL, "columnaPrincipal": "Codo_Der(deg)"}), "principal_ausente", "falta la serie principal"),
    ]:
        parcial = verificar(comando, columnas, referencia, evaluada, perfil=configuracion,
                            mensajes=[f"Cobertura insuficiente: {aviso}"])
        assert parcial["repeticiones"]["motivo"] == motivo and "repeticiones" not in parcial["repeticiones"], parcial
        assert (parcial["similitud"], parcial["importancias"]) == iguales, parcial
    print("PASS H-062: CLI e informe aditivos, DTW idéntico y segmentación independiente de la referencia.")


def verificar_cli_cobertura_y_precision(comando, registros):
    referencia = escribir_csv(registros / "Referencia_codo_constante.csv", [10, 10, 10])
    evaluada = registros / "Evaluada_revision.csv"
    columnas = [PERFIL["columnaPrincipal"]]
    perfil = json.dumps(PERFIL)
    evaluada.write_text("Tiempo(s),Codo_Izq(deg)\n0,10,10\n0.125,50,10\n0.25,10,10\n", encoding="utf-8")
    legado = verificar(comando, columnas, referencia, evaluada)
    datos = verificar(comando, columnas, referencia, evaluada, perfil=perfil,
                      mensajes=["Cobertura insuficiente: hay filas con más campos que la cabecera."],
                      sin_mensajes=["Repeticiones completas:"])
    assert datos["similitud"] == legado["similitud"] == 100, datos
    assert datos["importancias"] == legado["importancias"], datos
    assert datos["repeticiones"] == {
        "estado": "cobertura_insuficiente", "principal": columnas[0],
        "origen": None, "motivo": "fila_desborda_cabecera",
    }, datos

    evaluada.write_text("Tiempo(s),Codo_Izq(deg)\n0,10\n0.0001,50\n0.0002,10\n", encoding="utf-8")
    datos = verificar(comando, columnas, referencia, evaluada, perfil=perfil,
                      mensajes=["0.0–0.0002 s (0.0002 s): Descenso 0.0001 s · Ascenso 0.0001 s."],
                      sin_mensajes=["0.000–0.000", "(0.000 s)", "Descenso 0.000 s", "Ascenso 0.000 s"])
    repeticion, = datos["repeticiones"]["repeticiones"]
    assert (repeticion["inicio"], repeticion["fin"], repeticion["duracion"]) == (0, 0.0002, 0.0002), datos
    assert [fase["duracion"] for fase in repeticion["fases"]] == [0.0001, 0.0001], datos
    print("PASS H-062: filas con campos sobrantes sin conteo e intervalos submilisegundo visibles.")


def leer_bloque(reporte, prefijo):
    linea, = [linea for linea in reporte.splitlines() if linea.startswith(prefijo)]
    return json.loads(linea[len(prefijo):])


def verificar_cli_movimiento(comando, registros):
    izq, der = "Codo_Izq(deg)", "Codo_Der(deg)"
    evaluada = registros / "ROM_evaluada.csv"
    evaluada.write_text(f"Tiempo(s),{izq},{der}\n0,10,17\n0.125,50,57\n0.25,10,17\n", encoding="utf-8")
    referencia = escribir_csv(registros / "ROM_referencia_unilateral.csv", [10, 40, 10])
    perfil = json.dumps(PERFIL)
    prefijo = "------SINCO_MOVIMIENTO_V1:"
    titulo = "Rango de movimiento y diferencia bilateral (sesión evaluada)"

    legado = ejecutar(comando, referencia, evaluada)
    base = leer_bloque(legado, "__JSON_DATA__:")
    assert list(base) == ["similitud", "nombre_sesion", "carpeta_graficos", "importancias"], base
    assert prefijo not in legado and titulo not in legado, legado
    reporte = ejecutar(comando, referencia, evaluada, perfil=perfil)
    dtw = leer_bloque(reporte, "__JSON_DATA__:")
    assert dtw["similitud"] == base["similitud"] and dtw["importancias"] == base["importancias"], dtw
    assert list(dtw["importancias"]) == [izq] and len(dtw["repeticiones"]["repeticiones"]) == 1, dtw
    movimiento = leer_bloque(reporte, prefijo)
    ciclo, = movimiento["repeticiones"]
    assert ciclo["series"][izq] == {"validas": 3, "minimo": 10, "maximo": 50, "amplitud": 40}, ciclo
    assert ciclo["series"][der] == {"validas": 3, "minimo": 17, "maximo": 57, "amplitud": 40}, ciclo
    assert ciclo["pares"]["Codo"] == {"validas": 3, "diferencia_media": 7}, ciclo
    for mensaje in (titulo, "CSV de la sesión evaluada", "no evalúan técnica ni seguridad",
                    "ROM mín. 10.00°, máx. 50.00°, amplitud 40.00°", "Codo · diferencia bilateral media · 3/3: 7.00°"):
        assert mensaje in reporte, reporte
    otra = ejecutar(comando, evaluada, evaluada, perfil=perfil)
    assert leer_bloque(otra, prefijo) == movimiento
    otro_dtw = leer_bloque(otra, "__JSON_DATA__:")
    assert otro_dtw["similitud"] == 100 != dtw["similitud"] and list(otro_dtw["importancias"]) == [izq, der]

    evaluada.write_text(f"Tiempo(s),{izq}\n0,10\n0.125,50\n0.25,10\n", encoding="utf-8")
    reporte = ejecutar(comando, referencia, evaluada, perfil=perfil)
    assert "Codo · diferencia bilateral media · 0/3: no disponible (Der: columna ausente)." in reporte, reporte
    ciclo, = leer_bloque(reporte, prefijo)["repeticiones"]
    assert "amplitud" in ciclo["series"][izq] and ciclo["series"][der]["motivo"] == "columna_ausente"
    assert ciclo["pares"]["Codo"] == {"validas": 0}, ciclo
    print("PASS H-063: ROM y diferencia angular con amplitudes iguales, unilateral, independencia de la referencia y CLI legado.")


def verificar_cobertura_movimiento(raiz, auxiliares):
    sys.path.insert(0, str(auxiliares))
    try:
        from comparar_sesiones import publicar_repeticiones, PREFIJO_MOVIMIENTO
    finally:
        sys.path.pop(0)
    archivo = raiz / "cobertura-rom.csv"
    izq, der = "Codo_Izq(deg)", "Codo_Der(deg)"
    cadera = "Cadera(deg)"

    def publicar(configuracion=PERFIL):
        datos = {}
        with redirect_stdout(StringIO()) as salida:
            publicar_repeticiones(datos, archivo, json.dumps(configuracion))
        informe = salida.getvalue()
        return datos["repeticiones"], leer_bloque(informe, PREFIJO_MOVIMIENTO), informe

    # Solo las tres muestras entre 0.1 y 0.3 cuentan. NaN/Inf fuera de esos límites no quitan cobertura.
    archivo.write_text(
        f"Tiempo(s),{izq},{der},{cadera},Hombro_Izq(deg),Hombro_Izq(deg),Rodilla_Izq(deg),Rodilla_Der(deg)\n"
        "0,45,NaN,Inf,10,11,80,80\n0.1,10,10,15,10,11,181,80\n0.18,50,50,65,10,11,60\n"
        "0.3,10,10,15,10,11,80,80\n0.4,45,Inf,NaN,10,11,80,80\n", encoding="utf-8",
    )
    tempo, movimiento, informe = publicar()
    repeticion, = tempo["repeticiones"]
    ciclo, = movimiento["repeticiones"]
    assert (repeticion["inicio"], repeticion["fin"], ciclo["muestras"]) == (0.1, 0.3, 3)
    assert ciclo["pares"]["Codo"] == {"validas": 3, "diferencia_media": 0}
    assert ciclo["series"][cadera] == {"validas": 3, "minimo": 15, "maximo": 65, "amplitud": 50}
    assert ciclo["pares"]["Cadera"] == {"validas": 0} and "promedio publicado" in informe
    assert ciclo["series"]["Hombro_Izq(deg)"] == {"validas": 0, "motivo": "cabecera_ambigua"}
    for lado in ("Izq", "Der"):
        assert ciclo["series"][f"Rodilla_{lado}(deg)"] == {"validas": 2, "motivo": "muestras_invalidas"}
    assert ciclo["pares"]["Rodilla"] == {"validas": 1} and "diferencia bilateral media · 1/3" in informe

    # Diferencia en instantes irregulares, incluyendo el límite; no se pondera por el tiempo.
    archivo.write_text(f"Tiempo(s),{izq},{der}\n0,10,10\n0.2,50,50\n0.25,10,40\n", encoding="utf-8")
    assert publicar()[1]["repeticiones"][0]["pares"]["Codo"] == {"validas": 3, "diferencia_media": 10}
    for valor in ("NaN", "Inf", "", "-1"):
        archivo.write_text(f"Tiempo(s),{izq},{der}\n0,10,10\n0.2,50,50\n0.25,10,{valor}\n", encoding="utf-8")
        _, movimiento, _ = publicar()
        ciclo, = movimiento["repeticiones"]
        assert ciclo["series"][der] == {"validas": 2, "motivo": "muestras_invalidas"}
        assert ciclo["series"][izq]["amplitud"] == 40 and ciclo["pares"]["Codo"] == {"validas": 2}

    laterales = "Cadera_Izq(deg),Cadera_Der(deg)"
    perfil_cadera = {**PERFIL, "columnaPrincipal": cadera}
    archivo.write_text(f"Tiempo(s),{laterales}\n0,10,10\n0.125,40,60\n0.25,10,10\n", encoding="utf-8")
    tempo, movimiento, informe = publicar(perfil_cadera)
    assert tempo["origen"] == "promedio_bilateral" and "Serie principal: Cadera(deg) · promedio de ambos lados." in informe
    ciclo, = movimiento["repeticiones"]
    assert ciclo["series"][cadera] == {"validas": 0, "motivo": "columna_ausente"}
    assert "Cadera(deg) · 0/3: sin ROM: columna ausente." in informe and "promedio publicado" not in informe

    archivo.write_text(f"Tiempo(s),{izq}\n0,10\n0.1,10\n", encoding="utf-8")
    assert publicar()[1] == {"estado": "disponible", "repeticiones": []}
    assert publicar({})[1] == {"estado": "sin_cobertura_repeticiones"}
    archivo.write_text(f"{izq}\n10\n50\n10\n", encoding="utf-8")
    assert publicar()[1] == {"estado": "sin_cobertura_repeticiones"}

    archivo.write_text(f"Tiempo(s),{izq}\n" + "".join(f"{i / 8},{50 if i % 2 else 10}\n" for i in range(81)),
                       encoding="utf-8")
    tempo, movimiento, informe = publicar()
    assert len(tempo["repeticiones"]) == 40 and movimiento == {"estado": "limite_salida"}
    assert "Repeticiones completas: 40." in informe and "ROM mín." not in informe
    assert len(informe.encode("utf-8")) + len(json.dumps(tempo)) < 128 * 1024
    print("PASS H-063: cobertura por ciclo y par, caderas publicada/legada, límites, cero ciclos y presupuesto independiente.")


def verificar_cadera_larga(comando, registros):
    # Con 22 columnas, esta última fila cae en otro bloque del parser de pandas 2.3.
    primer_bloque = 32_768
    cadera_booleana = registros / "Cadera_booleana_larga.csv"
    extras = ",".join(f"Euler_{i}" for i in range(18))
    ceros = ",0" * 18
    with cadera_booleana.open("w", encoding="utf-8") as archivo:
        archivo.write(f"Tiempo(s),Cadera_Izq(deg),Cadera_Der(deg),Rodilla_Izq(deg),{extras}\n")
        archivo.writelines(f"{i},True,30,40{ceros}\n" for i in range(primer_bloque))
        archivo.write(f"{primer_bloque},15,30,40{ceros}\n")

    promedio_erroneo = registros / "Cadera_promedio_largo_erroneo.csv"
    with promedio_erroneo.open("w", encoding="utf-8") as archivo:
        archivo.write("Tiempo(s),Cadera(deg),Rodilla_Izq(deg)\n")
        archivo.writelines(f"{i},15.5,40\n" for i in range(primer_bloque))
        archivo.write(f"{primer_bloque},22.5,40\n")
    reporte = ejecutar(comando, cadera_booleana, promedio_erroneo, codigo=1)
    assert "no numéricos o no finitos" in reporte and "__JSON_DATA__:" not in reporte, reporte

    rodilla = registros / "Rodilla_comun.csv"
    rodilla.write_text("Tiempo(s),Rodilla_Izq(deg)\n0,40\n", encoding="utf-8")
    datos = verificar(comando, ["Rodilla_Izq(deg)"], cadera_booleana, rodilla)
    assert datos["similitud"] == 100, datos


def verificar_calculo(aislado):
    salida = StringIO()
    sys.path.insert(0, str(aislado))
    try:
        with redirect_stdout(salida), redirect_stderr(salida):
            from calcular_dtw import DatosComparacionInvalidos, calcular_dtw
    finally:
        sys.path.pop(0)
    from pandas import DataFrame
    from pandas.testing import assert_frame_equal

    cadera = "Cadera(deg)"
    rodilla = "Rodilla_Izq(deg)"
    codo = "Codo_Der(deg)"
    referencia = DataFrame({
        codo: ["sin dato"] * 3,
        rodilla: [40, 40, 40],
        "Cadera_Der(deg)": ["20", "70", "20"],
        "Cadera_Izq(deg)": ["0", "50", "0"],
        "Tiempo(s)": ["5", "5", "7"],
    })
    evaluada = DataFrame({
        rodilla: [41, 41, 41, 41],
        cadera: [12, 12, 62, 12],
        "Tiempo(s)": [30, 33, 36, 40],
    })
    ref_original = referencia.copy(deep=True)
    eval_original = evaluada.copy(deep=True)
    with redirect_stdout(salida), redirect_stderr(salida):
        resultado = calcular_dtw(referencia, evaluada)
        sin_tiempo = calcular_dtw(referencia, evaluada.assign(**{"Tiempo(s)": [30, 33, 40, 36]}))
        for invalida, mensaje in [
            (evaluada.iloc[:0], "evaluada no contiene muestras"),
            (evaluada.assign(**{cadera: [True, 12, 62, 12]}), "no numéricos o no finitos"),
            (evaluada[[cadera]].rename(columns={cadera: "Euler"}), "columnas biomecánicas comunes"),
        ]:
            try:
                calcular_dtw(referencia, invalida)
            except DatosComparacionInvalidos as error:
                assert mensaje in str(error), error
            else:
                raise AssertionError(f"Se esperaba el diagnóstico: {mensaje}")

    assert not salida.getvalue(), salida.getvalue()
    assert not any(nombre.split(".")[0] == "matplotlib" for nombre in sys.modules)
    assert list(resultado.articulaciones) == [cadera, rodilla]
    assert resultado.series_sin_comparar == (codo,) and resultado.total_series_referencia == 3
    assert (resultado.muestras_referencia, resultado.muestras_evaluada) == (3, 4)
    assert resultado.tiempo_referencia.tolist() == [5, 5, 7]
    assert resultado.tiempo_evaluada.tolist() == [30, 33, 36, 40]
    assert sin_tiempo.tiempo_evaluada is None and sin_tiempo.tiempo_referencia.tolist() == [5, 5, 7]
    assert sin_tiempo.similitud == resultado.similitud

    cadera_dtw = resultado.articulaciones[cadera]
    rodilla_dtw = resultado.articulaciones[rodilla]
    assert cadera_dtw.referencia.tolist() == [10, 60, 10]
    assert cadera_dtw.evaluada.tolist() == [12, 12, 62, 12]
    assert cadera_dtw.mae == 2 and math.isclose(cadera_dtw.similitud, 86.66666666666667)
    assert rodilla_dtw.mae == 1 and rodilla_dtw.similitud == 80
    assert math.isclose(resultado.similitud, 83.33333333333333)
    cadera_dtw.evaluada[0] = 0
    resultado.tiempo_evaluada[0] = 0
    assert_frame_equal(referencia, ref_original)
    assert_frame_equal(evaluada, eval_original)
    print("PASS: cálculo directo sin Matplotlib, MAE y DTW, cobertura, tiempos y entradas intactas.")


def main(ejecutable):
    fuente = Path(__file__).resolve().parents[1] / "Tesis Unity" / "codigos python"
    recursos = fuente.parent / "Assets" / "Resources" / "PerfilesEjercicio"
    with TemporaryDirectory(prefix="mocap-analizador-") as raiz:
        raiz = Path(raiz)
        auxiliares = raiz / "codigos python"
        auxiliares.mkdir()
        registros = raiz / "Registros_MoCap"
        generador = shutil.copy2(fuente / "generar_datos_prueba.py", auxiliares)
        if ejecutable:
            comando = [shutil.copy2(ejecutable, auxiliares)]
        else:
            shutil.copy2(fuente / "calcular_dtw.py", auxiliares)
            shutil.copy2(fuente / "analizar_repeticiones.py", auxiliares)
            comando = [sys.executable, shutil.copy2(fuente / "comparar_sesiones.py", auxiliares)]
            verificar_calculo(auxiliares)
            verificar_repeticiones(raiz, recursos, auxiliares)
            verificar_cobertura_movimiento(raiz, auxiliares)
        ejecutar([sys.executable, generador])
        verificar_cli_repeticiones(comando, registros)
        verificar_cli_cobertura_y_precision(comando, registros)
        verificar_cli_movimiento(comando, registros)
        empuje = ["Hombro_Izq(deg)", "Codo_Izq(deg)", "Hombro_Der(deg)", "Codo_Der(deg)"]
        datos = verificar(comando, empuje)
        assert 0 < datos["similitud"] < 100, datos
        datos_usuario = raiz / "Datos de sesión"
        antigua = registros / "Ejemplo_sintetico_referencia.csv"
        original = antigua.read_bytes()
        anteriores = set((registros / "Graficos").iterdir())
        with ThreadPoolExecutor(max_workers=2) as paralelo:
            trabajos = [paralelo.submit(verificar, comando, empuje, antigua, antigua, registros=datos_usuario)
                        for _ in range(2)]
            destinos = {Path(trabajo.result()["carpeta_graficos"]) for trabajo in trabajos}
        assert len(destinos) == 2 and all(ruta.parent == datos_usuario / "Graficos" for ruta in destinos), destinos
        assert set((registros / "Graficos").iterdir()) == anteriores
        assert antigua.read_bytes() == original
        for referencia in recursos.glob("*.csv"):
            columnas = referencia.read_text(encoding="utf-8").splitlines()[0].split(",")[1:]
            datos = verificar(comando, columnas, referencia, referencia)
            assert datos["similitud"] == 100, datos

        banca_plana = recursos / "Ejemplo sintetico - Press banca.csv"
        with banca_plana.open(encoding="utf-8", newline="") as archivo:
            filas = list(csv.DictReader(archivo))
        for codo in ("Codo_Izq(deg)", "Codo_Der(deg)"):
            angulos = [float(fila[codo]) for fila in filas]
            assert angulos[0] == angulos[-1] == min(angulos) and max(angulos) > angulos[0], (codo, angulos)

        una_fila = registros / "AnalisisPedaleo_una_fila.csv"
        una_fila.write_text("Tiempo(s),Rodilla_Izq(deg)\n0.016,42\n", encoding="utf-8")
        datos = verificar(comando, ["Rodilla_Izq(deg)"], una_fila, una_fila, mensajes=[
            "Duración registrada: referencia no disponible; evaluada no disponible.",
        ])
        assert datos["similitud"] == 100, datos
        angular_ref = registros / "DTW_referencia.csv"
        angular_eval = registros / "DTW_evaluada.csv"
        angular_ref.write_text("Tiempo(s),Codo_Der(deg),Rodilla_Izq(deg),Cadera_Izq(deg),Cadera_Der(deg)\n"
                               "5,n/a,40,0,20\n5,n/a,40,50,70\n7,n/a,40,0,20\n", encoding="utf-8")
        angular_eval.write_text("Tiempo(s),Rodilla_Izq(deg),Cadera(deg)\n"
                                "30,41,12\n33,41,12\n36,41,62\n40,41,12\n", encoding="utf-8")
        datos = verificar(comando, ["Cadera(deg)", "Rodilla_Izq(deg)"], angular_ref, angular_eval, mensajes=[
            "Similitud angular (DTW): 83.33%",
            "Cobertura de la referencia: 2 de 3 series angulares.",
            "Duración registrada: referencia 2.00 s; evaluada 10.00 s.",
            "Sin comparar de la referencia: Codo Der.",
            "86.67% de parecido (MAE alineado DTW: 2.00°)",
            "80.00% de parecido (MAE alineado DTW: 1.00°)",
        ])
        assert math.isclose(datos["similitud"], 83.33333333333333), datos

        perdida = registros / "H080.csv"
        perdida.write_text("Tiempo(s),Rodilla_Izq(deg),Cadera(deg),ContinuidadV1\n"
                           "0,40,,1\n0.1,,,1\n0.5,40,,1\n0.6,,,1\n", encoding="utf-8")
        argumentos_continuidad = ("--continuidad-v1", raiz / "sondeo-no-es-un-csv", angular_ref, perdida)
        datos = verificar(comando, ["Rodilla_Izq(deg)"], *argumentos_continuidad, mensajes=[
            "__SINCO_CONTINUIDAD_V1__\n",
            "Cobertura de la referencia: 1 de 3 series angulares.",
            "DTW excluye las celdas sin muestras",
        ])
        assert datos["similitud"] == 100, datos
        perdida.write_text("Tiempo(s),Rodilla_Izq(deg),ContinuidadV1\n0,,1\n0.5,,1\n", encoding="utf-8")
        reporte = ejecutar(comando, *argumentos_continuidad, codigo=1)
        assert reporte.startswith("__SINCO_CONTINUIDAD_V1__\n"), reporte
        assert "No hay series biomecánicas comunes con muestras observadas" in reporte, reporte
        assert "__JSON_DATA__:" not in reporte, reporte
        for valor in ("NaN", "Inf", "texto"):
            perdida.write_text(f"Tiempo(s),Rodilla_Izq(deg),ContinuidadV1\n0,{valor},1\n0.5,40,1\n", encoding="utf-8")
            reporte = ejecutar(comando, angular_ref, perdida, codigo=1)
            assert "CSV ContinuidadV1 inválido" in reporte and "__JSON_DATA__:" not in reporte, reporte

        dos_filas = registros / "AnalisisPedaleo_dos_filas.csv"
        dos_filas.write_text("Tiempo(s),Rodilla_Izq(deg)\n0.016,40\n0.032,42\n", encoding="utf-8")
        datos = verificar(comando, ["Rodilla_Izq(deg)"], una_fila, dos_filas)
        assert 0 < datos["similitud"] < 100, datos

        solo_cabecera = registros / "AnalisisPedaleo_solo_cabecera.csv"
        solo_cabecera.write_text("Tiempo(s),Rodilla_Izq(deg)\n", encoding="utf-8")
        reporte = ejecutar(comando, solo_cabecera, una_fila, codigo=1)
        assert "no contiene muestras" in reporte and "__JSON_DATA__:" not in reporte, reporte

        no_finita = registros / "AnalisisPedaleo_no_finita.csv"
        no_finita.write_text("Tiempo(s),Rodilla_Izq(deg)\n0.016,NaN\n", encoding="utf-8")
        reporte = ejecutar(comando, no_finita, una_fila, codigo=1)
        assert "no numéricos o no finitos" in reporte and "__JSON_DATA__:" not in reporte, reporte

        legado = registros / "AnalisisPedaleo_sintetico.csv"
        legado.write_text("Tiempo(s),Cadera(deg),Rodilla_Izq(deg),SinCargaExterna\n0,5,4,1\n1,40,49,1\n",
                          encoding="utf-8")
        verificar(comando, ["Cadera(deg)", "Rodilla_Izq(deg)"],
                  recursos / "Ejemplo sintetico - Sentadilla.csv", legado)
        cadera_bilateral = registros / "Cadera_bilateral.csv"
        cadera_bilateral.write_text(
            "Tiempo(s),Cadera_Izq(deg),Cadera_Der(deg),Rodilla_Izq(deg)\n0,10,50,40\n1,20,60,70\n",
            encoding="utf-8",
        )
        cadera_promedio = registros / "Cadera_promedio.csv"
        cadera_promedio.write_text("Tiempo(s),Cadera(deg),Rodilla_Izq(deg)\n0,30,40\n1,40,70\n", encoding="utf-8")
        for referencia, evaluada in [(cadera_bilateral, cadera_promedio), (cadera_promedio, cadera_bilateral)]:
            datos = verificar(comando, ["Cadera(deg)", "Rodilla_Izq(deg)"], referencia, evaluada, mensajes=[
                "Cobertura de la referencia: 2 de 2 series angulares.",
                "Cadera: se compara el promedio bilateral una sola vez.",
            ])
            assert datos["similitud"] == 100, datos

        lado_izq = registros / "Cadera_izquierda_tiempo_invalido.csv"
        lado_izq.write_text("Tiempo(s),Cadera_Izq(deg)\n1,10\nTrue,20\n", encoding="utf-8")
        datos = verificar(comando, ["Cadera_Izq(deg)"], cadera_bilateral, lado_izq, mensajes=[
            "Cobertura de la referencia: 1 de 3 series angulares.",
            "Duración registrada: referencia 1.00 s; evaluada no disponible.",
            "Sin comparar de la referencia: Cadera Der, Rodilla Izq.",
            "Las gráficas usan el número de muestra",
        ])
        assert datos["similitud"] == 100, datos

        cadera_mixta = registros / "Cadera_promedio_y_un_lado.csv"
        cadera_mixta.write_text("Tiempo(s),Cadera(deg),Cadera_Izq(deg)\n0,30,10\n1,40,20\n", encoding="utf-8")
        for evaluada, incluida, ausente in [(lado_izq, "Cadera_Izq(deg)", "Cadera"),
                                            (cadera_promedio, "Cadera(deg)", "Cadera Izq")]:
            datos = verificar(comando, [incluida], cadera_mixta, evaluada, mensajes=[
                "Cobertura de la referencia: 1 de 2 series angulares.",
                f"Sin comparar de la referencia: {ausente}.",
            ])
            assert datos["similitud"] == 100, datos

        empuje_bilateral = registros / "Empuje_bilateral.csv"
        empuje_bilateral.write_text("Tiempo(s),Codo_Izq(deg),Codo_Der(deg)\n5,10,10\n6,75,75\n7,10,10\n",
                                   encoding="utf-8")
        empuje_lento = registros / "Empuje_lento.csv"
        empuje_lento.write_text("Tiempo(s),Codo_Izq(deg)\n30,10\n40,75\n50,10\n", encoding="utf-8")
        datos = verificar(comando, ["Codo_Izq(deg)"], empuje_bilateral, empuje_lento, mensajes=[
            "Cobertura de la referencia: 1 de 2 series angulares.",
            "Duración registrada: referencia 2.00 s; evaluada 20.00 s.",
            "Sin comparar de la referencia: Codo Der.",
            "No mide el ritmo.",
        ])
        assert datos["similitud"] == 100, datos
        empuje_lento.write_text("Tiempo(s),Codo_Izq(deg)\n30,10\n50,75\n40,10\n", encoding="utf-8")
        datos = verificar(comando, ["Codo_Izq(deg)"], empuje_bilateral, empuje_lento, mensajes=[
            "Duración registrada: referencia 2.00 s; evaluada no disponible.",
        ])
        assert datos["similitud"] == 100, datos

        cadera_booleana = registros / "Cadera_booleana.csv"
        cadera_booleana.write_text(
            "Tiempo(s),Cadera_Izq(deg),Cadera_Der(deg),Rodilla_Izq(deg)\n0,True,50,40\n1,False,60,70\n",
            encoding="utf-8",
        )
        promedio_erroneo = registros / "Cadera_promedio_erroneo.csv"
        promedio_erroneo.write_text("Tiempo(s),Cadera(deg),Rodilla_Izq(deg)\n0,25.5,40\n1,30,70\n", encoding="utf-8")
        for evaluada in (promedio_erroneo, cadera_bilateral):
            reporte = ejecutar(comando, cadera_booleana, evaluada, codigo=1)
            assert "no numéricos o no finitos" in reporte and "__JSON_DATA__:" not in reporte, reporte
        verificar(comando, ["Rodilla_Izq(deg)"], cadera_booleana, dos_filas)
        verificar_cadera_larga(comando, registros)

        otro_legado = raiz / legado.name
        otro_legado.write_text("Cadera(deg)\n20\n30\n", encoding="utf-8")
        datos = verificar(comando, ["Cadera(deg)"], legado, otro_legado, mensajes=[
            "Duración registrada: referencia 1.00 s; evaluada no disponible.",
        ])
        assert datos["similitud"] < 100 and legado.read_text().endswith("1,40,49,1\n"), datos
        reporte = ejecutar(comando, raiz / "inexistente" / legado.name, legado, codigo=1)
        assert "no existe" in reporte and "__JSON_DATA__:" not in reporte, reporte
        reporte = ejecutar(comando, registros / "Ejemplo_sintetico_referencia.csv", legado, codigo=1)
        assert "columnas biomecánicas comunes" in reporte and "__JSON_DATA__:" not in reporte, reporte
    print("PASS: DTW de los perfiles y ejemplos, CSV legado, gráficas, JSON y errores de entrada.")


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--ejecutable", type=Path)
    main(parser.parse_args().ejecutable)
