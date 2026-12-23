using System;
using System.Diagnostics;
using System.ServiceModel;
using Microsoft.Xrm.Sdk;

namespace Plantilla.PluginDataverse.Infraestructura
{
    /// <summary>
    /// Base de todos los plugins: arma el contexto, deja traza de entrada/salida/duración y
    /// convierte cualquier error en <see cref="InvalidPluginExecutionException"/>.
    /// <para>Reglas del sandbox de Dataverse que conviene tener presentes:</para>
    /// <list type="bullet">
    ///   <item>Máximo <b>2 minutos</b> por ejecución. Lo largo va a una Azure Function (ver <c>EnviarAServiceBusPlugin</c>).</item>
    ///   <item><b>Sin estado</b>: Dataverse reutiliza la misma instancia en paralelo. Nada de campos que cambien
    ///   ni variables estáticas con datos; solo lo que llega por el constructor (configuración del paso).</item>
    ///   <item>Sin acceso a disco ni a IPs; HTTP solo a nombres de dominio.</item>
    /// </list>
    /// </summary>
    public abstract class PluginBase : IPlugin
    {
        protected PluginBase(Type tipoPlugin)
        {
            NombrePlugin = tipoPlugin?.FullName ?? GetType().FullName;
        }

        protected string NombrePlugin { get; }

        public void Execute(IServiceProvider serviceProvider)
        {
            var contexto = new LocalPluginContext(serviceProvider);
            var ejecucion = contexto.PluginExecutionContext;
            var reloj = Stopwatch.StartNew();

            contexto.Trace($"Inicio {NombrePlugin}: {ejecucion.MessageName} de {ejecucion.PrimaryEntityName}, " +
                           $"etapa {ejecucion.Stage}, profundidad {ejecucion.Depth}, correlación {ejecucion.CorrelationId}");

            try
            {
                Ejecutar(contexto);
            }
            catch (InvalidPluginExecutionException)
            {
                // Error esperado (por ejemplo una validación): se muestra tal cual al usuario.
                throw;
            }
            catch (FaultException<OrganizationServiceFault> ex)
            {
                contexto.Logger?.LogError(ex, "Error de Dataverse en {0}", NombrePlugin);
                contexto.Trace($"Error de Dataverse: {ex.Detail?.Message ?? ex.Message}");
                throw new InvalidPluginExecutionException($"Error de Dataverse en {NombrePlugin}: {ex.Detail?.Message ?? ex.Message}", ex);
            }
            catch (Exception ex)
            {
                contexto.Logger?.LogError(ex, "Error inesperado en {0}", NombrePlugin);
                contexto.Trace($"Error inesperado: {ex}");
                throw new InvalidPluginExecutionException($"Error inesperado en {NombrePlugin}. Ver el registro de seguimiento de plugins.", ex);
            }
            finally
            {
                contexto.Trace($"Fin {NombrePlugin} en {reloj.ElapsedMilliseconds} ms");
            }
        }

        /// <summary>La lógica del plugin.</summary>
        protected abstract void Ejecutar(ILocalPluginContext contexto);
    }
}
