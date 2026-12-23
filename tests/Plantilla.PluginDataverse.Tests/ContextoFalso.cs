using System;
using Microsoft.Xrm.Sdk;
using NSubstitute;

namespace Plantilla.PluginDataverse.Tests
{
    /// <summary>Arma un IServiceProvider como el que entrega Dataverse, con sustitutos para probar plugins sin ambiente.</summary>
    internal sealed class ContextoFalso
    {
        public ContextoFalso(string mensaje, Entity target)
        {
            Ejecucion = Substitute.For<IPluginExecutionContext>();
            Ejecucion.MessageName.Returns(mensaje);
            Ejecucion.PrimaryEntityName.Returns(target?.LogicalName);
            Ejecucion.InputParameters.Returns(new ParameterCollection { { "Target", target } });
            Ejecucion.SharedVariables.Returns(new ParameterCollection());
            Ejecucion.PreEntityImages.Returns(new EntityImageCollection());
            Ejecucion.PostEntityImages.Returns(new EntityImageCollection());
            Ejecucion.InitiatingUserId.Returns(Guid.NewGuid());

            Servicio = Substitute.For<IOrganizationService>();
            var fabrica = Substitute.For<IOrganizationServiceFactory>();
            fabrica.CreateOrganizationService(Arg.Any<Guid?>()).Returns(Servicio);

            Notificaciones = Substitute.For<IServiceEndpointNotificationService>();

            Proveedor = Substitute.For<IServiceProvider>();
            Proveedor.GetService(typeof(IPluginExecutionContext)).Returns(Ejecucion);
            Proveedor.GetService(typeof(ITracingService)).Returns(Substitute.For<ITracingService>());
            Proveedor.GetService(typeof(IOrganizationServiceFactory)).Returns(fabrica);
            Proveedor.GetService(typeof(IServiceEndpointNotificationService)).Returns(Notificaciones);
        }

        public IPluginExecutionContext Ejecucion { get; }

        public IOrganizationService Servicio { get; }

        public IServiceEndpointNotificationService Notificaciones { get; }

        public IServiceProvider Proveedor { get; }
    }
}
