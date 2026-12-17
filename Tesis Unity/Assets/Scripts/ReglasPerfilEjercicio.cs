using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text.RegularExpressions;

/// <summary>
/// Entrada serializada de un slot de perfil, sin depender de Unity.
/// </summary>
public sealed class EntradaSlotPerfil
{
    public string Slot;
    public int NumeroSensor;
    public string Mac;
    public string MapX = "x";
    public string MapY = "z";
    public string MapZ = "-y";
}

/// <summary>
/// Slot del catálogo de sensores que puede resolver un perfil.
/// </summary>
public sealed class SlotCatalogoPerfil
{
    public string Nombre;
    public int Hueso;
    public string MapW = "w";
}

/// <summary>
/// Slot resuelto listo para aplicar a una configuración de sensores.
/// </summary>
public sealed class SlotResueltoPerfil
{
    public string Nombre;
    public int Hueso;
    public string Mac;
    public string MapX;
    public string MapY;
    public string MapZ;
    public string MapW;
}

public enum FaseGuiaAngular
{
    SinSeleccion = 0,
    Inicio = 1,
    Ida = 2,
    Vuelta = 3
}

[Serializable]
public sealed class RangoGuiaAngular
{
    public ColumnaAngular articulacion;
    public FaseGuiaAngular fase;
    public float minimo;
    public float maximo;

    public string FormatearIntervalo() => $"{FormatearLimite(minimo)}°–{FormatearLimite(maximo)}°";

    private static string FormatearLimite(float limite) =>
        ReglasPerfilEjercicio.RedondearLimiteGuia(limite).ToString("0.###", CultureInfo.InvariantCulture);
}

/// <summary>
/// Validación y resolución puras de los perfiles de ejercicio.
/// </summary>
public static class ReglasPerfilEjercicio
{
    public const int HuesoMinimo = 0;
    public const int HuesoMaximoExclusivo = 55; // HumanBodyBones.LastBone.

    private static readonly Regex FormatoMac = new Regex(@"^[0-9A-F]{2}(:[0-9A-F]{2}){5}$");

    public static bool TryValidarGuiaAngular(string nombre, IReadOnlyList<RangoGuiaAngular> rangos, out string error)
    {
        error = null;
        if (rangos == null || rangos.Count == 0) return true;

        var claves = new HashSet<(ColumnaAngular, FaseGuiaAngular)>();
        for (int i = 0; i < rangos.Count; i++)
        {
            var rango = rangos[i];
            string ubicacion = $"Perfil «{nombre}», Guía angular, fila {i + 1}: ";
            if (rango == null || rango.articulacion == ColumnaAngular.CaderaPromedio ||
                !Enum.IsDefined(typeof(ColumnaAngular), rango.articulacion))
                error = ubicacion + "elige una articulación con lado explícito; CaderaPromedio no se dibuja.";
            else if (rango.fase != FaseGuiaAngular.Inicio && rango.fase != FaseGuiaAngular.Ida &&
                rango.fase != FaseGuiaAngular.Vuelta)
                error = ubicacion + "elige Inicio, Ida o Vuelta.";
            else if (!(rango.minimo >= 0f && rango.minimo <= 180f &&
                       rango.maximo >= 0f && rango.maximo <= 180f))
                error = ubicacion + "introduce límites finitos entre 0° y 180°.";
            else if (!EsLimiteRepresentable(rango.minimo) || !EsLimiteRepresentable(rango.maximo))
                error = ubicacion + "usa como máximo tres decimales en cada límite (milésimas de grado).";
            else if (rango.minimo > rango.maximo)
                error = ubicacion + "el mínimo debe ser menor o igual al máximo.";
            else if (!claves.Add((rango.articulacion, rango.fase)))
                error = ubicacion + $"elimina o corrige el duplicado de {rango.articulacion} en {rango.fase}.";
            if (error != null) return false;
        }
        return true;
    }

    internal static double RedondearLimiteGuia(float limite) => Math.Round((double)limite, 3);

    // Se compara con el float que representa la milésima, no contra un decimal exacto.
    private static bool EsLimiteRepresentable(float limite) => (float)RedondearLimiteGuia(limite) == limite;

    public static bool TryValidarReferencia(string nombre, string contenido, out string error)
    {
        if (string.IsNullOrWhiteSpace(contenido))
        {
            error = $"Falta asignar un CSV de referencia con datos al perfil «{nombre}».";
            return false;
        }

        using (var lector = new StringReader(contenido))
        {
            lector.ReadLine();
            string linea;
            while ((linea = lector.ReadLine()) != null)
            {
                if (string.IsNullOrWhiteSpace(linea)) continue;
                error = null;
                return true;
            }
        }

        error = $"El CSV de referencia del perfil «{nombre}» solo tiene cabecera. Añade al menos una muestra.";
        return false;
    }

    public static bool EsMacValida(string mac) => mac != null && FormatoMac.IsMatch(mac);

    public static bool EsEjeValido(string eje) =>
        eje == "x" || eje == "-x" || eje == "y" || eje == "-y" || eje == "z" || eje == "-z";

    public static bool TryResolverSlots(
        string nombre,
        IReadOnlyList<EntradaSlotPerfil> slots,
        IReadOnlyList<SlotCatalogoPerfil> catalogo,
        Func<int, string> macPorNumero,
        out List<SlotResueltoPerfil> resultado,
        out string error)
    {
        resultado = new List<SlotResueltoPerfil>();
        error = $"El perfil «{nombre}» debe tener seis slots.";
        if (catalogo == null || slots == null || slots.Count != 6) return false;

        var nombres = new HashSet<string>();
        var huesos = new HashSet<int>();
        var macs = new HashSet<string>();
        foreach (var entrada in slots)
        {
            string buscado = entrada?.Slot;
            SlotCatalogoPerfil original = null;
            foreach (var candidato in catalogo)
            {
                if (candidato != null && candidato.Nombre == buscado)
                {
                    original = candidato;
                    break;
                }
            }

            if (original == null || string.IsNullOrWhiteSpace(original.Nombre) ||
                !nombres.Add(original.Nombre) || !huesos.Add(original.Hueso) ||
                original.Hueso < HuesoMinimo || original.Hueso >= HuesoMaximoExclusivo)
            {
                error = $"Slot o hueso desconocido o repetido en «{nombre}»: {entrada?.Slot}.";
                return false;
            }

            string mac = (string.IsNullOrWhiteSpace(entrada.Mac) ?
                macPorNumero?.Invoke(entrada.NumeroSensor) : entrada.Mac)?.Trim().ToUpperInvariant();
            if (!EsMacValida(mac) || !macs.Add(mac))
            {
                error = $"MAC inválida o repetida en «{nombre}», slot {original.Nombre}.";
                return false;
            }

            if (!EsEjeValido(entrada.MapX) || !EsEjeValido(entrada.MapY) || !EsEjeValido(entrada.MapZ))
            {
                error = $"Mapa de ejes inválido en «{nombre}», slot {original.Nombre}.";
                return false;
            }

            resultado.Add(new SlotResueltoPerfil
            {
                Nombre = original.Nombre,
                Hueso = original.Hueso,
                Mac = mac,
                MapX = entrada.MapX,
                MapY = entrada.MapY,
                MapZ = entrada.MapZ,
                MapW = original.MapW
            });
        }

        error = null;
        return true;
    }
}
