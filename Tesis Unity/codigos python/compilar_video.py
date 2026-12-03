import sys
import os
import glob

try:
    import cv2
except ImportError:
    print("[ERROR] OpenCV (cv2) no esta instalado. Los cuadros JPG se mantendran en la carpeta temporal.")
    sys.exit(1)

def compilar_video_mp4(carpeta_frames, ruta_mp4_salida, fps=30):
    images = sorted(glob.glob(os.path.join(carpeta_frames, "frame_*.jpg")))
    if not images:
        print(f"[ERROR] No se encontraron cuadros JPG en {carpeta_frames}")
        return

    # Garantizar que la carpeta de salida (Videos) exista
    dir_salida = os.path.dirname(ruta_mp4_salida)
    if dir_salida and not os.path.exists(dir_salida):
        os.makedirs(dir_salida, exist_ok=True)

    frame_sample = cv2.imread(images[0])
    if frame_sample is None:
        print("[ERROR] No se pudo leer el primer cuadro de video.")
        return

    height, width, _ = frame_sample.shape
    fourcc = cv2.VideoWriter_fourcc(*'mp4v')
    out = cv2.VideoWriter(ruta_mp4_salida, fourcc, fps, (width, height))

    print(f"[VIDEO COMPILER] Procesando {len(images)} cuadros hacia {ruta_mp4_salida}...")
    for img_path in images:
        img = cv2.imread(img_path)
        if img is not None:
            out.write(img)

    out.release()
    cv2.destroyAllWindows()

    print(f"[VIDEO COMPILER] ¡Video MP4 compilado con éxito!: {ruta_mp4_salida}")

    # Limpiar carpeta temporal de imagenes
    for img_path in images:
        try:
            os.remove(img_path)
        except Exception:
            pass

    try:
        os.rmdir(carpeta_frames)
    except Exception:
        pass

if __name__ == "__main__":
    if len(sys.argv) >= 3:
        compilar_video_mp4(sys.argv[1], sys.argv[2])
