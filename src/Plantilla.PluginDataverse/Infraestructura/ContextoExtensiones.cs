using Microsoft.Xrm.Sdk;

namespace Plantilla.PluginDataverse.Infraestructura
{
    /// <summary>Atajos para leer el contexto de ejecución.</summary>
    public static class ContextoExtensiones
    {
        /// <summary>El registro que se está creando o modificando (solo trae los campos que cambian en un Update).</summary>
        public static Entity ObtenerTarget(this IPluginExecutionContext contexto)
        {
            object valor;
            return contexto.InputParameters.TryGetValue("Target", out valor) ? valor as Entity : null;
        }

        /// <summary>Imagen previa registrada en el paso con ese alias (estado ANTES del cambio).</summary>
        public static Entity ObtenerPreImagen(this IPluginExecutionContext contexto, string alias)
        {
            Entity imagen;
            return contexto.PreEntityImages.TryGetValue(alias, out imagen) ? imagen : null;
        }

        /// <summary>Imagen posterior registrada en el paso con ese alias (estado DESPUÉS del cambio).</summary>
        public static Entity ObtenerPostImagen(this IPluginExecutionContext contexto, string alias)
        {
            Entity imagen;
            return contexto.PostEntityImages.TryGetValue(alias, out imagen) ? imagen : null;
        }

        /// <summary>
        /// Valor de un atributo mirando primero el Target y, si no viene (no cambió), la preimagen.
        /// </summary>
        public static T ObtenerValorActual<T>(this Entity target, Entity preImagen, string atributo)
        {
            if (target != null && target.Contains(atributo))
            {
                return target.GetAttributeValue<T>(atributo);
            }

            return preImagen != null ? preImagen.GetAttributeValue<T>(atributo) : default(T);
        }
    }
}
