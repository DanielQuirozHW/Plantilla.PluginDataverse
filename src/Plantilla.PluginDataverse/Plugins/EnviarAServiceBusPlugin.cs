using System;
using Microsoft.Xrm.Sdk;
using Plantilla.PluginDataverse.Infraestructura;

namespace Plantilla.PluginDataverse.Plugins
{
    /// <summary>
    /// Manda el contexto a una cola de Service Bus para que lo procese una Azure Function
    /// (Plantilla.AzureFunctions). Reemplaza al workflow "SendContextToAzureEnv" + WebJob continuo,
    /// y es la salida para cualquier cosa que tarde más de 2 minutos.
    /// <para>Registro:</para>
    /// <list type="bullet">
    ///   <item>Etapa <b>PostOperation</b> (40), modo <b>asincrónico</b>.</item>
    ///   <item>Configuración NO segura del paso: el nombre del proceso en la Function (por ejemplo <c>Ejemplo</c>).
    ///   Así una sola clase sirve para muchos pasos.</item>
    ///   <item>Variables de entorno de la solución:
    ///     <c>hw_ServiceEndpointId</c> (Id del Service Endpoint, registrado con formato de mensaje JSON) y
    ///     <c>hw_ClienteCredencial</c> (clave del cliente en la tabla de credenciales; opcional si la Function
    ///     tiene <c>Credenciales__ClientePorDefecto</c>).</item>
    /// </list>
    /// <para>
    /// El mensaje NO lleva ninguna credencial: la Function busca la del cliente en la base centralizada.
    /// </para>
    /// </summary>
    public sealed class EnviarAServiceBusPlugin : PluginBase
    {
        // Contrato con Plantilla.AzureFunctions (LectorMensajeDataverse). No cambiar sin cambiar los dos lados.
        internal const string VariableProceso = "humanware.proceso";
        internal const string VariableCliente = "humanware.cliente";

        internal const string VariableEntornoEndpoint = "hw_ServiceEndpointId";
        internal const string VariableEntornoCliente = "hw_ClienteCredencial";

        private readonly string _proceso;

        /// <param name="configuracionNoSegura">Nombre del proceso (configuración no segura del paso).</param>
        /// <param name="configuracionSegura">No se usa.</param>
        public EnviarAServiceBusPlugin(string configuracionNoSegura, string configuracionSegura)
            : base(typeof(EnviarAServiceBusPlugin))
        {
            if (string.IsNullOrWhiteSpace(configuracionNoSegura))
            {
                throw new InvalidPluginExecutionException(
                    "Falta el nombre del proceso en la configuración no segura del paso del plugin.");
            }

            _proceso = configuracionNoSegura.Trim();
        }

        protected override void Ejecutar(ILocalPluginContext contexto)
        {
            var ejecucion = contexto.PluginExecutionContext;
            var servicio = contexto.SystemUserService;

            var textoEndpoint = VariablesEntorno.ObtenerValorObligatorio(servicio, VariableEntornoEndpoint);
            Guid endpointId;
            if (!Guid.TryParse(textoEndpoint, out endpointId))
            {
                throw new InvalidPluginExecutionException(
                    $"La variable de entorno '{VariableEntornoEndpoint}' no tiene un Id (GUID) válido.");
            }

            ejecucion.SharedVariables[VariableProceso] = _proceso;

            var cliente = VariablesEntorno.ObtenerValor(servicio, VariableEntornoCliente);
            if (cliente != null)
            {
                ejecucion.SharedVariables[VariableCliente] = cliente;
            }

            var respuesta = contexto.NotificationService.Execute(new EntityReference("serviceendpoint", endpointId), ejecucion);
            contexto.Trace($"Enviado a Service Bus: proceso '{_proceso}', cliente '{cliente ?? "(por defecto)"}'. Respuesta: {respuesta}");
        }
    }
}
