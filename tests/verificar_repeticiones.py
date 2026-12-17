"""Ejercita la segmentación sin DTW, UI ni datos de captura reales."""
from pathlib import Path
import sys
from tempfile import TemporaryDirectory

PERFIL = {
    "columnaPrincipal": "Codo_Izq(deg)", "sentido": 1,
    "anguloBase": 10, "toleranciaBase": 5, "excursionMinima": 30,
    "faseIda": "Descenso", "faseVuelta": "Ascenso",
}
# Primero solo se ve el retorno, y al final solo la ida.
SERIE = [50, 30, 10, 25, 50, 48, 49, 25, 10, 25, 51, 25, 10, 25, 50, 25, 10, 25, 50]


def escribir_csv(ruta, serie=SERIE):
    ruta.write_text("Tiempo(s),Codo_Izq(deg)\n" +
                    "".join(f"{i / 8},{valor}\n" for i, valor in enumerate(serie)), encoding="utf-8")
    return ruta


def verificar_repeticiones(raiz, recursos, modulos):
    sys.path.insert(0, str(modulos))
    try:
        from analizar_repeticiones import analizar_repeticiones
    finally:
        sys.path.pop(0)

    ruta = escribir_csv(raiz / "repeticiones.csv")
    resultado = analizar_repeticiones(ruta, PERFIL)
    assert resultado["estado"] == "disponible", resultado
    assert resultado["origen"] == "columna", resultado
    assert resultado["parcial_inicial"] and resultado["parcial_final"], resultado
    repeticiones = resultado["repeticiones"]
    assert [(r["inicio"], r["fin"], r["duracion"]) for r in repeticiones] == [
        (0.25, 1.0, 0.75), (1.0, 1.5, 0.5), (1.5, 2.0, 0.5),
    ], repeticiones
    assert repeticiones[0]["fases"] == [
        {"tipo": "ida", "etiqueta": "Descenso", "inicio": 0.25, "fin": 0.5, "duracion": 0.25},
        {"tipo": "pausa", "etiqueta": "Pausa", "inicio": 0.5, "fin": 0.75, "duracion": 0.25},
        {"tipo": "vuelta", "etiqueta": "Ascenso", "inicio": 0.75, "fin": 1.0, "duracion": 0.25},
    ], repeticiones
    for r in repeticiones[1:]:
        assert [f["tipo"] for f in r["fases"]] == ["ida", "vuelta"], r
        assert [f["duracion"] for f in r["fases"]] == [0.25, 0.25], r
        assert r["fases"][0]["fin"] == r["fases"][1]["inicio"] == r["inicio"] + 0.25, r

    def insuficiente(motivo, datos=PERFIL):
        resultado = analizar_repeticiones(ruta, datos)
        assert resultado["estado"] == "cobertura_insuficiente" and resultado["motivo"] == motivo, resultado
        assert "repeticiones" not in resultado, resultado

    insuficiente("sin_definicion", None)
    insuficiente("sin_definicion", {})
    for perfil in ({**PERFIL, "sentido": True}, {**PERFIL, "excursionMinima": float("inf")},
                   {**PERFIL, "faseIda": "Descenso\nAscenso"}, {**PERFIL, "columnaPrincipal": ["codo"]}):
        insuficiente("definicion_invalida", perfil)

    # Ruido cerca de la base (incluida salida y regreso bajo el umbral) da cero con cobertura.
    escribir_csv(ruta, [10, 14, 16, 24, 15, 10])
    resultado = analizar_repeticiones(ruta, PERFIL)
    assert resultado["estado"] == "disponible" and resultado["repeticiones"] == [], resultado
    assert not resultado["parcial_inicial"] and not resultado["parcial_final"], resultado
    escribir_csv(ruta, [50, 40, 50])
    insuficiente("sin_base")

    for tiempos in (["0", "0.125", "nan"], ["0", "0.125", "inf"], ["0", "0.125", "0.125"],
                    ["0", "0.125", "0.100"], ["0", "0.125", ""], ["-1", "0", "0.125"]):
        ruta.write_text("Tiempo(s),Codo_Izq(deg)\n" + "".join(
            f"{t},{a}\n" for t, a in zip(tiempos, [10, 50, 10])), encoding="utf-8")
        insuficiente("tiempo_ausente_o_invalido")
    ruta.write_text("Codo_Izq(deg)\n10\n50\n10\n", encoding="utf-8")
    insuficiente("tiempo_ausente_o_invalido")
    ruta.write_text("Tiempo(s),Codo_Izq(deg)\n0,10\n0.125,50\n0.376,10\n", encoding="utf-8")
    insuficiente("brecha_tiempo")

    # Otra serie válida, incluso la contralateral, no rellena la principal.
    ruta.write_text("Tiempo(s),Codo_Der(deg)\n0,10\n0.125,50\n0.25,10\n", encoding="utf-8")
    insuficiente("principal_ausente")
    escribir_csv(ruta, [10, 50, "", 50, 10])
    insuficiente("principal_incompleta")
    ruta.write_text("Tiempo(s),Codo_Izq(deg),Euler_X\n0,10,1\n0.125,50\n0.25,10\n", encoding="utf-8")
    legado = analizar_repeticiones(ruta, PERFIL)
    assert legado["estado"] == "disponible" and len(legado["repeticiones"]) == 1, legado
    ruta.write_text("Tiempo(s),Codo_Izq(deg)\n0,10\n0.125,50\n0.25,10\n0.375,10,\n", encoding="utf-8")
    insuficiente("fila_desborda_cabecera")
    resultado = analizar_repeticiones(escribir_csv(ruta, [80, 40, 80]),
                                     {**PERFIL, "sentido": -1, "anguloBase": 80})
    assert len(resultado["repeticiones"]) == 1, resultado

    cadera = {**PERFIL, "columnaPrincipal": "Cadera(deg)"}
    ruta.write_text("Tiempo(s),Cadera_Izq(deg)\n0,10\n0.125,50\n0.25,10\n", encoding="utf-8")
    insuficiente("principal_ausente", cadera)
    ruta.write_text("Tiempo(s),Cadera_Izq(deg),Cadera_Der(deg)\n0,10,10\n0.125,60,\n0.25,10,10\n", encoding="utf-8")
    insuficiente("principal_incompleta", cadera)
    ruta.write_text("Tiempo(s),Cadera_Izq(deg),Cadera_Der(deg)\n0,10,10\n0.125,60,40\n0.25,10,10\n", encoding="utf-8")
    bilateral = analizar_repeticiones(ruta, cadera)
    assert bilateral["origen"] == "promedio_bilateral" and len(bilateral["repeticiones"]) == 1, bilateral
    ruta.write_text("Tiempo(s),Cadera(deg),Cadera_Izq(deg),Cadera_Der(deg)\n"
                    "0,10,10,10\n0.125,50,10,10\n0.25,10,10,10\n", encoding="utf-8")
    directa = analizar_repeticiones(ruta, cadera)
    assert directa["origen"] == "columna" and directa["repeticiones"] == bilateral["repeticiones"], directa

    from verificar_referencias import leer_yaml

    perfiles = {
        "Press banca plano": ("Codo_Izq(deg)", 1),
        "Press banca inclinado": ("Codo_Izq(deg)", 2),
        "Press de hombros de pie": ("Codo_Izq(deg)", 2),
        "Sentadilla": ("Rodilla_Izq(deg)", 1),
        "Peso muerto": ("Cadera(deg)", 2),
    }
    referencias = {leer_yaml(meta)["guid"]: meta.with_suffix("") for meta in recursos.glob("*.csv.meta")}
    for nombre, (principal, cantidad) in perfiles.items():
        asset = leer_yaml(recursos / f"{nombre}.asset")["MonoBehaviour"]
        definicion = dict(asset["repeticiones"])
        definicion["sentido"] = int(definicion["sentido"])
        for campo in ("anguloBase", "toleranciaBase", "excursionMinima"):
            definicion[campo] = float(definicion[campo])
        assert definicion["columnaPrincipal"] == principal and definicion["sentido"] == 1, definicion
        ruta_ref = referencias[asset["referenciaCsv"]["guid"]]
        resultado = analizar_repeticiones(ruta_ref, definicion)
        assert resultado["estado"] == "disponible" and len(resultado["repeticiones"]) == cantidad, (nombre, resultado)
        assert not resultado["parcial_inicial"] and not resultado["parcial_final"], (nombre, resultado)
    print("PASS H-062: límites, pausas, parciales, cobertura y cinco perfiles con sus CSV sintéticos.")


if __name__ == "__main__":
    proyecto = Path(__file__).resolve().parents[1] / "Tesis Unity"
    with TemporaryDirectory(prefix="h062-repeticiones-") as temporal:
        verificar_repeticiones(Path(temporal), proyecto / "Assets/Resources/PerfilesEjercicio",
                                proyecto / "codigos python")
