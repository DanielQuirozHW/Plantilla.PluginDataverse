using System.Linq;
using Microsoft.Xrm.Sdk;
using Microsoft.Xrm.Sdk.Query;

namespace Plantilla.PluginDataverse.Infraestructura
{
    /// <summary>
    /// Lee variables de entorno de Dataverse (valor actual; si no hay, el valor por defecto).
    /// Así un mismo plugin sirve para dev, test y prod sin recompilar.
    /// <para>
    /// No usar para secretos: el plugin no puede leer variables de tipo "Secreto" (Key Vault), y las de texto
    /// las puede ver cualquiera con permiso de lectura sobre la tabla. Los secretos viven del lado de Azure.
    /// </para>
    /// </summary>
    public static class VariablesEntorno
    {
        /// <returns>El valor, o <c>null</c> si la variable no existe o está vacía.</returns>
        public static string ObtenerValor(IOrganizationService servicio, string nombreEsquema)
        {
            var consulta = new QueryExpression("environmentvariabledefinition")
            {
                ColumnSet = new ColumnSet("defaultvalue"),
                TopCount = 1
            };
            consulta.Criteria.AddCondition("schemaname", ConditionOperator.Equal, nombreEsquema);

            var valores = consulta.AddLink("environmentvariablevalue", "environmentvariabledefinitionid",
                "environmentvariabledefinitionid", JoinOperator.LeftOuter);
            valores.EntityAlias = "v";
            valores.Columns = new ColumnSet("value");

            var definicion = servicio.RetrieveMultiple(consulta).Entities.FirstOrDefault();
            if (definicion == null)
            {
                return null;
            }

            var actual = definicion.GetAttributeValue<AliasedValue>("v.value")?.Value as string;
            var resultado = !string.IsNullOrWhiteSpace(actual) ? actual : definicion.GetAttributeValue<string>("defaultvalue");
            return string.IsNullOrWhiteSpace(resultado) ? null : resultado.Trim();
        }

        /// <summary>Igual que <see cref="ObtenerValor"/>, pero falla con un mensaje claro si no está configurada.</summary>
        public static string ObtenerValorObligatorio(IOrganizationService servicio, string nombreEsquema)
        {
            var valor = ObtenerValor(servicio, nombreEsquema);
            if (valor == null)
            {
                throw new InvalidPluginExecutionException(
                    $"Falta configurar la variable de entorno '{nombreEsquema}' en este ambiente.");
            }

            return valor;
        }
    }
}
