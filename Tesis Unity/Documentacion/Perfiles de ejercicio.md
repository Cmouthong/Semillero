# Entrenamiento en Tesis MoCap

Abre `Assets/Scenes/MenuPrincipal.unity` en el Editor. El menú ofrece **Configuración manual** y las siguientes familias del catálogo:

| Familia | Ejercicio | Slots de captura |
|---|---|---|
| Empuje | Press banca plano, press banca inclinado, press de hombros de pie | Cadera, Pecho, ambos brazos y antebrazos |
| Sentadilla | Sentadilla | Cadera, Pecho, ambos muslos y piernas |
| Bisagra de cadera | Peso muerto | Cadera, Pecho, ambos muslos y piernas |

1. Elige el ejercicio y abre **Captura de datos**. Verifica puerto y MACs, guarda e inicia. Para corregir el mapa pulsa **Cambiar EJES** y luego **Guardar ejes y volver**. Los cambios se guardan por perfil. **Configuración manual** conserva sus 13 slots y sus claves.
2. **Sin carga externa** sirve para una ejecución con peso corporal o un ensayo del gesto sin peso. Para los presses o el peso muerto, si usas barra, aunque esté vacía, deja la opción **sin indicar**. La opción conserva sensores, ejes, cámara y referencia del perfil. Se mantiene al volver al menú con el mismo perfil, se reinicia al cambiar de perfil o cerrar la app y no pide kilos. Captura la registra como `SinCargaExterna=1` en el CSV; una columna ausente significa condición sin indicar. Comparación no usa este dato para el cálculo: elige una referencia con una condición apropiada para la sesión.
3. Detén la grabación. En **Captura** verás el nombre del CSV guardado en `Registros_MoCap`. Al terminar el vídeo, pulsa **Comparar esta sesión**. Si se pierde toda la señal, puedes comparar el tramo que se haya guardado. Si el intento no produjo un CSV, revisa el aviso y vuelve a grabar.
4. En **Comparación**, comprueba el CSV evaluado y la referencia del perfil. Puedes cambiar cualquiera de los dos con **Elegir CSV**. En configuración manual, elige también la referencia. Pulsa **Iniciar** para ejecutar el análisis. Los cinco perfiles incluyen referencias **sintéticas** de demostración; elige otro CSV para comparar contra una grabación real. El porcentaje describe el parecido angular con la referencia elegida.

   Para quitar un CSV, haz clic en su campo, selecciona todo (`Ctrl+A`) y borra el texto. Esto funciona también con los archivos precargados. **Iniciar** indica qué campo falta y conserva el otro. Si cancelas **Elegir CSV**, se conserva la selección que ya tenías.
5. Para abrir grabaciones que ya tienes, usa **Comparar archivos** desde Inicio y elige el CSV evaluado. Si hay un perfil seleccionado, puedes usar su referencia o sustituirla.

## Añadir un perfil de pesas o calistenia

Duplica un asset de `Assets/Resources/PerfilesEjercicio` o usa **Create → MoCap → Perfil de ejercicio** en esa carpeta. No hace falta editar escenas ni scripts.

- Usa un nombre de archivo único. Conserva ese identificador para mantener la selección y los cambios ya guardados. Puedes cambiar el **Nombre** visible y la **Familia** sin perder preferencias.
- Selecciona seis slots distintos con su nombre exacto de `ConfiguracionSensores`. Asigna números del inventario o MAC explícitas y configura ejes según el montaje. El catálogo inicial reutiliza los grupos de slots de `presets/presets_ejes.json` (la fila **Press militar** corresponde a la variante de pie) y los mapas iniciales de Captura (`x, z, -y`) de los perfiles existentes. Esos mapas no son calibraciones. Si cambias el montaje físico, verifica ejes y calibra según corresponda: una referencia H-005 solo se recupera para el mismo slot, hueso y MAC.
- Configura la vista, distancia y altura de la cámara en el mismo asset. Habilita **Admite Sin Carga Externa** si tiene sentido ensayar el mismo ejercicio sin peso; un movimiento distinto, como una flexión en el suelo, puede tener su propio perfil.
- Asigna un CSV de referencia con datos y marca **Referencia Sintética** si es un ejemplo. El menú omite los perfiles con configuración inválida, sin CSV o con un CSV de solo cabecera, y muestra el motivo en el log. El catálogo solo comprueba que exista al menos una fila; la validez numérica y finita de las muestras la verifica Comparación al analizar. Selecciona las articulaciones destacadas por su encabezado exacto: solo se resaltan si están presentes en ambos CSV.

Véase [Registro y análisis de sesiones](manual_calculo_angulos_y_ia.md) para instalar o generar el analizador, probarlo sin sensores y conocer el formato de los archivos.
