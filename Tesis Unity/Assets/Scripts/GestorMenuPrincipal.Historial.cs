using System.Collections;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using static CompositorMoCap;

public partial class GestorMenuPrincipal
{
    private RectTransform areaHistorial;
    private RectTransform AreaActiva => areaHistorial != null ? areaHistorial : contenedorSelectorPerfil;

    private void AbrirHistorial()
    {
        var inicio = ordenTab;
        var acceso = contenedorSelectorPerfil.Find("Historial").GetComponent<Button>();
        var (area, volver, estado) = ComponerHistorial(contenedorSelectorPerfil, fuenteTitulos, fuenteTexto, () =>
        {
            areaHistorial.gameObject.SetActive(false);
            Destroy(areaHistorial.gameObject);
            areaHistorial = null;
            ordenTab = inicio;
            contenedorSelectorPerfil.gameObject.SetActive(true);
            acceso.Select();
        });
        areaHistorial = area;
        contenedorSelectorPerfil.gameObject.SetActive(false);
        ordenTab = new Selectable[] { volver };
        volver.Select();
        StartCoroutine(CargarHistorial(area, volver, estado));
    }

    private IEnumerator CargarHistorial(RectTransform zona, Button volver, TMP_Text estado)
    {
        estado.text = "Leyendo sesiones locales…";
        string registros = RutasMoCap.Registros;
        bool aviso = false;
        var tarea = HistorialSesiones.Leer(registros, _ => aviso = true);
        while (!tarea.IsCompleted) yield return null;
        if (zona == null || zona != areaHistorial) yield break;
        if (tarea.IsFaulted || tarea.Result.Count == 0)
        {
            estado.text = aviso || tarea.IsFaulted ? "No se pudo leer el historial." : "Todavía no hay sesiones guardadas.";
            yield break;
        }
        estado.text = aviso ? "No se pudo leer o guardar todo el historial." :
            "DTW: última referencia. Ciclos y ROM: según perfil.";
        var grupos = tarea.Result.GroupBy(f => f.Perfil).Select(g => g.ToList()).ToList();
        var (filtro, medida, reciente, previa, nuevas, antiguas, pagina) = ComponerSesionesHistorial(
            zona, fuenteTexto, grupos.Select(g => g[0].Perfil == "" ? "Sin perfil" : g[0].Nombre).ToList());
        int indice = 0;
        string[] claves = null;
        ordenTab = new Selectable[] { filtro, medida, nuevas, antiguas, volver };
        nuevas.onClick.AddListener(() => { indice--; Mostrar(); });
        antiguas.onClick.AddListener(() => { indice++; Mostrar(); });
        filtro.onValueChanged.AddListener(_ => Filtrar());
        medida.onValueChanged.AddListener(_ => Mostrar());
        Filtrar();
        filtro.Select();

        void Filtrar()
        {
            indice = 0;
            claves = grupos[filtro.value].SelectMany(f => f.Medias ?? System.Array.Empty<MediaMovimiento>())
                .Select(m => m.Clave).Distinct().ToArray();
            medida.ClearOptions();
            medida.AddOptions(claves.Length == 0 ? new List<string> { "ROM no disponible" } :
                claves.Select(c => c.EndsWith("(deg)") ? "ROM medio · " + c.Replace("(deg)", "").Replace("_", " ")
                    : "Diferencia bilateral media · " + c).ToList());
            medida.SetValueWithoutNotify(0);
            Mostrar();
        }

        void Mostrar()
        {
            var sesiones = grupos[filtro.value];
            int total = sesiones.Count;
            indice = Mathf.Clamp(indice, 0, Mathf.Max(0, total - 2));
            string clave = claves.Length == 0 ? null : claves[medida.value];
            reciente.text = Resumen(sesiones[indice], clave);
            previa.text = total > 1 ? Resumen(sesiones[indice + 1], clave) : "Sin otra sesión de este perfil.";
            pagina.text = total == 1 ? "1 sesión" : $"{indice + 1}–{indice + 2} de {total}";
            nuevas.interactable = indice > 0;
            antiguas.interactable = indice + 2 < total;
            var activos = ordenTab.Where(c => c.interactable).ToArray();
            for (int i = 0; i < activos.Length; i++)
            {
                var antes = activos[(i + activos.Length - 1) % activos.Length];
                var despues = activos[(i + 1) % activos.Length];
                Navegacion(activos[i], antes, despues, antes, despues);
            }
            if (UnityEngine.EventSystems.EventSystem.current?.currentSelectedGameObject == null)
                (nuevas.interactable ? nuevas : antiguas.interactable ? antiguas : volver).Select();
        }
    }

    private static string Resumen(FichaSesion sesion, string clave)
    {
        var media = sesion.Medias?.FirstOrDefault(m => m.Clave == clave);
        string fecha = sesion.Fecha == "" ? sesion.Csv : sesion.Fecha;
        string carga = sesion.SinCargaExterna ? "Sin carga externa" : "Carga sin indicar";
        string duracion = sesion.Duracion.HasValue ? $"{sesion.Duracion:0.###} s" : "—";
        string similitud = sesion.Similitud.HasValue ? $"{sesion.Similitud:0.##} %" : "—";
        string cobertura = sesion.Total.HasValue ? $"{sesion.Comparadas}/{sesion.Total}" : "—";
        string grados = media == null ? "—" : $"{media.Grados:0.##}° ({media.Ciclos} ciclos)";
        return $"{fecha} · {carga} · {duracion}\nSimilitud {similitud} · Cobertura {cobertura} · Repeticiones {sesion.Repeticiones?.ToString() ?? "—"}" +
            $"\nMedia {grados}" + (sesion.Aviso == null ? "" : $" · {sesion.Aviso}");
    }
}
