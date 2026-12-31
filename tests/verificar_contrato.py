"""Verifica el contrato de sesión C#/Python, CSV emitidos y casos heredados."""
import json
import math
import os
from pathlib import Path
import re
import subprocess
import sys
from tempfile import TemporaryDirectory

import pandas as pd


RAIZ = Path(__file__).resolve().parents[1]
FUENTE = RAIZ / "Tesis Unity" / "codigos python"
sys.path.insert(0, str(FUENTE))
try:
    from calcular_dtw import (
        CAMPOS_JSON_ANALIZADOR,
        COLUMNAS_SESION,
        VERSION_CONTRATO,
        calcular_dtw,
    )
finally:
    sys.path.pop(0)


SUFIJOS_EULER = ("_EulerX(deg)", "_EulerY(deg)", "_EulerZ(deg)")
FORMATO_TIEMPO = re.compile(r"^-?\d+\.\d{3}$")
FORMATO_VALOR = re.compile(r"^-?\d+\.\d{2}$")
PREFIJO_JSON = "__JSON_DATA__:"


def ejecutar_analizador(registros, referencia, evaluada, codigo=0):
    entorno = dict(os.environ)
    entorno.pop("SINCO_PERFIL_REPETICIONES", None)
    entorno["PYTHONIOENCODING"] = "utf-8"
    entorno["MPLBACKEND"] = "Agg"
    entorno["SINCO_REGISTROS"] = str(registros)
    resultado = subprocess.run(
        [sys.executable, "-B", FUENTE / "comparar_sesiones.py", referencia, evaluada],
        capture_output=True,
        encoding="utf-8",
        errors="replace",
        env=entorno,
        cwd=RAIZ,
    )
    assert resultado.returncode == codigo, resultado.stdout + resultado.stderr
    return resultado.stdout


def emitir_contrato(raiz):
    proyecto = RAIZ / "tests" / "ContinuidadToma.csproj"
    salida = raiz / "emitido"
    entorno = dict(os.environ)
    entorno.pop("PYTHONIOENCODING", None)
    entorno["DOTNET_NOLOGO"] = "1"
    entorno["DOTNET_CLI_TELEMETRY_OPTOUT"] = "1"
    entorno["DOTNET_SKIP_FIRST_TIME_EXPERIENCE"] = "1"
    resultado = subprocess.run(
        [
            "dotnet", "run", "--project", str(proyecto),
            "--artifacts-path", str(raiz / "artefactos"),
            "--", "--emitir", str(salida),
        ],
        capture_output=True,
        encoding="utf-8",
        errors="replace",
        env=entorno,
        cwd=RAIZ,
    )
    assert resultado.returncode == 0, resultado.stdout + resultado.stderr
    assert "[H-061] PASS" in resultado.stdout, resultado.stdout + resultado.stderr
    return salida


def sanitizar_sensor(nombre):
    return nombre.strip().replace(" ", "_").replace(",", "")


def verificar_contrato(contrato, emitido):
    assert contrato["version"] == VERSION_CONTRATO == 1
    assert contrato["versionDiagnostico"] == 1
    assert contrato["marcaSinCargaExterna"] == "SinCargaExterna"
    assert contrato["marcaContinuidad"] == "ContinuidadV1"
    assert contrato["columnasSesion"] == list(COLUMNAS_SESION)
    assert contrato["columnasAngulos"] == list(COLUMNAS_SESION[1:])
    assert contrato["camposJsonAnalizador"] == list(CAMPOS_JSON_ANALIZADOR)
    assert contrato["sufijosEuler"] == list(SUFIJOS_EULER)
    assert len(contrato["camposJsonAnalizador"]) == 4
    nombres = {archivo["nombre"] for archivo in contrato["archivos"]}
    assert nombres == {
        "sesion_completa.csv", "sesion_parcial.csv",
        "sesion_telemetria.csv", "sesion_cadera_derecha.csv", "sesion_continuidad.csv",
    }
    assert {ruta.name for ruta in emitido.iterdir()} == nombres | {"contrato.json"}


def verificar_csv(emitido, descriptor):
    ruta = emitido / descriptor["nombre"]
    crudo = ruta.read_bytes()
    assert not crudo.startswith(b"\xef\xbb\xbf"), descriptor["nombre"]
    texto = crudo.decode("utf-8")
    lineas = texto.splitlines()
    assert lineas, descriptor["nombre"]

    columnas_angulos = descriptor["columnasAngulos"]
    assert all(columna in COLUMNAS_SESION[1:] for columna in columnas_angulos)
    indices = [COLUMNAS_SESION.index(columna) for columna in columnas_angulos]
    assert indices == sorted(set(indices)), columnas_angulos

    sensores = descriptor["sensores"]
    esperadas = ["Tiempo(s)", *columnas_angulos]
    for sensor in sensores:
        saneado = sanitizar_sensor(sensor)
        esperadas.extend(f"{saneado}{sufijo}" for sufijo in SUFIJOS_EULER)
    if descriptor["sinCargaExterna"]:
        esperadas.append("SinCargaExterna")
    if descriptor["continuidad"]:
        esperadas.extend(("IdContinuidad", "ContinuidadV1"))
    assert descriptor["cabecera"] == ",".join(esperadas)
    assert lineas[0].split(",") == esperadas

    assert len(lineas) == descriptor["filas"] + 1
    ancho = len(esperadas)
    for numero_fila, linea in enumerate(lineas[1:]):
        campos = linea.split(",")
        assert len(campos) == ancho, (descriptor["nombre"], numero_fila, campos)
        assert FORMATO_TIEMPO.match(campos[0]), campos[0]
        assert float(campos[0]) >= 0 and math.isfinite(float(campos[0]))
        limite = ancho - int(descriptor["sinCargaExterna"]) - 2 * int(descriptor["continuidad"])
        for campo in campos[1:limite]:
            if descriptor["continuidad"] and numero_fila == 1:
                assert campo == "", campos
                continue
            assert FORMATO_VALOR.match(campo), (descriptor["nombre"], campo)
            assert math.isfinite(float(campo)), campo
        marcas = ["1"] if descriptor["sinCargaExterna"] else []
        if descriptor["continuidad"]:
            marcas.extend(("1234567890abcdef1234567890abcdef", "1"))
        assert campos[limite:] == marcas, campos
    assert float(lineas[1].split(",")[0]) == 0.0

    tipos = dict.fromkeys(COLUMNAS_SESION, str)
    df = pd.read_csv(ruta, dtype=tipos, keep_default_na=False)
    assert list(df.columns) == esperadas, list(df.columns)
    assert len(df) == descriptor["filas"]
    return df


def verificar_legados(raiz, cadera_derecha):
    legado_sin_tiempo = raiz / "legado_sin_tiempo.csv"
    legado_sin_tiempo.write_text(
        "Cadera(deg),Rodilla_Izq(deg),Euler_X,SinCargaExterna\n"
        "10,40,1,etiqueta\n20,50\n",
        encoding="utf-8",
    )
    tipos = dict.fromkeys(COLUMNAS_SESION, str)
    df = pd.read_csv(legado_sin_tiempo, dtype=tipos)
    comparacion = calcular_dtw(df, df)
    assert comparacion.similitud == 100
    assert comparacion.tiempo_referencia is None and comparacion.tiempo_evaluada is None
    assert list(comparacion.articulaciones) == ["Cadera(deg)", "Rodilla_Izq(deg)"]

    legado_lateral = raiz / "legado_lateral.csv"
    legado_lateral.write_text(
        "Cadera_Izq(deg),Cadera_Der(deg),Rodilla_Izq(deg),SinCargaExterna\n"
        "10,50,40,1\n20,60,50,1\n",
        encoding="utf-8",
    )
    df = pd.read_csv(legado_lateral, dtype=tipos)
    comparacion = calcular_dtw(df, df)
    assert comparacion.similitud == 100
    assert comparacion.tiempo_referencia is None and comparacion.tiempo_evaluada is None
    assert list(comparacion.articulaciones) == [
        "Cadera_Izq(deg)", "Cadera_Der(deg)", "Rodilla_Izq(deg)"
    ]
    comparacion_derecha = calcular_dtw(df, cadera_derecha)
    assert list(comparacion_derecha.articulaciones) == ["Cadera_Der(deg)"]

    bilateral = raiz / "legado_bilateral.csv"
    promedio = raiz / "legado_promedio.csv"
    bilateral.write_text(
        "Tiempo(s),Cadera_Izq(deg),Cadera_Der(deg),Rodilla_Izq(deg)\n"
        "0,10,50,40\n1,20,60,70\n",
        encoding="utf-8",
    )
    promedio.write_text(
        "Tiempo(s),Cadera(deg),Rodilla_Izq(deg)\n0,30,40\n1,40,70\n",
        encoding="utf-8",
    )
    df_bilateral = pd.read_csv(bilateral, dtype=tipos)
    df_promedio = pd.read_csv(promedio, dtype=tipos)
    for referencia, evaluada in ((df_bilateral, df_promedio), (df_promedio, df_bilateral)):
        comparacion = calcular_dtw(referencia, evaluada)
        assert comparacion.similitud == 100
        assert list(comparacion.articulaciones) == ["Cadera(deg)", "Rodilla_Izq(deg)"]
        assert comparacion.total_series_referencia == 2


def verificar_error_cli(registros, referencia, evaluada, mensaje):
    reporte = ejecutar_analizador(registros, referencia, evaluada, codigo=1)
    assert mensaje in reporte, reporte
    assert "__JSON_DATA__" not in reporte, reporte
    assert not (registros / "Graficos").exists()


def verificar_negativos(raiz, emitido):
    registros = raiz / "registros_negativos"
    completa = emitido / "sesion_completa.csv"
    parcial = emitido / "sesion_parcial.csv"
    sin_series_comunes = "columnas biomecánicas comunes"
    verificar_error_cli(registros, completa, emitido / "sesion_telemetria.csv", sin_series_comunes)
    verificar_error_cli(registros, parcial, emitido / "sesion_cadera_derecha.csv", sin_series_comunes)

    def escribir(nombre, contenido):
        ruta = raiz / nombre
        ruta.write_text(contenido, encoding="utf-8")
        return ruta

    casos = [
        ("sin_muestras", "Tiempo(s),Rodilla_Izq(deg)\n", "no contiene muestras"),
        ("no_finito", "Tiempo(s),Rodilla_Izq(deg),Codo_Der(deg)\n0,NaN,20\n1,41,20\n",
         "no numéricos o no finitos"),
        ("booleano_texto", "Tiempo(s),Rodilla_Izq(deg),Codo_Der(deg)\n0,True,20\n1,41,20\n",
         "no numéricos o no finitos"),
        ("fila_incompleta", "Tiempo(s),Rodilla_Izq(deg),Codo_Der(deg)\n0,40\n1,41,20\n",
         "no numéricos o no finitos"),
    ]
    for nombre, contenido, mensaje in casos:
        ruta = escribir(f"negativo_{nombre}.csv", contenido)
        verificar_error_cli(registros, completa, ruta, mensaje)

    cabecera = "Tiempo(s),Codo_Der(deg),S_EulerX(deg),ContinuidadV1\n"
    estrictos = [
        cabecera + "extra,0,10,0,1\n",
        cabecera + "0,10,0\n1,20,0,1\n",
        cabecera + "0,10,roto,1\n",
        cabecera + ",10,0,1\n",
        cabecera + "-0.1,10,0,1\n",
        cabecera + "1,10,0,1\n0,20,0,1\n",
        cabecera + "0,10,0,0\n",
        cabecera + '0,10,0,1"extra\n',
        cabecera.replace("Tiempo(s),", "") + "10,0,1\n",
        cabecera.rstrip() + ",nota,nota\n0,10,0,1,a,b\n",
        "Tiempo(s),Codo_Der(deg),IdContinuidad,ContinuidadV1\n0,10,1234567890abcdef1234567890abcdef,1\n"
        "1,20,0234567890abcdef1234567890abcdef,1\n",
    ]
    for i, contenido in enumerate(estrictos):
        ruta = escribir(f"continuidad_invalida_{i}.csv", contenido)
        verificar_error_cli(registros, completa, ruta, "CSV ContinuidadV1 inválido")
    sin_observaciones = escribir("continuidad_sin_observaciones.csv", cabecera + "0,,,1\n1,,0,1\n")
    verificar_error_cli(registros, completa, sin_observaciones, "No hay series biomecánicas comunes con muestras observadas")
    blancos = escribir("continuidad_blancos.csv", cabecera + "\v0,\v10,\f0,1\n1,\f20,0,1\n")
    assert "__JSON_DATA__:" in ejecutar_analizador(registros, completa, blancos)
    anterior = escribir("legado_campos_auxiliares.csv", "Codo_Der(deg),S_EulerX(deg),nota,nota\n10,roto,a,b\n20\n")
    assert "__JSON_DATA__:" in ejecutar_analizador(registros, completa, anterior)


def verificar_par_compatible(raiz, emitido, completa, parcial):
    comparacion = calcular_dtw(completa, parcial)
    comunes = ["Rodilla_Izq(deg)", "Tobillo_Izq(deg)", "Hombro_Der(deg)", "Codo_Der(deg)"]
    assert list(comparacion.articulaciones) == comunes
    assert comparacion.series_sin_comparar == (
        "Cadera(deg)", "Rodilla_Der(deg)", "Tobillo_Der(deg)", "Hombro_Izq(deg)", "Codo_Izq(deg)",
    )
    assert 0 < comparacion.similitud < 100
    assert comparacion.muestras_referencia == 4 and comparacion.muestras_evaluada == 3
    assert comparacion.tiempo_referencia is not None and comparacion.tiempo_evaluada is not None

    registros = raiz / "registros_script"
    reporte = ejecutar_analizador(
        registros, emitido / "sesion_completa.csv", emitido / "sesion_parcial.csv",
    )
    datos = json.loads(
        next(linea[len(PREFIJO_JSON):] for linea in reporte.splitlines() if linea.startswith(PREFIJO_JSON))
    )
    assert list(datos) == list(CAMPOS_JSON_ANALIZADOR), list(datos)
    assert set(datos) == {"similitud", "nombre_sesion", "carpeta_graficos", "importancias"}
    assert datos["similitud"] == comparacion.similitud, datos["similitud"]
    assert list(datos["importancias"]) == comunes
    assert "Cobertura de la referencia: 4 de 9 series angulares." in reporte
    assert Path(datos["carpeta_graficos"]).is_dir()
    assert Path(datos["carpeta_graficos"]).is_relative_to(registros)


def main():
    with TemporaryDirectory(prefix="mocap-contrato-") as temporal:
        raiz = Path(temporal)
        emitido = emitir_contrato(raiz)
        contrato = json.loads((emitido / "contrato.json").read_text(encoding="utf-8"))
        verificar_contrato(contrato, emitido)

        sesiones = {}
        for descriptor in contrato["archivos"]:
            sesiones[descriptor["nombre"]] = verificar_csv(emitido, descriptor)
            print(f"PASS: {descriptor['nombre']} coincide con el contrato y el lector Python.")
        assert list(sesiones["sesion_telemetria.csv"].columns) == [
            "Tiempo(s)", *(f"Cadera{sufijo}" for sufijo in SUFIJOS_EULER),
        ]
        derecha = sesiones["sesion_cadera_derecha.csv"]
        assert [columna for columna in derecha.columns if columna in COLUMNAS_SESION[1:]] == ["Cadera_Der(deg)"]

        verificar_par_compatible(
            raiz, emitido, sesiones["sesion_completa.csv"], sesiones["sesion_parcial.csv"],
        )
        print("PASS: par C# distinto con cobertura parcial y cuatro claves JSON del analizador.")
        continua = sesiones["sesion_continuidad.csv"]
        observada = sesiones["sesion_parcial.csv"].iloc[[0, 2]]
        con_hueco = calcular_dtw(observada, continua)
        assert con_hueco.similitud == 100
        assert all(math.isnan(serie.evaluada[1]) for serie in con_hueco.articulaciones.values())
        print("PASS H-080: el CSV de C# conserva los huecos que DTW no puntúa.")
        verificar_legados(raiz, derecha)
        print("PASS: CSV heredados sin tiempo, con campos ignorados y caderas laterales o promedio.")
        verificar_negativos(raiz, emitido)
        print("PASS: CLI rechaza pares sin series comunes y muestras inválidas sin __JSON_DATA__.")


if __name__ == "__main__":
    main()
