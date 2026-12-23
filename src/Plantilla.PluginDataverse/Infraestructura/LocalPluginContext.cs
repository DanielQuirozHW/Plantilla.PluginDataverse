using System;
using Microsoft.Xrm.Sdk;
using Microsoft.Xrm.Sdk.PluginTelemetry;

namespace Plantilla.PluginDataverse.Infraestructura
{
    /// <summary>Todo lo que un plugin necesita de Dataverse, ya resuelto.</summary>
    public interface ILocalPluginContext
    {
        IServiceProvider ServiceProvider { get; }

        /// <summary>Contexto de ejecución: mensaje, entidad, etapa, imágenes, variables compartidas, etc.</summary>
        IPluginExecutionContext PluginExecutionContext { get; }

        /// <summary>Servicio con los permisos del usuario que disparó el evento.</summary>
        IOrganizationService InitiatingUserService { get; }

        /// <summary>Servicio con los permisos del usuario del paso (por defecto, SYSTEM). Usar con cuidado.</summary>
        IOrganizationService SystemUserService { get; }

        /// <summary>Envía el contexto a un Service Endpoint (Service Bus, webhook, Event Hub).</summary>
        IServiceEndpointNotificationService NotificationService { get; }

        /// <summary>Log que va a Application Insights si el ambiente lo tiene configurado (puede ser null).</summary>
        ILogger Logger { get; }

        /// <summary>Escribe en el "Plug-in Trace Log" de Dataverse.</summary>
        void Trace(string mensaje);
    }

    internal sealed class LocalPluginContext : ILocalPluginContext
    {
        private readonly ITracingService _tracing;
        private readonly IOrganizationServiceFactory _factory;
        private IOrganizationService _initiatingUserService;
        private IOrganizationService _systemUserService;
        private IServiceEndpointNotificationService _notificationService;

        public LocalPluginContext(IServiceProvider serviceProvider)
        {
            ServiceProvider = serviceProvider ?? throw new InvalidPluginExecutionException(nameof(serviceProvider));
            PluginExecutionContext = Obtener<IPluginExecutionContext>(serviceProvider);
            _tracing = Obtener<ITracingService>(serviceProvider);
            _factory = Obtener<IOrganizationServiceFactory>(serviceProvider);
            Logger = serviceProvider.GetService(typeof(ILogger)) as ILogger;
        }

        public IServiceProvider ServiceProvider { get; }

        public IPluginExecutionContext PluginExecutionContext { get; }

        public ILogger Logger { get; }

        // Se crean recién cuando se usan: un plugin de validación que no consulta nada no paga ese costo.
        public IOrganizationService InitiatingUserService =>
            _initiatingUserService ?? (_initiatingUserService = _factory.CreateOrganizationService(PluginExecutionContext.InitiatingUserId));

        public IOrganizationService SystemUserService =>
            _systemUserService ?? (_systemUserService = _factory.CreateOrganizationService(null));

        public IServiceEndpointNotificationService NotificationService =>
            _notificationService ?? (_notificationService = Obtener<IServiceEndpointNotificationService>(ServiceProvider));

        public void Trace(string mensaje)
        {
            if (string.IsNullOrWhiteSpace(mensaje))
            {
                return;
            }

            _tracing.Trace("{0}", mensaje);
        }

        private static T Obtener<T>(IServiceProvider serviceProvider) where T : class
        {
            var servicio = serviceProvider.GetService(typeof(T)) as T;
            if (servicio == null)
            {
                throw new InvalidPluginExecutionException($"Dataverse no proveyó el servicio {typeof(T).Name}.");
            }

            return servicio;
        }
    }
}
