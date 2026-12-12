using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text.RegularExpressions;
using UnityEngine;

internal static class DecodificadorTelemetria
{
    private const string EspacioJson = @"[ \t\r\n]*";
    private const string CadenaJson = @"""(?:[^""\\\x00-\x1F]|\\(?:[""\\/bfnrt]|u[0-9A-Fa-f]{4}))*""";
    private const string NumeroJson = @"-?(?:0|[1-9][0-9]*)(?:\.[0-9]+)?(?:[eE][+-]?[0-9]+)?";
    private static readonly Regex CampoJson = new Regex(
        $@"\G{EspacioJson}(?<clave>{CadenaJson}){EspacioJson}:{EspacioJson}(?<valor>{CadenaJson}|{NumeroJson}){EspacioJson}");

    // Una línea ya delimitada por el lector. El timestamp, cuando existe, está en ms.
    internal static IMUData Decodificar(string linea, out uint? timestamp)
    {
        timestamp = null;
        string trama = linea.Trim(' ', '\t', '\r');
        if (trama.Length == 0 || trama.IndexOf('\0') >= 0) return null;

        // El receptor histórico imprimía [OK] junto al comienzo de una trama.
        if (trama.StartsWith("[OK]{", StringComparison.Ordinal))
            trama = trama.Substring(4);

        bool entreLlaves = trama[0] == '{' && trama[trama.Length - 1] == '}';
        if (entreLlaves && trama.Contains("\"")) return DecodificarJson(trama);
        if (entreLlaves) trama = trama.Substring(1, trama.Length - 2);
        return DecodificarCsv(trama, out timestamp);
    }

    internal static bool EsMacFormatoValido(string mac)
    {
        if (string.IsNullOrEmpty(mac)) return false;
        string clean = mac.Trim();
        if (clean.Length != 17) return false;
        if (clean[2] != ':' || clean[5] != ':' || clean[8] != ':' || clean[11] != ':' || clean[14] != ':')
            return false;
        for (int i = 0; i < clean.Length; i++)
            if (i % 3 != 2 && !Uri.IsHexDigit(clean[i])) return false;
        return true;
    }

    private static IMUData DecodificarJson(string trama)
    {
        if (!ValidarCamposJson(trama, out var campos)) return null;
        var datos = JsonUtility.FromJson<IMUData>(trama);
        if (datos == null || !EsMacFormatoValido(datos.mac) || !TieneLecturaFinita(datos)) return null;
        datos.mac = datos.mac.Trim().ToUpperInvariant();

        // Un cuaternión ya procesado tiene prioridad sobre los campos crudos.
        if (TieneCuaternion(datos)) return datos;
        if (!campos.Contains("ax") || !campos.Contains("ay") || !campos.Contains("az") ||
            !campos.Contains("gx") || !campos.Contains("gy") || !campos.Contains("gz")) return null;
        int camposMag = (campos.Contains("mx") ? 1 : 0) + (campos.Contains("my") ? 1 : 0) +
            (campos.Contains("mz") ? 1 : 0);
        if (camposMag != 0 && camposMag != 3) return null;
        datos.muestraCruda = true;
        return datos;
    }

    private static bool ValidarCamposJson(string trama, out HashSet<string> campos)
    {
        campos = new HashSet<string>(StringComparer.Ordinal);
        int posicion = 1;
        // JsonUtility acepta campos desconocidos, repetidos y sintaxis permisiva. Valida primero
        // cada miembro del objeto plano de telemetría según la gramática de JSON.
        while (posicion < trama.Length - 1)
        {
            Match campo = CampoJson.Match(trama, posicion);
            if (!campo.Success) return false;
            string claveCitada = campo.Groups["clave"].Value;
            string clave = Regex.Unescape(claveCitada.Substring(1, claveCitada.Length - 2));
            string valor = campo.Groups["valor"].Value;
            if (!campos.Add(clave)) return false;
            switch (clave)
            {
                case "mac":
                case "id":
                    if (valor[0] != '"') return false;
                    break;
                case "c":
                    if (!int.TryParse(valor, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out _))
                        return false;
                    break;
                case "qw": case "qx": case "qy": case "qz":
                case "ax": case "ay": case "az": case "gx": case "gy": case "gz":
                case "mx": case "my": case "mz": case "temp":
                    if (!float.TryParse(valor, NumberStyles.Float, CultureInfo.InvariantCulture, out float numero) ||
                        !float.IsFinite(numero)) return false;
                    break;
                default: return false;
            }

            posicion += campo.Length;
            if (posicion == trama.Length - 1) return campos.Contains("mac");
            if (trama[posicion++] != ',') return false;
        }
        return false;
    }

    private static IMUData DecodificarCsv(string trama, out uint? timestamp)
    {
        timestamp = null;
        string[] campos = trama.Split(',');
        if (campos.Length != 5 && campos.Length != 7 && campos.Length != 10 &&
            campos.Length != 11 && campos.Length != 12) return null;
        if (!EsMacFormatoValido(campos[0])) return null;
        var datos = new IMUData { mac = campos[0].Trim().ToUpperInvariant() };

        if (campos.Length == 5)
        {
            datos.qw = LeerFloat(campos[1]);
            datos.qx = LeerFloat(campos[2]);
            datos.qy = LeerFloat(campos[3]);
            datos.qz = LeerFloat(campos[4]);
            return TieneCuaternion(datos) && TieneLecturaFinita(datos) ? datos : null;
        }

        // En 11 campos, un entero sin signo distingue el timestamp de la aceleración decimal.
        uint milisegundos = 0;
        bool tieneTimestamp = campos.Length >= 11 && uint.TryParse(campos[1].Trim(), NumberStyles.None,
            CultureInfo.InvariantCulture, out milisegundos);
        if (campos.Length == 12 && !tieneTimestamp) return null;
        int offset = tieneTimestamp ? 1 : 0;
        datos.ax = LeerFloat(campos[1 + offset]);
        datos.ay = LeerFloat(campos[2 + offset]);
        datos.az = LeerFloat(campos[3 + offset]);

        // Solo el formato original del MPU9250 (10 campos) trae el giro en rad/s.
        float escalaGiro = campos.Length == 10 ? Mathf.Rad2Deg : 1f;
        datos.gx = LeerFloat(campos[4 + offset]) * escalaGiro;
        datos.gy = LeerFloat(campos[5 + offset]) * escalaGiro;
        datos.gz = LeerFloat(campos[6 + offset]) * escalaGiro;

        if (campos.Length >= 10 + offset)
        {
            datos.mx = LeerFloat(campos[7 + offset]);
            datos.my = LeerFloat(campos[8 + offset]);
            datos.mz = LeerFloat(campos[9 + offset]);
        }
        if (campos.Length >= 11 + offset) datos.temp = LeerFloat(campos[10 + offset]);
        if (!TieneLecturaFinita(datos)) return null;

        if (tieneTimestamp) timestamp = milisegundos;
        datos.muestraCruda = true;
        return datos;
    }

    private static float LeerFloat(string campo) => float.Parse(campo.Trim(), CultureInfo.InvariantCulture);

    private static bool TieneCuaternion(IMUData datos) =>
        datos.qw != 0f || datos.qx != 0f || datos.qy != 0f || datos.qz != 0f;

    private static bool TieneLecturaFinita(IMUData datos) =>
        float.IsFinite(datos.ax) && float.IsFinite(datos.ay) && float.IsFinite(datos.az) &&
        float.IsFinite(datos.gx) && float.IsFinite(datos.gy) && float.IsFinite(datos.gz) &&
        float.IsFinite(datos.mx) && float.IsFinite(datos.my) && float.IsFinite(datos.mz) &&
        float.IsFinite(datos.temp) && float.IsFinite(datos.qw) && float.IsFinite(datos.qx) &&
        float.IsFinite(datos.qy) && float.IsFinite(datos.qz);
}
