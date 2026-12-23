# Plantilla.PluginDataverse

Plantilla de Humanware para plugins de Dataverse / Dynamics 365. Reemplaza a los **workflows clásicos con
actividades personalizadas** (CodeActivity) y es la puerta de salida hacia las Azure Functions
(Plantilla.AzureFunctions) para todo lo que tarda más de 2 minutos.

- Proyecto **SDK-style** (sin `packages.config`), .NET Framework 4.8 por defecto (Dataverse admite de 4.6.2 a 4.8).
- Se publica como **plugin package** (NuGet): no hace falta firmar con `.snk` y se pueden incluir dependencias.
- `PluginBase` con trazas, manejo de errores y servicios ya resueltos.
- Tests sin ambiente de Dataverse (xUnit + NSubstitute).
- CI que **solo compila y testea**. El registro en Dataverse es manual.

---

## 1. Crear un proyecto nuevo

```bash
# Una vez por máquina (o para actualizar la plantilla):
git clone https://github.com/DanielQuirozHW/Plantilla.PluginDataverse.git
dotnet new install ./Plantilla.PluginDataverse

# Cada proyecto nuevo:
dotnet new hw-plugin -n Cliente.Plugins
dotnet new hw-plugin -n Cliente.Plugins --Prefijo aus          # prefijo de publicador distinto
dotnet new hw-plugin -n Cliente.Plugins --Framework net462     # si algún ambiente no acepta 4.8
```

## 2. Qué trae

| Archivo | Para qué |
|---|---|
| `Infraestructura/PluginBase.cs` | Base de todos los plugins: traza de inicio/fin/duración y manejo de errores. |
| `Infraestructura/LocalPluginContext.cs` | Contexto, servicio del usuario, servicio de sistema, Service Endpoint, logger. |
| `Infraestructura/ContextoExtensiones.cs` | `ObtenerTarget()`, `ObtenerPreImagen()`, `ObtenerValorActual()`. |
| `Infraestructura/VariablesEntorno.cs` | Lee variables de entorno (mismo plugin para dev, test y prod). |
| `Plugins/ValidarNombreCuentaPlugin.cs` | Ejemplo **sincrónico**: validación que cancela la operación. |
| `Plugins/EnviarAServiceBusPlugin.cs` | Ejemplo **asincrónico**: manda el contexto a la cola para una Azure Function. |

## 3. Qué va en un plugin y qué va en una Function

| Plugin (este proyecto) | Azure Function |
|---|---|
| Validaciones que tienen que frenar la operación (sincrónico). | Procesos que tardan más de 2 minutos. |
| Cálculos rápidos sobre el registro (Pre-operación). | Llamadas a APIs externas lentas o con credenciales. |
| Lógica corta, menos de 2 minutos (asincrónico). | Tareas programadas (reemplazo de WebJobs triggered). |
| | Todo lo que necesita secretos (los plugins no pueden leer Key Vault). |

Reglas del sandbox: máximo **2 minutos**, **sin estado** (no guardar datos en campos ni estáticos: Dataverse
reutiliza la instancia en paralelo), sin acceso a disco, HTTP solo a nombres de dominio.

## 4. Enviar a una Azure Function (reemplazo de SendContextToAzureEnv)

1. **Service Endpoint** (Plugin Registration Tool > Register > New Service Endpoint):
   cola de Service Bus, **Message Format: JSON**, autenticación con SAS **de solo envío** (Send) sobre esa cola.
   Esa clave queda guardada en Dataverse; no va en el código ni en el mensaje.
2. **Variables de entorno** en la solución:
   - `hw_ServiceEndpointId`: el Id del Service Endpoint.
   - `hw_ClienteCredencial`: la clave del cliente en la tabla de credenciales (opcional si la Function tiene `Credenciales__ClientePorDefecto`).
3. **Paso** de `EnviarAServiceBusPlugin`: PostOperation, **asincrónico**, configuración no segura = nombre del
   proceso en la Function (por ejemplo `Ejemplo`). Una sola clase sirve para todos los procesos.

El mensaje **no lleva credenciales**: la Function busca la del cliente en la base centralizada.

## 5. Compilar y registrar

```bash
dotnet build -c Release
```

Genera la DLL y el paquete `bin/Release/<nombre>.<versión>.nupkg`.

**Registrar (manual):**

- Plugin Registration Tool: Register > **Register New Package** > elegir el `.nupkg` > solución.
  Después registrar los pasos sobre los tipos del paquete.
- O con Power Platform CLI: `pac plugin push --pluginId <id-del-paquete> --pluginFile <ruta.nupkg> --type Nuget`.

**Actualizar:** subir `<Version>` en el `.csproj` (por ejemplo 1.0.1), compilar y actualizar el paquete
(o `pac plugin push` de nuevo). **No cambiar `AssemblyVersion`**: si cambia, Dataverse lo toma como otro
ensamblado y hay que volver a registrar los pasos.

## 6. Tests

```bash
dotnet test
```

Los tests usan sustitutos de `IServiceProvider`, `IPluginExecutionContext` e `IOrganizationService`, así que
no necesitan un ambiente. Como el plugin es .NET Framework, los tests corren en Windows.

## 7. GitHub Actions

El workflow `CI` compila, corre los tests y deja el `.nupkg` como artefacto descargable (14 días).
**No registra nada en Dataverse.**

Corre en Windows: en repos privados cada minuto cuenta doble contra los 2.000 minutos gratis del mes
(un build usa unos 2 a 3 minutos reales). Si se acaban o molesta: Actions > CI > Disable workflow,
y se compila desde Visual Studio como siempre.

## 8. Depurar

- **Plug-in Trace Log**: Configuración > Personalización > Configuración del sistema > Personalización >
  "Habilitar registro en el registro de seguimiento de plugins" = Todo (en prod, solo Excepción).
  Las trazas de `contexto.Trace(...)` aparecen ahí.
- **Plugin Profiler** del Plugin Registration Tool para reproducir una ejecución en Visual Studio.
- **Application Insights**: si el ambiente tiene la exportación configurada, `contexto.Logger` escribe ahí.
