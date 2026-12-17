"""Segmenta el CSV evaluado por la articulación declarada, sin UI ni DTW."""
import csv
from dataclasses import dataclass
import math


VARIABLE_PERFIL = "SINCO_PERFIL_REPETICIONES"
CADERA = "Cadera(deg)"
LATERALES_CADERA = ("Cadera_Izq(deg)", "Cadera_Der(deg)")
COLUMNAS_PRINCIPALES = {
    CADERA, *LATERALES_CADERA,
    *(f"{articulacion}_{lado}(deg)" for articulacion in ("Rodilla", "Tobillo", "Hombro", "Codo")
      for lado in ("Izq", "Der")),
}
BRECHA_MAXIMA = 0.25
PAUSA_MINIMA = 0.25
BANDA_PAUSA = 3.0
TOLERANCIA_TIEMPO = 1e-9  # Redondeo binario en diferencias de tiempos del CSV.


@dataclass(frozen=True)
class Definicion:
    columnaPrincipal: str
    sentido: int
    anguloBase: float
    toleranciaBase: float
    excursionMinima: float
    faseIda: str
    faseVuelta: str


def cobertura_insuficiente(motivo, principal=None, origen=None):
    return {"estado": "cobertura_insuficiente", "motivo": motivo,
            "principal": principal, "origen": origen}


def _etiqueta(valor):
    return (isinstance(valor, str) and 1 <= len(valor.strip()) <= 40
            and all(caracter.isprintable() for caracter in valor))


def _definicion(datos):
    if not isinstance(datos, dict):
        return None
    try:
        perfil = Definicion(**datos)
    except TypeError:
        return None
    numeros = (perfil.anguloBase, perfil.toleranciaBase, perfil.excursionMinima)
    if not all(type(valor) in (int, float) and 0 <= valor <= 180 for valor in numeros):
        return None
    if (not isinstance(perfil.columnaPrincipal, str) or perfil.columnaPrincipal not in COLUMNAS_PRINCIPALES
            or type(perfil.sentido) is not int or perfil.sentido not in (-1, 1)
            or not 0 < perfil.toleranciaBase < perfil.excursionMinima
            or not 0 <= perfil.anguloBase + perfil.sentido * perfil.excursionMinima <= 180
            or not _etiqueta(perfil.faseIda) or not _etiqueta(perfil.faseVuelta)):
        return None
    return perfil


def _numero(celda):
    try:
        valor = float(celda)
    except (ValueError, TypeError):
        return None
    return valor if math.isfinite(valor) else None


def _leer(csv_evaluado, principal):
    with open(csv_evaluado, encoding="utf-8-sig", newline="") as archivo:
        lector = csv.DictReader(archivo, strict=True)
        cabecera = lector.fieldnames or []
        if cabecera.count("Tiempo(s)") != 1:
            return None, None, None, "tiempo_ausente_o_invalido"
        if cabecera.count(principal) == 1:
            columnas, origen = (principal,), "columna"
        elif principal == CADERA and principal not in cabecera and all(
                cabecera.count(lateral) == 1 for lateral in LATERALES_CADERA):
            columnas, origen = LATERALES_CADERA, "promedio_bilateral"
        else:
            return None, None, None, "principal_ausente"

        tiempos, angulos = [], []
        for fila in lector:
            # DictReader deja los campos sin cabecera bajo None, incluso con strict=True.
            if None in fila:
                return None, None, None, "fila_desborda_cabecera"
            tiempo = _numero(fila["Tiempo(s)"])
            if tiempo is None or tiempo < 0 or (tiempos and tiempo <= tiempos[-1]):
                return None, None, origen, "tiempo_ausente_o_invalido"
            if tiempos and tiempo - tiempos[-1] > BRECHA_MAXIMA + TOLERANCIA_TIEMPO:
                return None, None, origen, "brecha_tiempo"
            valores = [_numero(fila[columna]) for columna in columnas]
            if any(valor is None or not 0 <= valor <= 180 for valor in valores):
                return None, None, origen, "principal_incompleta"
            tiempos.append(tiempo)
            angulos.append(sum(valores) / len(valores))
    if len(tiempos) < 2:
        return None, None, origen, "tiempo_ausente_o_invalido"
    return tiempos, angulos, origen, None


def _repeticion(tiempos, angulos, inicio, pico, fin, perfil):
    pausa_inicio = pausa_fin = pico
    while pausa_inicio > inicio + 1 and angulos[pico] - angulos[pausa_inicio - 1] <= BANDA_PAUSA:
        pausa_inicio -= 1
    while pausa_fin < fin - 1 and angulos[pico] - angulos[pausa_fin + 1] <= BANDA_PAUSA:
        pausa_fin += 1

    def intervalo(primera, ultima):
        return {"inicio": tiempos[primera], "fin": tiempos[ultima],
                "duracion": tiempos[ultima] - tiempos[primera]}

    fases = []
    if tiempos[pausa_fin] - tiempos[pausa_inicio] + TOLERANCIA_TIEMPO < PAUSA_MINIMA:
        pausa_inicio = pausa_fin = pico
    fases.append({"tipo": "ida", "etiqueta": perfil.faseIda, **intervalo(inicio, pausa_inicio)})
    if pausa_inicio != pausa_fin:
        fases.append({"tipo": "pausa", "etiqueta": "Pausa", **intervalo(pausa_inicio, pausa_fin)})
    fases.append({"tipo": "vuelta", "etiqueta": perfil.faseVuelta, **intervalo(pausa_fin, fin)})
    return {**intervalo(inicio, fin), "fases": fases}


def analizar_repeticiones(csv_evaluado, definicion=None):
    """Devuelve cobertura y, solo si basta, ciclos completos y parciales de borde."""
    if definicion is None or definicion == {}:
        return cobertura_insuficiente("sin_definicion")
    perfil = _definicion(definicion)
    if perfil is None:
        return cobertura_insuficiente("definicion_invalida")
    principal = perfil.columnaPrincipal
    try:
        tiempos, angulos, origen, motivo = _leer(csv_evaluado, principal)
    except (OSError, UnicodeError, csv.Error):
        return cobertura_insuficiente("csv_no_legible", principal)
    if motivo:
        return cobertura_insuficiente(motivo, principal, origen)

    angulos = [perfil.sentido * (angulo - perfil.anguloBase) for angulo in angulos]
    base = None
    pico = None
    repeticiones = []
    parcial_inicial = angulos[0] > perfil.toleranciaBase
    for indice, angulo in enumerate(angulos):
        if abs(angulo) <= perfil.toleranciaBase:
            if pico is not None and angulos[pico] >= perfil.excursionMinima:
                repeticiones.append(_repeticion(tiempos, angulos, base, pico, indice, perfil))
            base, pico = indice, None
        elif angulo < -perfil.toleranciaBase:
            # No hay retorno observado si la muestra salta al otro lado de la banda.
            pico = None
        elif base == indice - 1 or (pico is not None and angulo > angulos[pico]):
            pico = indice

    if base is None:
        return cobertura_insuficiente("sin_base", principal, origen)
    return {"estado": "disponible", "principal": principal, "origen": origen,
            "parcial_inicial": parcial_inicial, "parcial_final": pico is not None,
            "repeticiones": repeticiones}
