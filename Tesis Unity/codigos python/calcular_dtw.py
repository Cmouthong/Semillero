"""Compara los ángulos de dos sesiones sin depender de la entrada ni de la presentación."""

from dataclasses import dataclass

import numpy as np
import pandas as pd
from fastdtw import fastdtw
from scipy.spatial.distance import euclidean as _scipy_euclidean


TIEMPO = "Tiempo(s)"
CADERA_PROMEDIO = "Cadera(deg)"
CADERAS_LATERALES = ("Cadera_Izq(deg)", "Cadera_Der(deg)")
OTRAS_ARTICULACIONES = (
    "Rodilla_Izq(deg)", "Tobillo_Izq(deg)", "Rodilla_Der(deg)", "Tobillo_Der(deg)",
    "Hombro_Izq(deg)", "Codo_Izq(deg)", "Hombro_Der(deg)", "Codo_Der(deg)",
)
COLUMNAS_SESION = (TIEMPO, CADERA_PROMEDIO, *CADERAS_LATERALES, *OTRAS_ARTICULACIONES)
VERSION_CONTRATO = 1
MARCA_CONTINUIDAD = "ContinuidadV1"
CAMPOS_JSON_ANALIZADOR = ("similitud", "nombre_sesion", "carpeta_graficos", "importancias")


class DatosComparacionInvalidos(ValueError):
    """Las dos sesiones no aportan los datos necesarios para comparar."""


@dataclass(frozen=True)
class ComparacionArticular:
    referencia: np.ndarray
    evaluada: np.ndarray
    similitud: float
    mae: float


@dataclass(frozen=True)
class ComparacionDTW:
    similitud: float
    articulaciones: dict[str, ComparacionArticular]
    series_sin_comparar: tuple[str, ...]
    muestras_referencia: int
    muestras_evaluada: int
    tiempo_referencia: np.ndarray | None
    tiempo_evaluada: np.ndarray | None

    @property
    def total_series_referencia(self):
        return len(self.articulaciones) + len(self.series_sin_comparar)


def _numeros(serie):
    # Rechazar también booleanos de DataFrames construidos directamente, donde
    # pandas puede convertirlos en 0/1 al mezclarlos con valores numéricos.
    if pd.api.types.infer_dtype(serie) in ("boolean", "mixed", "mixed-integer"):
        serie = serie.astype(str)
    return pd.to_numeric(serie, errors="coerce")


def _leer_tiempo(df):
    if TIEMPO not in df.columns:
        return None
    tiempo = _numeros(df[TIEMPO]).to_numpy(dtype=float, copy=True, na_value=np.nan)
    if len(tiempo) < 2 or not np.isfinite(tiempo).all() or (tiempo[1:] < tiempo[:-1]).any():
        return None
    duracion = float(tiempo[-1]) - float(tiempo[0])
    if duracion <= 0 or not np.isfinite(duracion):
        return None
    return tiempo


def _euclidean(u, v):
    # SciPy no acepta escalares 0-D; FastDTW los usa para series unidimensionales.
    if np.ndim(u) == 0 and np.ndim(v) == 0:
        return float(abs(u - v))
    return float(_scipy_euclidean(np.atleast_1d(u), np.atleast_1d(v)))


def _angulos(df, columnas, etiqueta):
    if df.empty:
        raise DatosComparacionInvalidos(f"la sesión {etiqueta} no contiene muestras con ángulos para comparar.")
    derivar_cadera = CADERA_PROMEDIO in columnas and CADERA_PROMEDIO not in df.columns
    columnas_origen = columnas
    if derivar_cadera:
        columnas_origen = list(CADERAS_LATERALES) + [col for col in columnas if col != CADERA_PROMEDIO]
    datos = df[columnas_origen].apply(_numeros)
    permitidos = np.isfinite(datos)
    if MARCA_CONTINUIDAD in df.columns:
        if not df[MARCA_CONTINUIDAD].isin((1, "1")).all():
            raise DatosComparacionInvalidos(f"la sesión {etiqueta} tiene una marca de continuidad inválida.")
        permitidos |= df[columnas_origen].eq("")
    if not permitidos.to_numpy(dtype=bool, na_value=False).all():
        raise DatosComparacionInvalidos(f"la sesión {etiqueta} contiene muestras con ángulos no numéricos o no finitos.")
    if derivar_cadera:
        izquierda, derecha = CADERAS_LATERALES
        datos[CADERA_PROMEDIO] = datos[izquierda] / 2 + datos[derecha] / 2
    return datos


def calcular_dtw(df_ref: pd.DataFrame, df_eval: pd.DataFrame) -> ComparacionDTW:
    """Recibe DataFrames con encabezados de sesión, sin modificarlos."""
    columnas_comunes = df_ref.columns.intersection(df_eval.columns)
    caderas_comparables = [col for col in CADERAS_LATERALES if col in columnas_comunes]
    if len(caderas_comparables) < len(CADERAS_LATERALES) and all(
        CADERA_PROMEDIO in df.columns or all(col in df.columns for col in CADERAS_LATERALES)
        for df in (df_ref, df_eval)
    ):
        caderas_comparables = [CADERA_PROMEDIO]

    columnas = caderas_comparables + [col for col in OTRAS_ARTICULACIONES if col in columnas_comunes]
    if not columnas:
        raise DatosComparacionInvalidos("No se encontraron columnas biomecánicas comunes entre ambos archivos CSV.")

    caderas_referencia = [col for col in CADERAS_LATERALES if col in df_ref.columns]
    if len(caderas_referencia) == 2 and CADERA_PROMEDIO in caderas_comparables:
        caderas_referencia = [CADERA_PROMEDIO]
    elif len(caderas_referencia) < 2 and CADERA_PROMEDIO in df_ref.columns:
        # Un lateral aislado no representa el promedio, ni el promedio representa ese lado.
        caderas_referencia.insert(0, CADERA_PROMEDIO)
    series_referencia = caderas_referencia + [col for col in OTRAS_ARTICULACIONES if col in df_ref.columns]
    angulos_ref = _angulos(df_ref, columnas, "referencia")
    angulos_eval = _angulos(df_eval, columnas, "evaluada")
    articulaciones = {}
    for col in columnas:
        serie_ref = angulos_ref[col].to_numpy(dtype=float, copy=True, na_value=np.nan)
        serie_eval = angulos_eval[col].to_numpy(dtype=float, copy=True, na_value=np.nan)
        y_ref = serie_ref[np.isfinite(serie_ref)]
        y_eval = serie_eval[np.isfinite(serie_eval)]
        if not len(y_ref) or not len(y_eval):
            continue
        _, path = fastdtw(y_ref, y_eval, dist=_euclidean)
        mae_alineado = float(np.mean([abs(y_ref[i] - y_eval[j]) for i, j in path]))

        # Tolerancia del 30 % del rango de movimiento de la referencia, con mínimo de 5°.
        rom_ref = float(np.max(y_ref) - np.min(y_ref))
        desviacion_maxima = max(5.0, rom_ref * 0.3)
        similitud = float(max(0.0, min(100.0, (1.0 - (mae_alineado / desviacion_maxima)) * 100.0)))
        articulaciones[col] = ComparacionArticular(serie_ref, serie_eval, similitud, mae_alineado)

    if not articulaciones:
        raise DatosComparacionInvalidos("No hay series biomecánicas comunes con muestras observadas en ambos CSV.")

    return ComparacionDTW(
        similitud=float(np.mean([articulacion.similitud for articulacion in articulaciones.values()])),
        articulaciones=articulaciones,
        series_sin_comparar=tuple(col for col in series_referencia if col not in articulaciones),
        muestras_referencia=len(df_ref),
        muestras_evaluada=len(df_eval),
        tiempo_referencia=_leer_tiempo(df_ref),
        tiempo_evaluada=_leer_tiempo(df_eval),
    )
