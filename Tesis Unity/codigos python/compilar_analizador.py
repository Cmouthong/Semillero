import os
import sys
import subprocess
import shutil

def instalar_paquete(nombre_paquete):
    print(f"[INSTALADOR] Instalando dependencia faltante: '{nombre_paquete}' a través de pip...")
    try:
        subprocess.check_call([sys.executable, "-m", "pip", "install", nombre_paquete])
        print(f"[OK] Dependencia '{nombre_paquete}' instalada con éxito.")
        return True
    except Exception as e:
        print(f"[ERROR] No se pudo instalar '{nombre_paquete}'. Detalle: {e}")
        return False

def verificar_e_instalar_dependencias():
    print("======================================================================")
    print("      VERIFICANDO DEPENDENCIAS DE PYTHON PARA EL ANALIZADOR IA        ")
    print("======================================================================")
    
    librerias = {
        "pandas": "pandas",
        "numpy": "numpy",
        "sklearn": "scikit-learn",
        "matplotlib": "matplotlib",
        "PyInstaller": "pyinstaller"
    }
    
    exito = True
    for modulo, paquete in librerias.items():
        try:
            __import__(modulo)
            print(f"[OK] Dependencia '{paquete}' ya está instalada.")
        except ImportError:
            if not instalar_paquete(paquete):
                exito = False
                
    return exito

def compilar_analizador():
    # Obtener el directorio actual del script
    base_dir = os.path.dirname(os.path.abspath(__file__))
    script_py = os.path.join(base_dir, "comparar_sesiones.py")
    exe_final = os.path.join(base_dir, "comparar_sesiones.exe")
    
    if not os.path.exists(script_py):
        print(f"[ERROR] No se encontró el script original '{script_py}'. Asegúrate de correr este script desde su carpeta.")
        return
        
    print("\n======================================================================")
    # Ejecutar pyinstaller
    print(f"[COMPILACIÓN] Iniciando PyInstaller para crear '{exe_final}'...")
    print("Esto puede tomar 1 o 2 minutos. Por favor espera...")
    
    cmd = [
        sys.executable,
        "-m",
        "PyInstaller",
        "--onefile",
        # Opcionalmente se puede añadir un ícono si se desea, pero por ahora por defecto
        script_py
    ]
    
    try:
        # Ejecutar PyInstaller en el directorio base_dir
        resultado = subprocess.run(cmd, cwd=base_dir, capture_output=True, text=True, encoding="utf-8", errors="ignore")
        
        if resultado.returncode == 0:
            print("[OK] Compilación finalizada exitosamente por PyInstaller.")
        else:
            print("[ERROR] PyInstaller falló durante la compilación.")
            print(resultado.stderr)
            return
            
    except Exception as e:
        print(f"[ERROR] Ocurrió un error al ejecutar PyInstaller: {e}")
        return
        
    # Rutas generadas por PyInstaller
    dist_dir = os.path.join(base_dir, "dist")
    build_dir = os.path.join(base_dir, "build")
    spec_file = os.path.join(base_dir, "comparar_sesiones.spec")
    exe_generado = os.path.join(dist_dir, "comparar_sesiones.exe")
    
    # Mover el archivo compilado al directorio principal
    if os.path.exists(exe_generado):
        print("[MOVIENDO] Moviendo el archivo ejecutable a la raíz de Registros_MoCap...")
        try:
            # Eliminar el .exe viejo si existe
            if os.path.exists(exe_final):
                os.remove(exe_final)
            shutil.move(exe_generado, exe_final)
            print(f"[OK] ¡Éxito! Ejecutable generado correctamente en:\n    {exe_final}")
        except Exception as e:
            print(f"[ERROR] No se pudo mover el ejecutable final: {e}")
            return
    else:
        print("[ERROR] No se encontró el ejecutable generado en la carpeta 'dist'.")
        return
        
    # Limpieza de temporales
    print("[LIMPIEZA] Eliminando archivos y carpetas temporales generados por PyInstaller...")
    try:
        if os.path.exists(dist_dir):
            shutil.rmtree(dist_dir)
        if os.path.exists(build_dir):
            shutil.rmtree(build_dir)
        if os.path.exists(spec_file):
            os.remove(spec_file)
        print("[OK] Limpieza completada con éxito.")
    except Exception as e:
        print(f"[WARNING] No se pudieron borrar todos los archivos temporales: {e}")

if __name__ == "__main__":
    if verificar_e_instalar_dependencias():
        compilar_analizador()
    else:
        print("\n[ERROR] No se pudieron instalar todas las dependencias. La compilación se ha abortado.")
        sys.exit(1)
