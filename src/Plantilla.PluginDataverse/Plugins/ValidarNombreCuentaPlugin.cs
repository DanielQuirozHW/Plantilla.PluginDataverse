using Microsoft.Xrm.Sdk;
using Plantilla.PluginDataverse.Infraestructura;

namespace Plantilla.PluginDataverse.Plugins
{
    /// <summary>
    /// EJEMPLO de plugin SINCRÓNICO de validación (reemplaza a los workflows de validación en tiempo real).
    /// <para>Registro sugerido:</para>
    /// <list type="bullet">
    ///   <item>Mensajes: <c>Create</c> y <c>Update</c> de <c>account</c>, atributos de filtro: <c>name</c>.</item>
    ///   <item>Etapa: <b>PreValidation</b> (10), modo sincrónico.</item>
    ///   <item>En Update, preimagen con alias <c>PreImagen</c> y el atributo <c>name</c>.</item>
    /// </list>
    /// Si la validación falla, se cancela la operación y el usuario ve el mensaje.
    /// </summary>
    public sealed class ValidarNombreCuentaPlugin : PluginBase
    {
        internal const int LargoMinimo = 3;

        public ValidarNombreCuentaPlugin()
            : base(typeof(ValidarNombreCuentaPlugin))
        {
        }

        protected override void Ejecutar(ILocalPluginContext contexto)
        {
            var ejecucion = contexto.PluginExecutionContext;
            var target = ejecucion.ObtenerTarget();
            if (target == null || target.LogicalName != "account")
            {
                return;
            }

            // En un Update, si "name" no viene en el Target es porque no cambió: no hay nada que validar.
            if (ejecucion.MessageName == "Update" && !target.Contains("name"))
            {
                return;
            }

            var nombre = target.ObtenerValorActual<string>(ejecucion.ObtenerPreImagen("PreImagen"), "name");
            if (string.IsNullOrWhiteSpace(nombre) || nombre.Trim().Length < LargoMinimo)
            {
                throw new InvalidPluginExecutionException(
                    $"El nombre de la cuenta debe tener al menos {LargoMinimo} caracteres.");
            }
        }
    }
}
