using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.Json;

public static class VerificarLogicaPura
{
    private static readonly string[] ColumnasSesionEsperadas =
    {
        "Tiempo(s)", "Cadera(deg)", "Cadera_Izq(deg)", "Cadera_Der(deg)",
        "Rodilla_Izq(deg)", "Tobillo_Izq(deg)", "Rodilla_Der(deg)", "Tobillo_Der(deg)",
        "Hombro_Izq(deg)", "Codo_Izq(deg)", "Hombro_Der(deg)", "Codo_Der(deg)"
    };

    private static readonly string[] ColumnasAngulosEsperadas =
    {
        "Cadera(deg)", "Cadera_Izq(deg)", "Cadera_Der(deg)",
        "Rodilla_Izq(deg)", "Tobillo_Izq(deg)", "Rodilla_Der(deg)", "Tobillo_Der(deg)",
        "Hombro_Izq(deg)", "Codo_Izq(deg)", "Hombro_Der(deg)", "Codo_Der(deg)"
    };

    public static int Main(string[] args)
    {
        try
        {
            if (args.Length == 2 && args[0] == "--emitir")
            {
                Emitir(args[1]);
                Console.WriteLine("[H-061] PASS contrato emitido");
                return 0;
            }
            if (args.Length != 0)
            {
                Console.Error.WriteLine("Uso: --emitir <carpeta>");
                return 2;
            }
            Ejecutar();
            return 0;
        }
        catch (Exception ex)
        {
            Console.Error.WriteLine(ex);
            return 1;
        }
    }

    public static void Ejecutar()
    {
        VerificarContrato();
        VerificarEsquemaAngulos();
        VerificarCabecera();
        VerificarTomaCsv();
        VerificarReglasPerfil();
        VerificarGuiaAngular();
        VerificarContinuidadToma.Ejecutar();
        VerificarTrabajoComparacion.VerificarSalida(Console.WriteLine);
        VerificarInformeSesion.Ejecutar();
        VerificarHistorial.Ejecutar();
        Console.WriteLine("[H-061] PASS contrato de sesion y logica pura");
    }

    private static void VerificarGuiaAngular()
    {
        const string perfil = "Guía sintética";
        var valido = Rango(ColumnaAngular.CodoIzquierda, FaseGuiaAngular.Ida, 0f, 180f);
        var derecha = Rango(ColumnaAngular.CodoDerecha, FaseGuiaAngular.Ida, 50.5f, 50.5f);
        var vuelta = Rango(ColumnaAngular.CodoIzquierda, FaseGuiaAngular.Vuelta, 10f, 20f);
        var estrecho = Rango(ColumnaAngular.CodoDerecha, FaseGuiaAngular.Vuelta, 89.999f, 90.001f);
        var milésima = Rango(ColumnaAngular.RodillaIzquierda, FaseGuiaAngular.Vuelta, 0.001f, 179.999f);
        foreach (var rangos in new[] { null, Array.Empty<RangoGuiaAngular>(), new[] { valido, derecha, vuelta, estrecho, milésima } })
        {
            Exigir(ReglasPerfilEjercicio.TryValidarGuiaAngular(perfil, rangos, out string error) && error == null,
                $"Se rechazó una guía válida: {error}");
        }
        Exigir(estrecho.FormatearIntervalo() == "89.999°–90.001°" &&
            milésima.FormatearIntervalo() == "0.001°–179.999°" &&
            valido.FormatearIntervalo() == "0°–180°", "Se redondeó o se cambió la notación de un límite admitido.");

        var invalidos = new (RangoGuiaAngular fila, string esperado)[]
        {
            (null, "articulación"),
            (Rango(ColumnaAngular.CaderaPromedio, FaseGuiaAngular.Ida, 0f, 10f), "lado explícito"),
            (Rango((ColumnaAngular)99, FaseGuiaAngular.Ida, 0f, 10f), "articulación"),
            (Rango(ColumnaAngular.CodoIzquierda, FaseGuiaAngular.SinSeleccion, 0f, 10f), "Inicio, Ida o Vuelta"),
            (Rango(ColumnaAngular.CodoIzquierda, (FaseGuiaAngular)(-1), 0f, 10f), "Inicio, Ida o Vuelta"),
            (Rango(ColumnaAngular.CodoIzquierda, FaseGuiaAngular.Inicio, 10f, 5f), "mínimo"),
            (Rango(ColumnaAngular.CodoIzquierda, FaseGuiaAngular.Inicio, -0.1f, 180f), "límites finitos"),
            (Rango(ColumnaAngular.CodoIzquierda, FaseGuiaAngular.Inicio, 0f, 180.1f), "límites finitos"),
            (Rango(ColumnaAngular.CodoIzquierda, FaseGuiaAngular.Inicio, 0.0001f, 180f), "tres decimales"),
            (Rango(ColumnaAngular.CodoIzquierda, FaseGuiaAngular.Inicio, 89.999f, 90.0011f), "tres decimales"),
            (Rango(ColumnaAngular.CodoIzquierda, FaseGuiaAngular.Inicio, float.NaN, 180f), "límites finitos"),
            (Rango(ColumnaAngular.CodoIzquierda, FaseGuiaAngular.Inicio, 0f, float.NaN), "límites finitos"),
            (Rango(ColumnaAngular.CodoIzquierda, FaseGuiaAngular.Inicio, float.NegativeInfinity, 180f), "límites finitos"),
            (Rango(ColumnaAngular.CodoIzquierda, FaseGuiaAngular.Inicio, 0f, float.PositiveInfinity), "límites finitos"),
            (Rango(ColumnaAngular.CodoIzquierda, FaseGuiaAngular.Ida, 40f, 90f), "duplicado")
        };
        foreach (var (fila, esperado) in invalidos)
        {
            Exigir(!ReglasPerfilEjercicio.TryValidarGuiaAngular(perfil, new[] { valido, fila }, out string error) &&
                error.Contains(perfil) && error.Contains("fila 2") && error.Contains(esperado),
                $"Falta diagnóstico accionable ({esperado}): {error}");
        }
        Console.WriteLine("[H-065] PASS validacion de guia angular");

        static RangoGuiaAngular Rango(ColumnaAngular serie, FaseGuiaAngular fase, float minimo, float maximo) =>
            new RangoGuiaAngular { articulacion = serie, fase = fase, minimo = minimo, maximo = maximo };
    }

    private static void VerificarContrato()
    {
        Exigir(ContratoSesion.Version == 1, "La versión del contrato debe ser 1.");
        Exigir(ContratoSesion.VersionDiagnostico == 1, "La versión del diagnóstico debe ser 1.");
        Exigir(ContratoSesion.MarcaSinCargaExterna == "SinCargaExterna", "Marca de sesión inesperada.");
        Exigir(ContratoSesion.ColumnasSesion.SequenceEqual(ColumnasSesionEsperadas),
            "Las columnas de sesión no coinciden con COLUMNAS_SESION.");
        Exigir(ContratoSesion.ColumnasAngulos.SequenceEqual(ColumnasAngulosEsperadas),
            "El catálogo de columnas angulares es incorrecto.");
        Exigir(ContratoSesion.CamposJsonAnalizador.SequenceEqual(
            new[] { "similitud", "nombre_sesion", "carpeta_graficos", "importancias" }),
            "Los campos JSON del analizador son incorrectos.");
    }

    private static void VerificarEsquemaAngulos()
    {
        var todos = Enum.GetValues(typeof(HuesoEsquema)).Cast<HuesoEsquema>().ToList();
        var plan = EsquemaAngulos.Planificar(todos, todos);
        Exigir(plan.Select(c => c.Nombre).SequenceEqual(new[]
        {
            "Cadera(deg)", "Rodilla_Izq(deg)", "Tobillo_Izq(deg)", "Rodilla_Der(deg)",
            "Tobillo_Der(deg)", "Hombro_Izq(deg)", "Codo_Izq(deg)", "Hombro_Der(deg)", "Codo_Der(deg)"
        }), "El plan completo de ángulos no coincide.");
        Exigir(plan[0].Columna == ColumnaAngular.CaderaPromedio, "El plan completo debe usar el promedio de cadera.");

        var consultados = new List<HuesoEsquema>();
        int cantidad = EsquemaAngulos.Contar(todos, (huesos, hueso) => huesos.Contains(hueso), (_, hueso) =>
        {
            consultados.Add(hueso);
            return true;
        });
        Exigir(cantidad == plan.Count && consultados.Count == 9 &&
            consultados.Count(hueso => hueso == HuesoEsquema.Espalda) == 1,
            "El recuento debe coincidir con el plan y consultar la espalda solo una vez.");

        var soloMusloDerecho = new[] { HuesoEsquema.MusloDerecho };
        cantidad = EsquemaAngulos.Contar(soloMusloDerecho, (huesos, hueso) => huesos.Contains(hueso),
            (_, _) => throw new InvalidOperationException("Un muslo sin pelvis no requiere consultar huesos auxiliares."));
        Exigir(cantidad == 0, "Un muslo sin pelvis no activa ángulos.");

        var senal = new HashSet<HuesoEsquema>
        {
            HuesoEsquema.Pelvis, HuesoEsquema.MusloIzquierdo, HuesoEsquema.PiernaIzquierda, HuesoEsquema.PieIzquierdo
        };
        var existentes = new HashSet<HuesoEsquema>
        {
            HuesoEsquema.Pelvis, HuesoEsquema.Espalda, HuesoEsquema.MusloIzquierdo,
            HuesoEsquema.PiernaIzquierda, HuesoEsquema.PieIzquierdo
        };
        var izquierda = EsquemaAngulos.Planificar(senal, existentes);
        Exigir(izquierda.Select(c => c.Nombre).SequenceEqual(new[]
        {
            "Cadera_Izq(deg)", "Rodilla_Izq(deg)", "Tobillo_Izq(deg)"
        }), "El plan unilateral izquierdo no coincide.");
        Exigir(izquierda[0].Columna == ColumnaAngular.CaderaIzquierda, "Columna de cadera izquierda inesperada.");

        var derecha = EsquemaAngulos.Planificar(
            new HashSet<HuesoEsquema> { HuesoEsquema.Pelvis, HuesoEsquema.MusloDerecho },
            new HashSet<HuesoEsquema>
            {
                HuesoEsquema.Pelvis, HuesoEsquema.Espalda, HuesoEsquema.PiernaDerecha
            });
        Exigir(derecha.Count == 1 && derecha[0].Columna == ColumnaAngular.CaderaDerecha &&
            derecha[0].Nombre == "Cadera_Der(deg)", "El plan unilateral derecho no coincide.");

        var sinEspalda = EsquemaAngulos.Planificar(
            new HashSet<HuesoEsquema>
            {
                HuesoEsquema.Pelvis, HuesoEsquema.MusloIzquierdo, HuesoEsquema.MusloDerecho,
                HuesoEsquema.BrazoIzquierdo
            },
            new HashSet<HuesoEsquema>
            {
                HuesoEsquema.Pelvis, HuesoEsquema.MusloIzquierdo, HuesoEsquema.MusloDerecho,
                HuesoEsquema.PiernaIzquierda, HuesoEsquema.PiernaDerecha, HuesoEsquema.BrazoIzquierdo,
                HuesoEsquema.AntebrazoIzquierdo
            });
        Exigir(sinEspalda.Count == 0, "Sin espalda no debe haber cadera ni hombro.");

        var sinPie = new HashSet<HuesoEsquema>
        {
            HuesoEsquema.MusloIzquierdo, HuesoEsquema.PiernaIzquierda, HuesoEsquema.PieIzquierdo
        };
        var sinPieExiste = new HashSet<HuesoEsquema>
        {
            HuesoEsquema.Pelvis, HuesoEsquema.Espalda, HuesoEsquema.MusloIzquierdo, HuesoEsquema.PiernaIzquierda
        };
        var pierna = EsquemaAngulos.Planificar(sinPie, sinPieExiste);
        Exigir(pierna.Select(c => c.Nombre).SequenceEqual(new[] { "Tobillo_Izq(deg)" }),
            "La rodilla exige pie existente; el tobillo no exige dedos existentes.");
        Exigir(EsquemaAngulos.Planificar(sinPie, new HashSet<HuesoEsquema>()).Count == 1,
            "El tobillo no debe depender de huesos existentes.");

        var brazoSenal = new HashSet<HuesoEsquema>
        {
            HuesoEsquema.Pelvis, HuesoEsquema.BrazoDerecho, HuesoEsquema.AntebrazoDerecho,
            HuesoEsquema.ManoDerecha
        };
        var brazoExiste = new HashSet<HuesoEsquema>
        {
            HuesoEsquema.Pelvis, HuesoEsquema.Espalda, HuesoEsquema.BrazoDerecho, HuesoEsquema.AntebrazoDerecho
        };
        var brazo = EsquemaAngulos.Planificar(brazoSenal, brazoExiste);
        Exigir(brazo.Select(c => c.Nombre).SequenceEqual(new[] { "Hombro_Der(deg)" }),
            "El codo exige mano existente; el hombro exige pelvis, espalda y antebrazo.");
    }

    private static void VerificarCabecera()
    {
        string cabecera = EsquemaSesion.Cabecera(
            new[] { "Cadera(deg)" },
            new[] { " Muslo Izquierdo ", "Pecho,Alto" },
            true);
        Exigir(cabecera == "Tiempo(s),Cadera(deg)," +
            "Muslo_Izquierdo_EulerX(deg),Muslo_Izquierdo_EulerY(deg),Muslo_Izquierdo_EulerZ(deg)," +
            "PechoAlto_EulerX(deg),PechoAlto_EulerY(deg),PechoAlto_EulerZ(deg),SinCargaExterna",
            "Cabecera con sensores y marca de sesión inesperada: " + cabecera);
        Exigir(EsquemaSesion.Cabecera(new[] { "Cadera(deg)" }, Array.Empty<string>(), false) ==
            "Tiempo(s),Cadera(deg)", "Cabecera mínima inesperada.");
        Exigir(EsquemaSesion.SanitizarNombreSensor("  A B,C  ") == "A_BC",
            "La sanitización de nombres de sensor cambió.");
    }

    private static void VerificarTomaCsv()
    {
        var culturaOriginal = CultureInfo.CurrentCulture;
        try
        {
            CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("es-ES");
            var toma = new TomaCsv(3, "Tiempo(s),A,B,C", false);
            for (int i = 0; i < 300; i++)
            {
                float[] fila = toma.AgregarFila(out int columna);
                fila[columna++] = 10f + i * 0.5f;
                fila[columna++] = i * 0.25f;
                fila[columna++] = 1.5f;
                fila[columna++] = 2.25f;
                fila[columna++] = 7.5f;
            }

            var salida = new StringWriter(CultureInfo.InvariantCulture);
            toma.Escribir(salida);
            string[] lineas = salida.ToString().Split(new[] { "\r\n", "\n" }, StringSplitOptions.RemoveEmptyEntries);
            Exigir(lineas.Length == 301, $"Se esperaban 301 líneas y hay {lineas.Length}.");
            Exigir(lineas[0] == "Tiempo(s),A,B,C", "Cabecera de TomaCsv inesperada.");
            Exigir(lineas[1] == "0.000,1.50,2.25,7.50", "Primera fila inesperada: " + lineas[1]);
            Exigir(lineas[257] == "64.000,1.50,2.25,7.50",
                "Fila que cruza el bloque de 256 inesperada: " + lineas[257]);
            Exigir(lineas[300] == "74.750,1.50,2.25,7.50", "Última fila inesperada: " + lineas[300]);

            toma.Recortar(10.5f);
            Exigir(toma.Filas == 2, "El recorte debe conservar las filas hasta el instante de corte.");
            var recortada = new StringWriter(CultureInfo.InvariantCulture);
            toma.Escribir(recortada);
            string[] lineasRecortadas = recortada.ToString()
                .Split(new[] { "\r\n", "\n" }, StringSplitOptions.RemoveEmptyEntries);
            Exigir(lineasRecortadas.Length == 3 && lineasRecortadas[2] == "0.250,1.50,2.25,7.50",
                "Salida recortada inesperada.");

            var conCarga = new TomaCsv(1, "Tiempo(s),X,SinCargaExterna", true);
            float[] filaCarga = conCarga.AgregarFila(out int c);
            filaCarga[c++] = 5f;
            filaCarga[c++] = 1.5f;
            filaCarga[c++] = 3.5f;
            var salidaCarga = new StringWriter(CultureInfo.InvariantCulture);
            conCarga.Escribir(salidaCarga);
            string[] lineasCarga = salidaCarga.ToString()
                .Split(new[] { "\r\n", "\n" }, StringSplitOptions.RemoveEmptyEntries);
            Exigir(lineasCarga.Length == 2 && lineasCarga[1] == "1.500,3.50,1",
                "La marca SinCargaExterna debe añadir ,1 al final de cada fila.");
        }
        finally
        {
            CultureInfo.CurrentCulture = culturaOriginal;
        }
    }

    private static void VerificarReglasPerfil()
    {
        Exigir(!ReglasPerfilEjercicio.TryValidarReferencia("Perfil", null, out string error) &&
            error == "Falta asignar un CSV de referencia con datos al perfil «Perfil».",
            "Mensaje de referencia nula inesperado: " + error);
        Exigir(!ReglasPerfilEjercicio.TryValidarReferencia("Perfil", "cabecera\n\n", out error) &&
            error == "El CSV de referencia del perfil «Perfil» solo tiene cabecera. Añade al menos una muestra.",
            "Mensaje de referencia con solo cabecera inesperado: " + error);
        Exigir(ReglasPerfilEjercicio.TryValidarReferencia("Perfil", "cabecera\n1,2\n", out error) && error == null,
            "Un CSV de referencia con una muestra debe ser válido.");

        Exigir(ReglasPerfilEjercicio.EsMacValida("AA:BB:CC:DD:EE:FF"), "MAC válida rechazada.");
        Exigir(!ReglasPerfilEjercicio.EsMacValida("aa:bb:cc:dd:ee:ff"), "MAC en minúsculas aceptada.");
        Exigir(!ReglasPerfilEjercicio.EsMacValida("AA:BB:CC:DD:EE"), "MAC incompleta aceptada.");
        Exigir(!ReglasPerfilEjercicio.EsMacValida(null), "MAC nula aceptada.");
        foreach (string eje in new[] { "x", "-x", "y", "-y", "z", "-z" })
            Exigir(ReglasPerfilEjercicio.EsEjeValido(eje), "Eje válido rechazado: " + eje);
        Exigir(!ReglasPerfilEjercicio.EsEjeValido("X") && !ReglasPerfilEjercicio.EsEjeValido(""), "Eje inválido aceptado.");

        var catalogo = new List<SlotCatalogoPerfil>();
        var entradas = new List<EntradaSlotPerfil>();
        for (int i = 0; i < 6; i++)
        {
            catalogo.Add(new SlotCatalogoPerfil { Nombre = "Slot " + i, Hueso = i, MapW = "w" + i });
            entradas.Add(new EntradaSlotPerfil
            {
                Slot = "Slot " + i,
                NumeroSensor = i + 1,
                Mac = i % 2 == 0 ? $" aa:bb:cc:dd:ee:0{i} " : null,
                MapX = "x", MapY = "z", MapZ = "-y"
            });
        }

        Func<int, string> macPorNumero = numero =>
            $"11:22:33:44:55:0{numero - 1}";
        Exigir(ReglasPerfilEjercicio.TryResolverSlots("Perfil", entradas, catalogo, macPorNumero,
            out List<SlotResueltoPerfil> resueltos, out error) && error == null,
            "La resolución de seis slots válidos falló: " + error);
        Exigir(resueltos.Count == 6 && resueltos[0].Mac == "AA:BB:CC:DD:EE:00" &&
            resueltos[1].Mac == "11:22:33:44:55:01" && resueltos[5].MapW == "w5" &&
            resueltos[5].Hueso == 5, "Los slots resueltos no conservan orden, MAC o mapW.");

        Exigir(!ReglasPerfilEjercicio.TryResolverSlots("Perfil", entradas.Take(5).ToList(), catalogo,
            macPorNumero, out _, out error) &&
            error == "El perfil «Perfil» debe tener seis slots.", "Mensaje de cantidad de slots inesperado: " + error);

        var desconocido = ClonarEntradas(entradas);
        desconocido[2].Slot = "No existe";
        Exigir(!ReglasPerfilEjercicio.TryResolverSlots("Perfil", desconocido, catalogo,
            macPorNumero, out var parcial, out error) &&
            error == "Slot o hueso desconocido o repetido en «Perfil»: No existe.",
            "Mensaje de slot desconocido inesperado: " + error);
        Exigir(parcial.Select(slot => slot.Nombre).SequenceEqual(new[] { "Slot 0", "Slot 1" }) &&
            parcial.Select(slot => slot.Mac).SequenceEqual(resueltos.Take(2).Select(slot => slot.Mac)),
            "La resolución inválida debe conservar los slots válidos anteriores al error.");

        var repetido = ClonarEntradas(entradas);
        repetido[3].Slot = "Slot 0";
        Exigir(!ReglasPerfilEjercicio.TryResolverSlots("Perfil", repetido, catalogo,
            macPorNumero, out _, out error) &&
            error.StartsWith("Slot o hueso desconocido o repetido en «Perfil»:", StringComparison.Ordinal),
            "Un slot repetido debe rechazarse: " + error);

        var huesoInvalido = new List<SlotCatalogoPerfil>(catalogo);
        huesoInvalido[4] = new SlotCatalogoPerfil { Nombre = "Slot 4", Hueso = 55, MapW = "w4" };
        Exigir(!ReglasPerfilEjercicio.TryResolverSlots("Perfil", entradas, huesoInvalido,
            macPorNumero, out _, out error) &&
            error.StartsWith("Slot o hueso desconocido o repetido en «Perfil»:", StringComparison.Ordinal),
            "Un hueso fuera de rango debe rechazarse: " + error);

        var macInvalida = ClonarEntradas(entradas);
        macInvalida[1].Mac = "no-es-mac";
        Exigir(!ReglasPerfilEjercicio.TryResolverSlots("Perfil", macInvalida, catalogo,
            macPorNumero, out _, out error) &&
            error == "MAC inválida o repetida en «Perfil», slot Slot 1.",
            "Mensaje de MAC inválida inesperado: " + error);

        var macRepetida = ClonarEntradas(entradas);
        macRepetida[1].Mac = macRepetida[0].Mac;
        Exigir(!ReglasPerfilEjercicio.TryResolverSlots("Perfil", macRepetida, catalogo,
            macPorNumero, out _, out error) &&
            error.StartsWith("MAC inválida o repetida en «Perfil»", StringComparison.Ordinal),
            "Una MAC repetida debe rechazarse: " + error);

        var ejeInvalido = ClonarEntradas(entradas);
        ejeInvalido[5].MapZ = "q";
        Exigir(!ReglasPerfilEjercicio.TryResolverSlots("Perfil", ejeInvalido, catalogo,
            macPorNumero, out _, out error) &&
            error == "Mapa de ejes inválido en «Perfil», slot Slot 5.",
            "Mensaje de mapa de ejes inesperado: " + error);
    }

    private static List<EntradaSlotPerfil> ClonarEntradas(List<EntradaSlotPerfil> origen)
    {
        var copia = new List<EntradaSlotPerfil>();
        foreach (var entrada in origen)
        {
            copia.Add(new EntradaSlotPerfil
            {
                Slot = entrada.Slot,
                NumeroSensor = entrada.NumeroSensor,
                Mac = entrada.Mac,
                MapX = entrada.MapX,
                MapY = entrada.MapY,
                MapZ = entrada.MapZ
            });
        }
        return copia;
    }

    private static void Emitir(string carpeta)
    {
        Directory.CreateDirectory(carpeta);

        var todos = Enum.GetValues(typeof(HuesoEsquema)).Cast<HuesoEsquema>().ToList();
        var planCompleto = EsquemaAngulos.Planificar(todos, todos);
        var columnasCompleto = planCompleto.Select(c => c.Nombre).ToList();
        var sensoresCompleto = new List<string> { "Muslo Izquierdo", "Pecho,Alto" };

        var archivos = new List<ArchivoEmitido>();
        EmitirSesion(carpeta, "sesion_completa.csv", columnasCompleto, sensoresCompleto, true, 4, archivos);

        var senalParcial = new HashSet<HuesoEsquema>
        {
            HuesoEsquema.Pelvis, HuesoEsquema.MusloIzquierdo, HuesoEsquema.PiernaIzquierda,
            HuesoEsquema.PieIzquierdo, HuesoEsquema.BrazoDerecho, HuesoEsquema.AntebrazoDerecho,
            HuesoEsquema.ManoDerecha
        };
        var existentesParcial = new HashSet<HuesoEsquema>
        {
            HuesoEsquema.Pelvis, HuesoEsquema.Espalda, HuesoEsquema.MusloIzquierdo,
            HuesoEsquema.PiernaIzquierda, HuesoEsquema.PieIzquierdo, HuesoEsquema.BrazoDerecho,
            HuesoEsquema.AntebrazoDerecho, HuesoEsquema.ManoDerecha
        };
        var columnasParcial = EsquemaAngulos.Planificar(senalParcial, existentesParcial)
            .Select(c => c.Nombre).ToList();
        var sensoresParcial = new List<string> { "Cadera" };
        EmitirSesion(carpeta, "sesion_parcial.csv", columnasParcial, sensoresParcial, false, 3, archivos);
        EmitirSesion(carpeta, "sesion_continuidad.csv", columnasParcial, sensoresParcial, true, 3, archivos, continuidad: true);

        var columnasTelemetria = EsquemaAngulos.Planificar(new[] { HuesoEsquema.Pelvis }, todos)
            .Select(c => c.Nombre).ToList();
        EmitirSesion(carpeta, "sesion_telemetria.csv", columnasTelemetria, sensoresParcial, false, 3, archivos);

        var columnasDerecha = EsquemaAngulos.Planificar(new[] { HuesoEsquema.Pelvis, HuesoEsquema.MusloDerecho }, todos)
            .Select(c => c.Nombre).ToList();
        var sensoresDerecha = new List<string> { "Cadera", "Muslo Derecho" };
        EmitirSesion(carpeta, "sesion_cadera_derecha.csv", columnasDerecha, sensoresDerecha, false, 3, archivos);

        var contrato = new
        {
            version = ContratoSesion.Version,
            versionDiagnostico = ContratoSesion.VersionDiagnostico,
            marcaSinCargaExterna = ContratoSesion.MarcaSinCargaExterna,
            marcaContinuidad = ContratoSesion.MarcaContinuidad,
            columnasSesion = ContratoSesion.ColumnasSesion,
            columnasAngulos = ContratoSesion.ColumnasAngulos,
            camposJsonAnalizador = ContratoSesion.CamposJsonAnalizador,
            sufijosEuler = new[]
            {
                EsquemaSesion.SufijoSensorEulerX,
                EsquemaSesion.SufijoSensorEulerY,
                EsquemaSesion.SufijoSensorEulerZ
            },
            archivos
        };
        var opciones = new JsonSerializerOptions { WriteIndented = true };
        File.WriteAllText(Path.Combine(carpeta, "contrato.json"),
            JsonSerializer.Serialize(contrato, opciones), new UTF8Encoding(false));
    }

    private sealed class ArchivoEmitido
    {
        public string nombre { get; set; }
        public string cabecera { get; set; }
        public bool sinCargaExterna { get; set; }
        public bool continuidad { get; set; }
        public List<string> columnasAngulos { get; set; }
        public List<string> sensores { get; set; }
        public int filas { get; set; }
    }

    private static void EmitirSesion(string carpeta, string nombreArchivo,
        List<string> columnasAngulos, List<string> sensores, bool sinCargaExterna,
        int filas, List<ArchivoEmitido> archivos, bool continuidad = false)
    {
        string cabecera = EsquemaSesion.Cabecera(columnasAngulos, sensores, sinCargaExterna);
        int valores = columnasAngulos.Count + sensores.Count * 3;
        var toma = new TomaCsv(valores, cabecera, sinCargaExterna, continuidad,
            continuidad ? "1234567890abcdef1234567890abcdef" : null);
        for (int r = 0; r < filas; r++)
        {
            float[] fila = toma.AgregarFila(out int columna);
            float instante = 100f + r * 0.016f;
            fila[columna++] = instante;
            fila[columna++] = r * 0.016f;
            if (continuidad && r == 1)
            {
                Array.Fill(fila, float.NaN, columna, valores);
                continue;
            }
            for (int c = 0; c < columnasAngulos.Count; c++)
                fila[columna++] = 10f * (Array.IndexOf(ColumnasAngulosEsperadas, columnasAngulos[c]) + 1) + r * 0.5f;
            for (int s = 0; s < sensores.Count * 3; s++)
                fila[columna++] = -5f + s * 2.5f + r * 0.25f;
        }

        StringWriter salida = new StringWriter(CultureInfo.InvariantCulture);
        toma.Escribir(salida);
        File.WriteAllText(Path.Combine(carpeta, nombreArchivo), salida.ToString(), new UTF8Encoding(false));
        archivos.Add(new ArchivoEmitido
        {
            nombre = nombreArchivo,
            cabecera = toma.Cabecera,
            sinCargaExterna = sinCargaExterna,
            continuidad = continuidad,
            columnasAngulos = columnasAngulos,
            sensores = sensores,
            filas = filas
        });
    }

    private static void Exigir(bool condicion, string mensaje)
    {
        if (!condicion) throw new InvalidOperationException(mensaje);
    }
}
