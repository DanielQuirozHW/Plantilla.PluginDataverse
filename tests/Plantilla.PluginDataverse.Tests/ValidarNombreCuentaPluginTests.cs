using Microsoft.Xrm.Sdk;
using Plantilla.PluginDataverse.Plugins;
using Xunit;

namespace Plantilla.PluginDataverse.Tests
{
    public class ValidarNombreCuentaPluginTests
    {
        [Theory]
        [InlineData(null)]
        [InlineData("")]
        [InlineData("ab")]
        [InlineData("  a  ")]
        public void Rechaza_nombres_cortos_al_crear(string nombre)
        {
            var contexto = new ContextoFalso("Create", new Entity("account") { ["name"] = nombre });

            Assert.Throws<InvalidPluginExecutionException>(() => new ValidarNombreCuentaPlugin().Execute(contexto.Proveedor));
        }

        [Fact]
        public void Acepta_un_nombre_valido()
        {
            var contexto = new ContextoFalso("Create", new Entity("account") { ["name"] = "Humanware" });

            new ValidarNombreCuentaPlugin().Execute(contexto.Proveedor);
        }

        [Fact]
        public void En_un_update_que_no_toca_el_nombre_no_valida()
        {
            var contexto = new ContextoFalso("Update", new Entity("account") { ["telephone1"] = "123" });

            new ValidarNombreCuentaPlugin().Execute(contexto.Proveedor);
        }
    }
}
