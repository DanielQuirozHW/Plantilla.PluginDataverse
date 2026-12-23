using System;
using Microsoft.Xrm.Sdk;
using Microsoft.Xrm.Sdk.Query;
using NSubstitute;
using Plantilla.PluginDataverse.Plugins;
using Xunit;

namespace Plantilla.PluginDataverse.Tests
{
    public class EnviarAServiceBusPluginTests
    {
        private static void ConfigurarVariable(IOrganizationService servicio, string nombre, string valor)
        {
            var definicion = new Entity("environmentvariabledefinition");
            if (valor != null)
            {
                definicion["v.value"] = new AliasedValue("environmentvariablevalue", "value", valor);
            }

            servicio.RetrieveMultiple(Arg.Is<QueryExpression>(q =>
                    (string)q.Criteria.Conditions[0].Values[0] == nombre))
                .Returns(new EntityCollection(valor == null ? new Entity[0] : new[] { definicion }));
        }

        [Fact]
        public void Envia_el_contexto_al_endpoint_con_proceso_y_cliente()
        {
            var endpointId = Guid.NewGuid();
            var contexto = new ContextoFalso("Update", new Entity("account", Guid.NewGuid()));
            ConfigurarVariable(contexto.Servicio, EnviarAServiceBusPlugin.VariableEntornoEndpoint, endpointId.ToString());
            ConfigurarVariable(contexto.Servicio, EnviarAServiceBusPlugin.VariableEntornoCliente, "clienteA");

            new EnviarAServiceBusPlugin("Ejemplo", null).Execute(contexto.Proveedor);

            Assert.Equal("Ejemplo", contexto.Ejecucion.SharedVariables[EnviarAServiceBusPlugin.VariableProceso]);
            Assert.Equal("clienteA", contexto.Ejecucion.SharedVariables[EnviarAServiceBusPlugin.VariableCliente]);
            contexto.Notificaciones.Received(1).Execute(
                Arg.Is<EntityReference>(r => r.LogicalName == "serviceendpoint" && r.Id == endpointId),
                Arg.Is<IExecutionContext>(c => c == contexto.Ejecucion));
        }

        [Fact]
        public void Sin_variable_de_endpoint_falla_con_mensaje_claro()
        {
            var contexto = new ContextoFalso("Update", new Entity("account", Guid.NewGuid()));
            ConfigurarVariable(contexto.Servicio, EnviarAServiceBusPlugin.VariableEntornoEndpoint, null);

            var ex = Assert.Throws<InvalidPluginExecutionException>(
                () => new EnviarAServiceBusPlugin("Ejemplo", null).Execute(contexto.Proveedor));
            Assert.Contains(EnviarAServiceBusPlugin.VariableEntornoEndpoint, ex.Message);
        }

        [Fact]
        public void Sin_nombre_de_proceso_no_se_puede_crear()
        {
            Assert.Throws<InvalidPluginExecutionException>(() => new EnviarAServiceBusPlugin(" ", null));
        }
    }
}
