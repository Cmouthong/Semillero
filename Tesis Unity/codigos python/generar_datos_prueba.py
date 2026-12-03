import os
import math
import csv

def generar_datos_pedaleo(ruta_archivo, cadencia_rpm=90, duracion_seg=15, factor_ruido=0.0, offset_rodilla=0.0, offset_tobillo=0.0):
    os.makedirs(os.path.dirname(ruta_archivo), exist_ok=True)
    
    # 20 Hz de muestreo (cada 0.05 segundos)
    frecuencia_hz = 20
    intervalo = 1.0 / frecuencia_hz
    total_frames = int(duracion_seg * frecuencia_hz)
    
    # Frecuencia angular del pedaleo (RPM a Hz a Rad/s)
    hz_pedaleo = cadencia_rpm / 60.0
    omega = 2 * math.pi * hz_pedaleo
    
    # Lista de los 13 sensores configurados
    sensores = [
        "Cadera", "Pecho", "Cabeza",
        "Brazo_Izquierdo", "Antebrazo_Izquierdo", "Mano_Izquierda",
        "Brazo_Derecho", "Antebrazo_Derecho", "Mano_Derecha",
        "Muslo_Izquierdo", "Pierna_Izquierda",
        "Muslo_Derecho", "Pierna_Derecha"
    ]
    
    cabecera = [
        "Tiempo(s)", "Cadera(deg)", "Rodilla_Izq(deg)", "Tobillo_Izq(deg)", "Rodilla_Der(deg)", "Tobillo_Der(deg)",
        "Hombro_Izq(deg)", "Codo_Izq(deg)", "Hombro_Der(deg)", "Codo_Der(deg)"
    ]
    for s in sensores:
        cabecera += [f"{s}_EulerX(deg)", f"{s}_EulerY(deg)", f"{s}_EulerZ(deg)"]
        
    with open(ruta_archivo, mode='w', newline='') as file:
        writer = csv.writer(file)
        writer.writerow(cabecera)
        
        for f in range(total_frames):
            tiempo = f * intervalo
            
            # Lado Izquierdo (Fase 0)
            fase_izq = omega * tiempo
            cadera_izq = 55.0 + 20.0 * math.sin(fase_izq) + (factor_ruido * 1.5 * (f % 3 - 1))
            rodilla_izq = 75.0 + 35.0 * math.sin(fase_izq - math.pi/4) + offset_rodilla + (factor_ruido * 2.0 * (f % 5 - 2))
            tobillo_izq = 100.0 + 10.0 * math.cos(fase_izq + math.pi/3) + offset_tobillo + (factor_ruido * 1.0 * (f % 4 - 1.5))
            
            # Lado Derecho (Fase 180 grados de desfase)
            fase_der = omega * tiempo + math.pi
            cadera_der = 55.0 + 20.0 * math.sin(fase_der) + (factor_ruido * 1.5 * (f % 4 - 1.5))
            rodilla_der = 75.0 + 35.0 * math.sin(fase_der - math.pi/4) + (factor_ruido * 2.0 * (f % 6 - 2.5))
            tobillo_der = 100.0 + 10.0 * math.cos(fase_der + math.pi/3) + (factor_ruido * 1.0 * (f % 3 - 1))
            
            # Unificar cadera
            cadera = (cadera_izq + cadera_der) / 2.0
            
            # Tren superior (Hombros y Codos)
            hombro_izq = 15.0 + 5.0 * math.sin(fase_izq) + (factor_ruido * 0.5)
            codo_izq = 45.0 + 10.0 * math.sin(fase_izq) + (factor_ruido * 0.8)
            hombro_der = 15.0 + 5.0 * math.sin(fase_der) + (factor_ruido * 0.5)
            codo_der = 45.0 + 10.0 * math.sin(fase_der) + (factor_ruido * 0.8)
            
            row = [
                f"{tiempo:.3f}",
                f"{cadera:.2f}",
                f"{rodilla_izq:.2f}",
                f"{tobillo_izq:.2f}",
                f"{rodilla_der:.2f}",
                f"{tobillo_der:.2f}",
                f"{hombro_izq:.2f}",
                f"{codo_izq:.2f}",
                f"{hombro_der:.2f}",
                f"{codo_der:.2f}"
            ]
            
            # Agregar datos de sensores
            for s in sensores:
                # Simular pequeños movimientos realistas para los sensores configurados activos (brazo y antebrazo izquierdo)
                if s == "Brazo_Izquierdo":
                    ex = 15.0 + 5.0 * math.sin(fase_izq) + (factor_ruido * 0.5)
                    ey = 10.0 + 2.0 * math.cos(fase_izq)
                    ez = -5.0 + 1.0 * math.sin(fase_izq)
                elif s == "Antebrazo_Izquierdo":
                    ex = 45.0 + 10.0 * math.sin(fase_izq) + (factor_ruido * 0.8)
                    ey = 20.0 + 4.0 * math.cos(fase_izq)
                    ez = 0.0 + 2.0 * math.sin(fase_izq)
                else:
                    ex, ey, ez = 0.0, 0.0, 0.0
                
                row += [f"{ex:.2f}", f"{ey:.2f}", f"{ez:.2f}"]
                
            writer.writerow(row)
            
    print(f"Archivo generado con éxito: {ruta_archivo}")

if __name__ == "__main__":
    base_dir = "D:/Creacion de juegos/Tesis/Registros_MoCap"
    
    # 1. Generar la Sesión de Referencia (Pedaleo óptimo de libro)
    generar_datos_pedaleo(os.path.join(base_dir, "Sesion_Referencia.csv"), cadencia_rpm=90, duracion_seg=15, factor_ruido=0.1)
    
    # 2. Generar la Sesión del Ciclista Evaluado (Con desvíos biomecánicos en rodilla y tobillo izquierdos)
    generar_datos_pedaleo(os.path.join(base_dir, "Sesion_Evaluado.csv"), cadencia_rpm=88, duracion_seg=15, factor_ruido=0.4, offset_rodilla=-9.0, offset_tobillo=6.0)
