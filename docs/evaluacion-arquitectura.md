# Evaluación arquitectónica y prioridades deportivas de SINCO

**Revisión base:** `a21712d`, con CI de `main` verde ([run 49910873717](https://github.com/Cmouthong/Semillero/actions/runs/49910873717), jobs `harness` y `analizador`). **Alcance de la evidencia:** lectura de código, documentación y CI, más métricas estáticas. En esta evaluación no se ejecutó Unity, ni hardware, ni sesiones con usuarios; no se perfiló rendimiento.

## Resumen ejecutivo

SINCO tiene una base sólida: contratos de telemetría y CSV explícitos, perfiles de ejercicio definidos por datos, una captura tolerante a fallos con política de continuidad probada, un arnés de CI que protege los contratos existentes y una cultura de documentación con evidencia y límites declarados ([arquitectura](architecture.md), [verificación](verification.md), [backlog](../feature_list.json)).

La deuda principal **no es un bug funcional**. Es el **coste de cambiar**: el contrato de sesión y análisis está repartido entre el escritor C# y el lector Python; la mayor parte de la lógica C# no se compila ni se prueba en CI; la UI se compone a la vez desde escenas y desde código con helpers duplicados; y varias reglas viven dentro de clases grandes con estado estático y acceso directo a `PlayerPrefs`. Para las funcionalidades deportivas previstas (repeticiones, fases, tempo, rango de movimiento, simetría, historial y objetivos por perfil), cada métrica nueva obligaría a tocar escritor, lector, informe, UI, documentación y pruebas si no se estabiliza antes el contrato.

**Recomendación:** resolver primero **dos habilitadores** antes de acumular métricas deportivas. **H-061** define y versiona el contrato de sesión/análisis y pone la lógica pura C# bajo CI; **H-067** consolida la composición de UI y centraliza el acceso a preferencias. Con H-061 puede empezar **H-062** (primera funcionalidad deportiva); H-067 debe preceder a sumar varias vistas o preferencias nuevas, idealmente en la misma ventana que H-062/H-063. El orden propuesto y los criterios observables están en [funcionalidades deportivas priorizadas](#funcionalidades-deportivas-priorizadas).

## Alcance, método y límites

- **Fuentes leídas:** scripts de `Tesis Unity/Assets/Scripts`, escenas, perfiles de `Tesis Unity/Assets/Resources/PerfilesEjercicio`, analizador Python, pruebas de `tests/`, [CI](../.github/workflows/ci.yml), [plan de calidad](plan-calidad-arquitectura.md), [plan de usabilidad](plan-usabilidad-frontend.md), [flujo de la aplicación](app_flow.md), [arquitectura](architecture.md), [convenciones](conventions.md), [verificación](verification.md) e informes de `progress/`.
- **Métricas usadas:** número de scripts y líneas, tamaños de escena, recuento de llamadas a `PlayerPrefs`, líneas aproximadas de búsqueda de objetos/componentes y tamaño de los archivos de prueba. Las líneas son un **proxy** de tamaño y acoplamiento, no una auditoría de bugs ni una medición de calidad.
- **Distinción:** lo **observado** se lee directamente en el código, los assets, la CI o los documentos enlazados. Lo **inferido** es una consecuencia razonada sobre coste de cambio o riesgo; no se presenta como fallo reproducido.
- **Límites:** sin ejecución de Unity ni del banco aislado; sin hardware, sensores ni captura real; sin participantes; sin perfilado de rendimiento ni medición de tiempos de CI en esta revisión. Las afirmaciones sobre comportamiento en ejecución se apoyan en los informes rastreados, no en una reproducción nueva.
- **Estado externo vigente:** [H-047](../feature_list.json) sigue pendiente (3–5 participantes nuevos); la ejecución física de [H-050](protocolo-precision-angular.md) sigue aplazada; H-020 está bloqueada por permisos y bloqueo de carpeta. Ciclismo y carga en kg están fuera de alcance; **Sin carga externa** es una condición de sesión, no una métrica de carga.

## Mapa de módulos

Vocabulario usado en esta evaluación (guía `codebase-design`): un **módulo** es cualquier pieza con **interfaz** (lo que el llamador debe saber: tipos, invariantes, orden, errores, configuración) e **implementación**. Un módulo es **profundo** o de interfaz pequeña cuando mucha conducta queda detrás de una superficie reducida. Un **seam** es el lugar donde la interfaz vive y donde se puede sustituir comportamiento sin editar ese lugar. Un **adaptador** satisface una interfaz en un seam (por ejemplo, el puerto serie simulado frente al real). Se evita hablar de «componentes» o «servicios» para no mezclar niveles.

### Módulos con interfaz pequeña (profundos)

| Módulo | Interfaz y comportamiento | Evidencia |
|---|---|---|
| `ContinuidadToma` | Recibe tiempos, lecturas y estado de orientación; devuelve continuar/cortar, motivo y punto de corte. Regla pura, sin escena. | [ContinuidadToma.cs](../Tesis%20Unity/Assets/Scripts/ContinuidadToma.cs) (52 líneas), [VerificarContinuidadToma.cs](../tests/VerificarContinuidadToma.cs) y [ContinuidadToma.csproj](../tests/ContinuidadToma.csproj), compilado y probado en CI. |
| `DecodificadorTelemetria` | Valida una línea del lector y devuelve la muestra IMU y el timestamp opcional. | [DecodificadorTelemetria.cs](../Tesis%20Unity/Assets/Scripts/DecodificadorTelemetria.cs) y [VerificarDecodificadorTelemetria.cs](../tests/VerificarDecodificadorTelemetria.cs). |
| `PoliticaIntervaloMuestra` | Calcula el intervalo entre muestras con timestamp y llegada explícitos; el estado se pasa por referencia; no usa `Time` ni `Mathf`. | [PoliticaIntervaloMuestra.cs](../Tesis%20Unity/Assets/Scripts/PoliticaIntervaloMuestra.cs) (81 líneas) y [VerificarPoliticaIntervaloMuestra.cs](../tests/VerificarPoliticaIntervaloMuestra.cs). |
| `PerfilEjercicio` | Asset de datos con nombre, familia, seis slots, referencia CSV, referencia sintética, articulaciones destacadas y vista de cámara; valida referencia y resuelve slots. | [PerfilEjercicio.cs](../Tesis%20Unity/Assets/Scripts/PerfilEjercicio.cs) (122 líneas), assets en [PerfilesEjercicio](../Tesis%20Unity/Assets/Resources/PerfilesEjercicio) y [verificar_referencias.py](../tests/verificar_referencias.py). |
| `ResultadoComparacion` y `SalidaAnalizadorDtw` | Convierten la salida del analizador (`__JSON_DATA__` y texto) en un resultado estructurado con similitud, cobertura, duraciones, rutas y errores. | [ResultadoComparacion.cs](../Tesis%20Unity/Assets/Scripts/ResultadoComparacion.cs) (180 líneas). |
| `TrabajoComparacion` | Recibe rutas y bytes de CSV, ejecuta el analizador fuera de la escena, aísla temporales, cancela y publica un `ResultadoComparacion`. | [TrabajoComparacion.cs](../Tesis%20Unity/Assets/Scripts/TrabajoComparacion.cs) (233 líneas) y [VerificarTrabajoComparacion.cs](../tests/VerificarTrabajoComparacion.cs). |

Estos módulos ya funcionan como seams: sus pruebas cruzan la interfaz sin abrir una escena. `ContinuidadToma` es el único que además se compila en CI sin Unity; los demás se prueban en el banco Unity ([verificación](verification.md)).

### Módulos con interfaz grande o difusa

| Módulo | Por qué su interfaz es grande o difusa | Evidencia |
|---|---|---|
| `Conexion` | Mezcla transporte serie, lectura por hilo, decodificación, filtro Madgwick, mapeo de ejes y calibración. Su estado accesible es amplio y toca el puerto y la escena. | [Conexion.cs](../Tesis%20Unity/Assets/Scripts/Conexion.cs) (759 líneas). |
| `GrabadorDatosCSV` | Mezcla estado de la toma, esquema y cálculo de ángulos del CSV, publicación en disco, diagnóstico y reintento. | [GrabadorDatosCSV.cs](../Tesis%20Unity/Assets/Scripts/GrabadorDatosCSV.cs) (803 líneas). |
| `ComparadorSesionesMoCap` | Mezcla selección de archivos, construcción y estado de UI, orquestación del análisis y presentación del resultado. | [ComparadorSesionesMoCap.cs](../Tesis%20Unity/Assets/Scripts/ComparadorSesionesMoCap.cs) (991 líneas). |
| `ControladorHuesosMoCap` | Mezcla mapeo de sensores a huesos, calibración de montaje y restricciones anatómicas del avatar. | [ControladorHuesosMoCap.cs](../Tesis%20Unity/Assets/Scripts/ControladorHuesosMoCap.cs) (1.023 líneas). |
| `VistaCapturaMoCap` | Presenta Preparación, Captura y ejes; construye y ajusta la disposición, el foco y los estados de UI en una escena híbrida. | [VistaCapturaMoCap.cs](../Tesis%20Unity/Assets/Scripts/VistaCapturaMoCap.cs) (991 líneas). |
| `SuperposicionAngulosArticulares` | Dibuja y posiciona la superposición 3D de ángulos; rangos verde/amarillo serializados genéricos, no por perfil. | [SuperposicionAngulosArticulares.cs](../Tesis%20Unity/Assets/Scripts/SuperposicionAngulosArticulares.cs) (774 líneas). |
| `GestorConfiguracionInicial`, `FilaConfiguracionSensor`, `GestorMenuPrincipal` | Pantallas y filas que leen preferencias, escriben estado de preparación y construyen UI; sus interfaces se solapan con las escenas. | [GestorConfiguracionInicial.cs](../Tesis%20Unity/Assets/Scripts/GestorConfiguracionInicial.cs) (644 líneas), [FilaConfiguracionSensor.cs](../Tesis%20Unity/Assets/Scripts/FilaConfiguracionSensor.cs) (544 líneas), [GestorMenuPrincipal.cs](../Tesis%20Unity/Assets/Scripts/GestorMenuPrincipal.cs) (368 líneas). |
| `ConfigurarEscenaEjercicio` | Es un puente estático entre escenas: `sinCargaExterna` y `sesionParaComparar` son campos `static` que se reinician con un callback de ciclo de vida. | [ConfigurarEscenaEjercicio.cs](../Tesis%20Unity/Assets/Scripts/ConfigurarEscenaEjercicio.cs). |

**Adaptadores existentes y seams de facto:** escena/objetos serializados, puerto serie CP210x o simulado, disco (`Registros_MoCap/`, temporales), `PlayerPrefs`, proceso del analizador (`.exe` o Python) y avatar Humanoid (`Animator`/`Transform`). La sección [adaptadores y estado estático](#5-estado-estático-y-acoplamiento-a-escena) concentra el coste de sustituir estos extremos en pruebas.

## Fortalezas a preservar

- **Contratos explícitos y compatibilidad:** protocolo de telemetría de 22 bytes y flujo de datos ([arquitectura](architecture.md#arquitectura-y-flujo-de-datos)), CSV con cabeceras angulares, `SinCargaExterna` y cálculo DTW ([manual de cálculo y análisis](../Tesis%20Unity/Documentacion/manual_calculo_angulos_y_ia.md)), `.diagnostico.json` con esquema versionado ([H-053](../progress/impl_H-053.md)) y salida `__JSON_DATA__` del analizador ([arquitectura](architecture.md#arquitectura-y-flujo-de-datos)). Hay pruebas de compatibilidad con CSV legados.
- **Perfiles por datos:** cinco assets ([Press banca plano](../Tesis%20Unity/Assets/Resources/PerfilesEjercicio/Press%20banca%20plano.asset), [Press banca inclinado](../Tesis%20Unity/Assets/Resources/PerfilesEjercicio/Press%20banca%20inclinado.asset), [Press de hombros de pie](../Tesis%20Unity/Assets/Resources/PerfilesEjercicio/Press%20de%20hombros%20de%20pie.asset), [Sentadilla](../Tesis%20Unity/Assets/Resources/PerfilesEjercicio/Sentadilla.asset), [Peso muerto](../Tesis%20Unity/Assets/Resources/PerfilesEjercicio/Peso%20muerto.asset)), todos de seis slots y con `admiteSinCargaExterna` y `referenciaSintetica`. H-045 validó una variante definida solo por datos ([informe](../progress/impl_H-045.md)).
- **Captura tolerante a fallos:** regla de continuidad y corte de 250 ms, recorte del tramo válido, publicación atómica del CSV, reintento sin sobrescribir, diagnóstico por toma y estados visibles separados de puerto, tramas y sensores ([H-049](../progress/impl_H-049.md), [H-051](../progress/impl_H-051.md), [H-053](../progress/impl_H-053.md)).
- **CI del arnés:** `init.ps1`, compilación y prueba de `ContinuidadToma.cs` con .NET, verificación de enlaces/índice de wiki, referencias de perfiles y suite Python CSV/DTW ([ci.yml](../.github/workflows/ci.yml)).
- **Documentación y evidencia con límites:** informes de implementación y revisión, wiki navegable, protocolo de precisión con criterios previos y distinción entre evidencia sintética, simulada y física ([protocolo de precisión angular](protocolo-precision-angular.md)).
- **Seams ya probados:** `ContinuidadToma`, `PoliticaIntervaloMuestra`, `DecodificadorTelemetria`, `ResultadoComparacion`, `TrabajoComparacion` y `PerfilEjercicio` evitan rehacer toda la arquitectura para empezar a medir.

## Deuda técnica priorizada

Prioridad por **impacto en el cambio** (cuánto cuesta añadir o corregir una regla o una vista), no por número de líneas. Cada punto distingue observado de inferido.

### 1. Contrato de sesión y análisis implícito y duplicado

- **Evidencia (observado):** las cabeceras y columnas se definen a la vez en [GrabadorDatosCSV.cs](../Tesis%20Unity/Assets/Scripts/GrabadorDatosCSV.cs) y en [calcular_dtw.py](../Tesis%20Unity/codigos%20python/calcular_dtw.py) (137 líneas); [comparar_sesiones.py](../Tesis%20Unity/codigos%20python/comparar_sesiones.py) (236 líneas) lee CSV, imprime informe y genera PNG. El CSV y el cálculo están documentados en [manual_calculo_angulos_y_ia.md](../Tesis%20Unity/Documentacion/manual_calculo_angulos_y_ia.md); el flujo y el diagnóstico, en [arquitectura](architecture.md#arquitectura-y-flujo-de-datos) y [H-053](../progress/impl_H-053.md). El resultado se comunica por `__JSON_DATA__` y texto, y `ResultadoComparacion` interpreta ambos.
- **Consecuencia (inferido):** extender una métrica (repeticiones, fases, ROM, simetría) exige tocar escritor C#, lector/analizador Python, informe, UI, documentación y pruebas. Es el **habilitador principal** para nuevas funcionalidades y el mayor riesgo de deriva entre lados.
- **Recomendación:** H-061: documentar y versionar el contrato (cabeceras, columnas angulares, `SinCargaExterna`, `.diagnostico.json`, campos JSON y extensiones opcionales), con una prueba de contrato que compare el conjunto aceptado por C# y por Python y conserve CSV legados.
- **Esfuerzo/riesgo:** medio / medio (compatibilidad de archivos y auxiliares anteriores). **Tipo:** observado en el código; consecuencia inferida.

### 2. Lógica C# pura sin compilación ni pruebas en CI

- **Evidencia (observado):** el job `harness` de [ci.yml](../.github/workflows/ci.yml) ejecuta `init.ps1` y compila **solo** `ContinuidadToma.cs` con [ContinuidadToma.csproj](../tests/ContinuidadToma.csproj), que incluye `ContinuidadToma.cs` (52 líneas) y su prueba. El resto del C# runtime —incluida UI, captura, serial y ángulos— no se compila en CI. El preflight de Unity es estático y no compila ([verificación](verification.md)). El job `analizador` cubre Python, no C#.
- **Consecuencia (inferido):** un error de compilación o de regla en el resto de C# solo se detecta al abrir Unity; las reglas puras que ya existen (decodificación, intervalo, perfiles) no tienen la misma red de seguridad que `ContinuidadToma`.
- **Recomendación:** H-061: extraer y mantener la lógica pura (al menos esquema/ángulos, perfiles y continuidad) en archivos sin dependencias de Unity, compilarla y probarla con `dotnet` en CI, con casos negativos en copias aisladas, sin intentar compilar toda la UI.
- **Esfuerzo/riesgo:** medio / bajo (los seams ya existen y el SDK .NET ya está en CI).

### 3. UI híbrida escena + código y helpers duplicados

- **Evidencia (observado):** las escenas [EscenaCapturaMoCap.unity](../Tesis%20Unity/Assets/Scenes/EscenaCapturaMoCap.unity) (308 KB), [EscenaComparacion.unity](../Tesis%20Unity/Assets/Scenes/EscenaComparacion.unity) (128 KB) y [MenuPrincipal.unity](../Tesis%20Unity/Assets/Scenes/MenuPrincipal.unity) (49 KB) contienen objetos UI serializados (`Canvas`, `Button`, `Panel`, `Text`) que conviven con construcción dinámica de UI desde código. Los cinco archivos de UI/escena (`VistaCapturaMoCap`, `ComparadorSesionesMoCap`, `GestorMenuPrincipal`, `FilaConfiguracionSensor`, `GraficoSimilitudMoCap`) suman 3.053 líneas. Hay helpers duplicados: `CrearRect`, `CrearRotulo`, `NuevoBoton`, `Caja`, `Mover`, `Pintar`, `UbicarEnSeleccion` y `CrearSelector`.
- **Consecuencia (inferido):** cambiar disposición, foco o estilos exige editar escena y código y repetir comprobaciones visuales; el coste crece con cada vista deportiva nueva. **No es un bug funcional** demostrado en esta evaluación.
- **Recomendación:** H-067: limitar la construcción dinámica a listas y estados variables; llevar la disposición estable a prefabs/escenas o a un único compositor compartido, sin coordenadas duplicadas; reutilizar estilos/foco desde un solo módulo; conservar el banco visual en 640 × 480, 1536 × 864 y 3840 × 1080.
- **Esfuerzo/riesgo:** medio-alto / medio (regresiones visuales y de foco; requiere pruebas por vista).

### 4. Monolitos y responsabilidades mezcladas

- **Evidencia (observado):** tamaños y mezclas de responsabilidad en [ControladorHuesosMoCap.cs](../Tesis%20Unity/Assets/Scripts/ControladorHuesosMoCap.cs) (1.023 líneas: mapeo + calibración + restricciones anatómicas), [VistaCapturaMoCap.cs](../Tesis%20Unity/Assets/Scripts/VistaCapturaMoCap.cs) (991), [ComparadorSesionesMoCap.cs](../Tesis%20Unity/Assets/Scripts/ComparadorSesionesMoCap.cs) (991: selección + UI + orquestación + presentación), [GrabadorDatosCSV.cs](../Tesis%20Unity/Assets/Scripts/GrabadorDatosCSV.cs) (803: estado de toma + esquema/ángulos CSV + publicación + diagnóstico + reintento), [SuperposicionAngulosArticulares.cs](../Tesis%20Unity/Assets/Scripts/SuperposicionAngulosArticulares.cs) (774), [Conexion.cs](../Tesis%20Unity/Assets/Scripts/Conexion.cs) (759: transporte serie + decodificación + Madgwick + mapeo + calibración), [GestorConfiguracionInicial.cs](../Tesis%20Unity/Assets/Scripts/GestorConfiguracionInicial.cs) (644) y [FilaConfiguracionSensor.cs](../Tesis%20Unity/Assets/Scripts/FilaConfiguracionSensor.cs) (544).
- **Consecuencia (inferido):** un cambio en una regla obliga a leer y comprobar su entorno de escena; las pruebas unitarias requieren montar objetos y no cubren la regla aislada. El tamaño por sí solo no prueba un defecto.
- **Recomendación:** aplicar la etapa 2 del [plan de calidad](plan-calidad-arquitectura.md): separar un límite a la vez donde el coste de cambio o la prueba lo justifiquen (por ejemplo, extraer reglas de ángulos/esquema de `GrabadorDatosCSV` y de perfiles en H-061), medir antes/después y no dividir solo por líneas.
- **Esfuerzo/riesgo:** alto / medio (refactor sobre flujo crítico; requiere caracterizar antes).

### 5. Estado estático y acoplamiento a escena

- **Evidencia (observado):** [ConfigurarEscenaEjercicio.cs](../Tesis%20Unity/Assets/Scripts/ConfigurarEscenaEjercicio.cs) tiene campos `static` (`sinCargaExterna`, `sesionParaComparar`) que transfieren estado entre escenas y se reinician en `SubsystemRegistration`. Líneas que coinciden con `GetComponent<`, `FindObjectOfType`, `FindFirstObjectByType`, `FindAnyObjectByType`, `GameObject.Find(`, `.transform.Find(` o `global.Find(`: `VistaCapturaMoCap` 24, `ComparadorSesionesMoCap` 15, `GestorMenuPrincipal` 9, `FilaConfiguracionSensor` 5, `GestorConfiguracionInicial` 7. El patrón excluye búsquedas en listas o diccionarios.
- **Consecuencia (inferido):** las pruebas de reglas que viven en esos archivos necesitan una escena o un montaje equivalente; el estado entre escenas es implícito y depende del orden de carga y de un callback estático. Esto complica las pruebas de sesión/análisis previstas.
- **Recomendación:** sustituir el traspaso estático por un contrato de sesión explícito y pequeño (H-061), inyectado o guardado en un punto de entrada controlado; en H-067 reducir búsquedas de objetos y pasar dependencias por la interfaz de cada vista.
- **Esfuerzo/riesgo:** medio / medio (puede alterar el orden de inicialización de escenas; probar el recorrido completo en Unity).

### 6. `PlayerPrefs` disperso

- **Evidencia (observado):** 29 llamadas a `PlayerPrefs` en 5 archivos: `GestorConfiguracionInicial` (9), `ControladorModoVentana` (9), `ConfigurarEscenaEjercicio` (4), `SuperposicionAngulosArticulares` (4) y `ControladorHuesosMoCap` (3). Las claves documentadas (`MoCap_COM`, `MoCap_MAC_<Slot>`, `MoCap_MapX/Y/Z_<Slot>`) están en [convenciones](conventions.md).
- **Consecuencia (inferido):** la persistencia queda mezclada con reglas y UI; añadir una preferencia exige tocar varias capas y aumenta el riesgo de que una prueba escriba en la clave real del usuario.
- **Recomendación:** H-067: centralizar las claves y valores por defecto en un adaptador de preferencias con una clave aislada para pruebas, preservando la compatibilidad de identidad y almacenamiento de H-020.
- **Esfuerzo/riesgo:** bajo-medio / bajo-medio (migración de claves sensibles; verificar que se conservan valores existentes).

### 7. Pruebas Unity monolíticas fuera de CI

- **Evidencia (observado):** hay 11 archivos `Verificar*.cs` en `tests/` con 5.068 líneas; los mayores son [VerificarPerfilEjercicio.cs](../tests/VerificarPerfilEjercicio.cs) (1.772), [VerificarVistaCaptura.cs](../tests/VerificarVistaCaptura.cs) (1.597) y [VerificarVistaComparacion.cs](../tests/VerificarVistaComparacion.cs) (623). Requieren Unity y no corren en CI.
- **Consecuencia (inferido):** la realimentación es lenta y los fallos dentro de archivos grandes cuestan de aislar; la cobertura del banco Unity es valiosa como integración, pero no compensa la falta de pruebas puras en CI.
- **Recomendación:** conservar el banco Unity como evidencia de integración y de disposición; añadir pruebas focalizadas de lógica pura que corran en CI (H-061) y dividir un archivo de banco solo cuando se toque por una feature.
- **Esfuerzo/riesgo:** medio / bajo (no requiere infraestructura nueva).

### 8. `.exe` del analizador fuera de CI

- **Evidencia (observado):** `TrabajoComparacion` prefiere `analizador_mocap_dtw.exe` y usa `comparar_sesiones.py` como respaldo; está documentado en el [manual](../Tesis%20Unity/Documentacion/manual_calculo_angulos_y_ia.md). La CI prueba Python (`verificar_analizador.py`) pero no el `.exe` empaquetado; la verificación de `--ejecutable` queda como paso manual para entregas que lo actualizan ([verificación](verification.md)).
- **Consecuencia (inferido):** el binario puede quedar desactualizado o con un empaquetado distinto del script y pasar CI sin detectarse; el usuario final usa primero el `.exe`.
- **Recomendación:** añadir una comprobación programada o de release que ejecute la misma suite con `--ejecutable`, sin convertirla en requisito diario si el binario no está versionado; documentar versión y huella del auxiliar.
- **Esfuerzo/riesgo:** bajo / bajo (depende de disponibilidad del binario y de su receta de compilación).

### 9. Rendimiento sin línea base automatizada

- **Evidencia (observado):** hay mediciones manuales registradas en [H-039](../progress/impl_H-039.md), [H-040](../progress/impl_H-040.md) y [H-053](../progress/impl_H-053.md) (latencia hasta la pose, p95 de fotograma, reemplazos, memoria y cadencias), pero la CI no ejecuta un escenario de rendimiento ni compara una línea base.
- **Consecuencia (inferido):** una regresión en captura, pose o presentación solo se descubre tras ejecutar manualmente un banco en Unity/Player; no hay presupuesto automático que la detenga.
- **Recomendación:** mantener el escenario reproducible de seis nodos simulados documentado en el plan de calidad y repetirlo antes/después de cambios en captura o UI; fijar presupuestos después de tener línea base estable, sin llevarlo a CI como bloqueo rígido antes de tiempo.
- **Esfuerzo/riesgo:** medio / bajo (requiere Unity y un entorno estable).

### 10. Puente MCP en runtime (protegido por define) y deriva docs/código

- **Evidencia (observado):** [UnityMcpBridge.cs](../Tesis%20Unity/Assets/Scripts/UnityMcpBridge.cs) (398 líneas) escucha HTTP en el Editor/desarrollo y está guardado por `#if !SINCO_DISTRIBUCION || UNITY_EDITOR`. La [wiki](wiki/AGENTS.md) y `verificar_wiki.py` comprueban que los enlaces y el índice existan, pero no que una cifra o una afirmación sigan siendo verdaderas; la revisión humana y las pruebas de comportamiento cubren esa parte.
- **Consecuencia (inferido):** el puente tiene riesgo bajo si la compilación de distribución define `SINCO_DISTRIBUCION`, pero conviene comprobarlo en cada receta de build; la documentación puede quedar desactualizada aunque sus enlaces resuelvan.
- **Recomendación:** conservar la guarda de compilación y verificar el define en la receta de distribución; en documentación, enlazar fuente/prueba junto a cada afirmación y hacer revisión de contenidos en las ingestas de wiki, no solo de navegación. No exponer el puente en el Player distribuible.
- **Esfuerzo/riesgo:** bajo / bajo.

## Funcionalidades deportivas priorizadas

La tabla siguiente ordena las funcionalidades ya registradas en el [backlog](../feature_list.json). El primer orden es un **habilitador**, no una funcionalidad deportiva visible; después va H-062 y las demás. El orden expresa dependencias recomendadas, no cambia el estado del backlog.

| Orden | H | Funcionalidad | Prioridad | Valor | Depende de | Riesgo | Criterios observables |
|---:|---|---|---|---|---|---|---|
| 0 | H-061 | Definir el contrato de sesión y probar la lógica pura C# en CI | P1 | Habilitador: hace explícito y comprobable el contrato antes de sumar métricas | Contratos actuales de CSV/JSON y seams existentes | Medio por compatibilidad de CSV legados y auxiliares | Contrato versionado y documentado; una prueba demuestra que escritor C# y lector Python aceptan el mismo conjunto; lógica pura compila y pasa con `dotnet` en CI; `init.ps1`, suite actual y preflight verdes |
| 1 | H-062 | Detectar repeticiones, fases y tempo en los cinco ejercicios de fuerza | P1 | Primera métrica deportiva útil: convierte la sesión en repeticiones con inicio, fin y tempo | H-061 (contrato y pruebas puras) | Medio: señal parcial, pausas y definición por ejercicio | Un módulo sin UI recibe CSV y perfil y devuelve repeticiones, fases y tempo; los cinco ejercicios declaran articulación principal por datos; casos con tres repeticiones, pausa, repetición parcial y señal parcial dan conteo/avisos esperados; DTW y captura no cambian |
| 2 | H-063 | Medir rango de movimiento y simetría bilateral por repetición | P1 | Métrica descriptiva reutilizable por entrenador e historial | H-062 (fases por repetición) y H-061 | Medio: lados ausentes, cobertura y lectura como evaluación técnica | Por repetición: mínimo, máximo y amplitud de articulaciones comparables; diferencia bilateral solo con ambos lados; casos simétrico, asimétrico y de un solo lado; DTW no cambia; el informe/Resultados aclaran que es descriptivo y muestran procedencia y cobertura |
| 3 | H-067 | Consolidar la composición de UI y el acceso a preferencias | P2 | Habilitador de UI: reduce el coste de cada vista/preferencia nueva | H-061 recomendado para no duplicar estados; puede avanzar por vistas | Medio: regresiones visuales y de foco | Construcción dinámica limitada a listas/estados; disposición estable en escena/prefab o compositor único; estilos y foco reutilizados; claves de `PlayerPrefs` en adaptador con clave aislada de pruebas; recorridos de foco/layout pasan en 640 × 480, 1536 × 864 y 3840 × 1080 |
| 4 | H-064 | Conservar un historial local de sesiones y mostrar progreso | P2 | Permite ver evolución por perfil y condición sin conexión | H-062 y H-063 (métricas estables) y H-067 (persistencia/UI) | Medio: archivos ausentes o corruptos, versionado y privacidad local | Índice local versionado y reconstruible con perfil, fecha, condición sin carga, duración, similitud, cobertura y métricas; tolera ausentes/corruptos; la UI compara evolución de similitud, repeticiones y ROM; no sube datos ni modifica CSV/JSON/PNG; sesiones antiguas se listan con lo disponible; prueba en copia aislada |
| 5 | H-066 | Exportar un informe de sesión para entrenador o revisión | P3 | Entrega un artefacto legible y autocontenido para revisión externa | H-062, H-063 e idealmente H-064 para incluir métricas | Bajo científico: resume datos ya calculados | Informe sin red con similitud, cobertura, duraciones, repeticiones, ROM, simetría, procedencia y límites; marca demostraciones y datos parciales; funciona con Python y auxiliar autónomo; prueba con sesión sintética y CSV legado; un fallo del informe no impide comparar ni acceder a artefactos |
| 6 | H-065 | Aplicar objetivos angulares por perfil en la superposición de Captura | P2 | Guía visual configurable durante la captura | H-047 y ejecución física de H-050 para no prometer precisión; H-061 para validación por datos | Medio-alto si se interpreta como evaluación; bajo si se limita a guía | El perfil declara rangos opcionales por articulación y fase; sin rangos se conserva el comportamiento actual; distingue ausencia de señal y cobertura; no cambia fórmulas ni CSV; el editor valida y la UI aclara que es guía configurable, no evaluación de seguridad; H-047/H-050 siguen como límites explícitos |

### Por qué este orden

- **H-062 es la primera funcionalidad deportiva** porque sin repeticiones y fases no se pueden definir ROM, simetría, tempo ni progreso por repetición. Convierte una comparación global de similitud en una medida interpretable para los cinco ejercicios de fuerza ya presentes.
- **H-061 es su habilitador** porque H-062 añade campos al JSON y al informe, necesita declarar la articulación principal por perfil y pruebas con casos sintéticos; sin contrato explícito y lógica pura en CI, cada cambio de H-062 tendría que atravesar C#, Python, UI, documentación y pruebas Unity sin red automatizada.
- **H-063 reutiliza los límites** de cada repetición completa de H-062. El [contrato de la extensión](contrato-sesion.md#rango-de-movimiento-y-diferencia-bilateral-extensión-h-063) define el rango de movimiento y la diferencia bilateral en el CSV evaluado y la cobertura necesaria por serie y par.
- **H-067 reduce el coste de las UI nuevas** (historial, informe, rangos por perfil) y de las preferencias que introducirán; se recomienda antes de multiplicar vistas, aunque puede avanzar en paralelo a H-062/H-063 por partes acotadas.
- **H-064 necesita métricas estables:** un historial que compare repeticiones, ROM o simetría debe fijar antes el significado y la cobertura de esas métricas (H-062/H-063) y resolver dónde persiste (H-067).
- **H-065 depende de H-047 y H-050 para no prometer precisión:** la superposición con rangos objetivo puede ser una guía visual configurable, pero no debe presentarse como evaluación técnica, de seguridad ni de precisión angular mientras no existan participantes nuevos (H-047) y la ejecución física del protocolo de precisión (H-050), hoy aplazada.
- **H-066 es de bajo riesgo científico** porque exporta y contextualiza métricas ya calculadas, con procedencia y límites, sin crear nuevas afirmaciones sobre el movimiento; aun así conviene después de estabilizar las métricas que resume.

### Qué no hacer todavía

- **Carga en kg:** fuera de alcance. **Sin carga externa** es una condición de sesión ya existente; no crear campos de kilogramos, RPE ni estimaciones de fuerza/potencia sin una validación específica.
- **Ciclismo:** fuera de alcance de esta etapa; el catálogo y las métricas propuestas son de los cinco ejercicios de fuerza.
- **Detección automática de ejercicio:** no inferir el ejercicio desde el CSV; el perfil seleccionado y su articulación principal declarada por datos son la fuente de verdad.
- **Feedback en vivo antes de validar precisión:** no mostrar evaluación correctiva, seguridad o calidad técnica en tiempo real hasta tener protocolo físico y evidencia con usuarios; H-065 queda como guía configurable y explícitamente no normativa.
- **Microservicios, base de datos o contenedores:** el analizador sigue siendo un proceso local y el almacenamiento, archivos locales; no añadir infraestructura distribuida, servicios en la nube ni un contenedor de dependencias global mientras los seams actuales y `dotnet`/Python locales basten.

## Secuencia recomendada

| Ventana | Trabajo principal | Resultado esperado |
|---|---|---|
| **0–2 semanas** | H-061: documentar/versionar contrato de sesión y análisis; extraer reglas puras de esquema/ángulos, perfiles y continuidad; añadir compilación/pruebas `dotnet` en CI; prueba de contrato C#–Python con CSV legados. En paralelo, inventariar claves de `PlayerPrefs` y helpers de UI para H-067. Mantener H-047 en preparación (3–5 participantes) y no reactivar H-050 física sin condiciones. | Contrato con una sola fuente y pruebas en CI; `init.ps1` y suites actuales verdes; sin cambiar aún el comportamiento de captura/DTW. |
| **2–4 semanas** | H-062: módulo de repeticiones, fases y tempo por perfil, con campos opcionales en JSON/informe/Resultados y pruebas sintéticas de los cinco ejercicios. H-063 después de fijar fases. Iniciar H-067 por los helpers y el adaptador de preferencias que más toque H-062/H-063. | Primeras métricas deportivas visibles y cubiertas por pruebas puras y banco Unity; UI nueva construida sobre helpers comunes. |
| **4–8 semanas** | H-064 sobre métricas estables y preferencias centralizadas; H-066 autocontenido; H-065 solo como guía configurable o condicionada a H-047/H-050; comprobación del `.exe` del analizador en release y primera línea base de rendimiento repetible. | Historial local y exportación disponibles; límites científicos visibles; deuda de UI/preferencias reducida y evidencia de rendimiento repetible. |

La prioridad del backlog manda si cambia el orden o aparece una urgencia; esta secuencia no activa por sí misma ninguna feature.

## Indicadores para la próxima retrospectiva

- **Cobertura de compilación y pruebas C# en CI:** qué reglas puras se compilan sin Unity y cuántas pruebas las cubren (punto de partida: solo `ContinuidadToma` y su prueba). Objetivo: contrato de sesión/análisis, perfiles y continuidad con casos positivos y negativos en CI.
- **Coste de añadir una métrica o un perfil:** archivos y capas que hay que tocar, número de pruebas nuevas y tiempo hasta tener evidencia verde. Objetivo: añadir una métrica no debe obligar a reescribir UI ni romper CSV legados; un perfil se sigue definiendo por datos.
- **Duplicación de coordenadas y helpers de UI:** número de helpers de composición duplicados y coordenadas repetidas entre escenas y scripts antes/después de H-067.
- **Tiempo de CI:** duración de los jobs `harness` y `analizador` y estabilidad de ambos tras añadir pruebas puras; debe seguir siendo una comprobación rápida y sin Editor.
- **Éxito de tareas con usuarios:** en la ronda de H-047 (3–5 participantes nuevos) registrar por tarea si se completó sin ayuda, dudas, recuperación y si se interpretaron similitud y cobertura (por ejemplo 100 % en 1 de 4) sin indicaciones del facilitador; usar el resultado para revisar prioridades de UI, no como validación de precisión.
- **Regresiones descubiertas tarde:** fallos que aparezcan solo en Unity o en el Player tras los cambios deportivos; si aumentan, reforzar los seams y las pruebas puras antes de sumar métricas.

## Fuentes

- [Arquitectura de SINCO](architecture.md) · [Verificación y evidencia](verification.md) · [Convenciones](conventions.md) · [Flujo de la aplicación](app_flow.md)
- [Plan incremental de calidad y arquitectura](plan-calidad-arquitectura.md) · [Plan incremental de usabilidad y front end](plan-usabilidad-frontend.md)
- [Backlog](../feature_list.json) · [CI](../.github/workflows/ci.yml) · [ContinuidadToma.csproj](../tests/ContinuidadToma.csproj)
- [Manual de cálculo de ángulos y análisis](../Tesis%20Unity/Documentacion/manual_calculo_angulos_y_ia.md) · [Calcular DTW](../Tesis%20Unity/codigos%20python/calcular_dtw.py) · [Comparar sesiones](../Tesis%20Unity/codigos%20python/comparar_sesiones.py)
- [Protocolo de precisión angular](protocolo-precision-angular.md) · [H-049](../progress/impl_H-049.md) · [H-050](../progress/review_H-050.md) · [H-051](../progress/impl_H-051.md) · [H-053](../progress/impl_H-053.md)
- [Síntesis en la wiki](wiki/salud-arquitectonica.md) · [Informe de implementación de H-060](../progress/impl_H-060.md)
