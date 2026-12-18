# H-067 · Revisión independiente

**Veredicto: `aprobado` en revisión de código, condicionado para el cierre al banco general `H009-05362ce1` sobre la versión corregida.** En `feat/H-067-ui-preferencias`, sobre `20aa28e`, ambos hallazgos están corregidos y la regresión estática pasa. Mantener `in_progress` hasta acreditar el recorrido completo de esa copia.

## Hallazgos de la primera revisión, corregidos

1. **Medio, corregido — fuente duplicada de los estados visuales de Comparación.** Los dos campos, ambos selectores, Iniciar, Volver y Cambiar archivos declaran ahora `m_Transition: 0` sin `m_Colors` en [`EscenaComparacion.unity`](../Tesis%20Unity/Assets/Scenes/EscenaComparacion.unity#L466). [`EstiloComparacion`](../Tesis%20Unity/Assets/Scripts/CompositorMoCap.Comparacion.cs#L178) conserva los valores y configura `ColorTint` desde `Start`, incluido el botón de exportación clonado. Verifiqué que los siete bloques solo cambian en transición y colores respecto a la primera revisión; IDs, gráficos de destino, navegación y callbacks persistentes coinciden con la base.
2. **Medio, corregido — márgenes verticales del visor de tarjetas de Captura.** `listaCaptura` sigue enlazando `1357631250`, cuyo `m_Viewport` es `247603261`. El [`RectTransform`](../Tesis%20Unity/Assets/Scenes/EscenaCapturaMoCap.unity#L1653) conserva anclajes estirados y pivote superior izquierdo; ahora `anchoredPosition = (4, -4)` y `sizeDelta = (-17, -8)`. Con `min = anchoredPosition - sizeDelta × pivot` y `max = min + sizeDelta`, da `(4, 4)` y `(-13, -4)`, los mismos offsets de `VistaCapturaMoCap.Lista` en `20aa28e` y de los visores de Preparación y Ejes. El visor vuelve a tener 78 unidades visibles de las 86 de su caja.

[`.\tests\test_composicion_ui.ps1`](../tests/test_composicion_ui.ps1) sigue los `fileID` reales de los controles y el visor; pasó directamente y dentro de `run_all.ps1`, que lo descubre por nombre. En copias temporales independientes, reintroduje `m_Colors` y restauré la posición vertical anterior del visor por separado: la prueba rechazó ambos casos por la causa esperada. Retiré esas copias.

## Criterios y checkpoints

| Criterio | Evidencia independiente y límite |
|---|---|
| Un propietario de la disposición estable; las vistas presentan estados y listas variables | El diff separa el marco y la geometría estable de los controles adoptados: Inicio conserva marco e identidad en la escena y mueve la fila solo por el estado de carga; Historial presenta consulta, filtros y páginas; Captura entrega hojas, filas compactas y controles al compositor y conserva puerto, señal, toma, detalle y guía; Comparación mantiene la selección en escena, y el compositor alinea sus bandas al rótulo presente y compone resumen, informe y gráfico. Resultados cambia el padre del visor al transitar y el gráfico dispone las filas según datos visibles. La geometría base del visor de Captura quedó restituida. |
| Estilos, foco y estados de botón compartidos; recorridos en 640×480, 1536×864 y 3840×1080 | Paleta, tipografía, estados y control de pantalla se concentran en `CompositorMoCap`; `FocoCapturaMoCap` conserva bordes, Tab y desplazamiento. Comparé encabezados YAML, IDs, padres, listas de componentes, scripts, fuentes de prefab, destinos de navegación y callbacks persistentes: coinciden con `20aa28e` en las tres escenas. Revisé los enlaces de los nuevos botones y el retorno de foco en las vistas. Historial y guía angular tienen las tres resoluciones verificadas en sus bancos focales previos; falta acreditar Inicio, Preparación/Captura/Ejes, Comparación/Resultados e informe en el banco general final. |
| Adaptador, defaults, aislamiento y compatibilidad con H-020 | `rg -n PlayerPrefs 'Tesis Unity/Assets' -g '*.cs'` deja los accesos de producción en [`PreferenciasMoCap`](../Tesis%20Unity/Assets/Scripts/PreferenciasMoCap.cs). Comparé los cinco llamadores con la base: perfil `String` por nombre de asset y borrado en manual; COM `String` con respaldo vacío y normalización; MAC y MapX/Y/Z `String` en los espacios manual y por perfil; MAC vacía explícita, ejes vacíos que no se escriben, validación de ejes de perfil y defaults `x/z/-y`, borrado de overrides iguales al asset; montaje `String` JSON por slot/hueso/MAC sin perfil; ventana y overlay `Int` con solo `1` verdadero y respaldo del Inspector cuando falta el overlay. Se mantienen los `Save` individuales o al confirmar el lote de puerto/asignaciones, ejes o montaje. `git hash-object` frente a `git rev-parse 20aa28e:<ruta>` coincide para `ProjectSettings.asset`, `EditorBuildSettings.asset`, `GrabadorDatosCSV.cs` (incluye `RutasMoCap`) y los cuatro scripts de presets. Conserva `DefaultCompany`, `Tesis`, `com.gimatica.tesismocap`, las rutas de datos, la marca SINCO y los formatos. El banco focal usa el backend de Unity bajo `MoCapHarness` y verifica dos procesos; no usa preferencias reales ni equivale a una actualización de un Player instalado. |

- En la primera revisión pasaron `.\init.ps1`, `.\preparar_desarrollo.ps1 -DryRun` y `.\init.ps1 -RequireUnity`. `dotnet run --project tests/ContinuidadToma.csproj --artifacts-path $salidaTemporal` pasó, incluidas continuidad, lector legado, Historial, validación de guía e informe puro. `python -B tests/verificar_contrato.py` pasó con `fastdtw` en una ruta temporal: cuatro CSV sintéticos, cobertura parcial, CSV legado y rechazo de entradas inválidas. Retiré las salidas y dependencias temporales. Sobre la versión corregida repetí `.\init.ps1 -RequireUnity`: seis pruebas PowerShell y preflight estático pasaron.
- `git diff --check` acotado a la entrega: sin errores; índice sin cambios preparados. Los cinco `.meta` nuevos tienen GUID válidos y únicos en la comprobación. Las dos modificaciones locales de render, `BorradorSesion` con su `.meta` y las skills se excluyeron del alcance. No abrí el Editor ni modifiqué código, Git o preferencias del usuario.
- Para el checkpoint de cierre de Unity se requieren importación, compilación, banco aislado y recorridos del cambio corregido. Los dos jobs de CI y el cierre de backlog/current/history corresponden al líder tras la revisión aprobada. Los checkpoints de firmware, captura física y distribución no aplican a esta entrega.

## Bancos focales cotejados

Rutas relativas a `%LOCALAPPDATA%\Temp\opencode`. Revisé los logs originales del [informe de implementación](impl_H-067.md), sus marcas y el retiro de los tres proyectos temporales y sus identidades aisladas. Las siguientes son huellas de los **logs**; las copias focales ya retiradas impiden recalcular el hash de sus fuentes. El banco de Historial terminó antes del ajuste de escala en la escena de Captura; acredita su propio recorrido.

| Banco y archivo | Evidencia | SHA-256 |
|---|---|---|
| `H067-3a17b0dd/preferencias.log` | 445: `PASS preferencias` | `79290f7b828c430d958d875441977206750433740d12eff7bfa25e9a96125132` |
| `H067-3a17b0dd/reinicio.log` | 233: `PASS reinicio` | `1b7f2d20bbf015a02eb76bc6caa5683638a8f6d1daa42b094e87f3ab64b63653` |
| `H064-df1d9299/historial-640x480.log` | 844/961: teclado y Historial | `7f0ebc7ca743468bf471047d588d00d77bbaf6ceffe702cec8cd35fa95fa02fd` |
| `H064-df1d9299/historial-1536x864.log` | 739/856: teclado y Historial | `45e720953a9f2a713f2b032adf44c14f92ec5102095718ad573f4983c39484df` |
| `H064-df1d9299/historial-3840x1080.log` | 1052/1169: teclado y Historial | `4f273a668535445bdcd2f51396a2b35faa1d666b275c5e63cb67e2c711f0c964` |
| `H065-5d2a7fe5/guia-angular-640x480.log` | 1858: fase, foco, cobertura, manual y CSV | `e0ee74d8c7c45f73ac70ed73d976d259c31e36d987d93ce4ca2c53c5b5bf1a17` |
| `H065-5d2a7fe5/guia-angular-1536x864.log` | 1754: fase, foco, cobertura, manual y CSV | `b22bcc739e74d92d863b0aaf79f97ac97a7c4be30b4a4634b059525b7c4834d0` |
| `H065-5d2a7fe5/guia-angular-3840x1080.log` | 1782: fase, foco, cobertura, manual y CSV | `e0058cb5e42dc86cddd529b197784a844ab9da090c5b2014874926c5182fa8f3` |

## Huellas de la revisión y condición de cierre

Huellas SHA-256 finales de las escenas: Inicio `5b2e1b1aed243b97c3fcdd642da0ca54c6d52088e7c3c5e0cf891e225e7bd2b3`; Captura `8f3a75a34f5aeff8410000a655147ac86058ce4f5e4bbe807a3931e6d5817137`; Comparación `1d62dec7872597c61696a314a31818d3bb7f40caf6b33c255803de957ea0f15b`.

- `PreferenciasMoCap.cs`: `33fdac41a318e8678a9c7149b8dad2e2895ef0be7c3db63a173895309c889446`
- `VerificarPreferenciasMoCap.cs`: `d7749f4eea92e4552a9659e694ab742baac5ebe86117af7af44f7a747e55f474`
- `run_perfil_ejercicio.ps1`: `dd9e5c7e542e3ae087ea562a2ad250662a109c70707243d404619c571e991548`
- `test_composicion_ui.ps1`: `48556964ff9bb9e8090a2fc41fe541b01485932f554af064255372b79fbc8bbc`

Huella conjunta final: `8bdf256d4f30fb7dd168d73288e811bc72ff2a9d6545559ada860b743ca57913`. Es SHA-256 de las 29 entradas de escenas/scripts/tests de la entrega: unión del diff contra `20aa28e` y los archivos nuevos, orden lexicográfico por ruta, cada entrada `sha256_en_minúsculas␠␠ruta_relativa\n` en UTF‑8, con hashes sobre los bytes del workspace. Al revertir los dos cambios en memoria y excluir la prueba nueva reconstruí la huella inicial de 28 entradas (`baca03795bfd9d407b71bba4eecea8cbd0c491e39e1a149d07cd93ed0d40e164`); los demás archivos de ese conjunto, incluido el adaptador, son idénticos.

El banco anterior `H009-aca3fe39` pasó completo: `perfiles.log:4148`, `reinicio.log:932` y las tres resoluciones de Inicio, Captura y Comparación, incluida la exportación H-066. Su copia correspondía a la huella inicial. En el nuevo banco `H009-05362ce1/Proyecto MoCap` verifiqué contra el workspace las tres escenas, los scripts runtime modificados, los `.meta` nuevos y las cinco pruebas de recorrido. Solo difiere `ComparadorSesionesMoCap.cs` por el retorno simulado del selector con `-mocapPerfilTest` y `MOCAP_TEST_CSV`. Al cotejar esa copia, su importación estaba en curso.

Para marcar `done`, cotejar y enlazar en `H009-05362ce1` los `PASS` de perfiles/reinicio y de foco y geometría en las tres resoluciones, incluidos Ejes, Comparar tras Captura y exportación de informe. La guía angular tiene su banco focal previo; el cambio de márgenes afecta a las tarjetas y el desplazamiento de su lista, que comprueba el overlay general de Captura. Conservar la evidencia y acreditar limpieza e `init.ps1 -RequireUnity` final. Si falla el banco o cambia la huella de las fuentes funcionales, mantener `in_progress` y revisar la discrepancia antes de cerrar.
