# BlazorCTH — README

Resumen
- Proyecto Blazor WebAssembly + ASP.NET Core (Servidor) en .NET 7.
- Funcionalidades principales: autenticación JWT, gestión de usuarios, limitación de intentos de login.
- Este README explica configuración, ejecución, seguridad y cómo añadir `AspNetCoreRateLimit` para limitar intentos de login (ej.: 5 intentos / 15 minutos).

Requisitos
- .NET 7 SDK
- Visual Studio 2022 o VS Code
- (Opcional) OpenSSL para generar claves seguras

Estructura relevante
- Servidor: `BlazorCTH\Server`
- Cliente WASM: `BlazorCTH\Client`
- `Program.cs` (servidor) contiene la inicialización de JWT y middleware.
- `UsuarioController.cs` contiene endpoints de login/registro.

Configuración JWT (obligatoria)
1. Genera una clave fuerte (recomendado >= 32 bytes). Ejemplo (Unix/macOS):
   - `openssl rand -base64 48`
2. Añade la clave a User Secrets (desarrollo) o como variable de entorno en producción:
   - Desde la carpeta del proyecto servidor:
     - `dotnet user-secrets init`
     - `dotnet user-secrets set "Jwt:Key" "<TU_CLAVE_GENERADA>"`
     - `dotnet user-secrets set "Jwt:Issuer" "BlazorCTH.Server"`
     - `dotnet user-secrets set "Jwt:Audience" "BlazorCTH.Client"`

Alternativamente, para desarrollo puedes añadir en `appsettings.Development.json` (NO recomendado en producción).

Ejemplo `appsettings.Development.json`:

````````

Validaciones añadidas (qué cambié)
- En `Program.cs` ahora se valida:
  - `Jwt:Key` presente; si falta, la aplicación falla con `InvalidOperationException` (fail-fast).
  - Longitud mínima de 32 bytes (256 bits).
  - `keyBytes` se calcula una sola vez y se usa para `IssuerSigningKey`.
- En `UsuarioController.Login` también se valida `Jwt:Key` y longitud antes de crear tokens (respuestas claras en caso de error).

Instalar y configurar AspNetCoreRateLimit
- Paquete:
  - `dotnet add BlazorCTH\Server package AspNetCoreRateLimit`
- Registro de servicios en `Program.cs` (snippet):
- Middleware (después de `app.UseRouting();`):
- Configuración en `appsettings.json` o `appsettings.Development.json`:

````````

Notas:
  - `Endpoint` usa formato `VERB:/ruta` o `*:/ruta` para todos los verbos.
  - `GeneralRules` permite reglas por ruta; la primera regla limita `/api/usuario/login` a 5 intentos cada 5 minutos por IP.

Consideraciones de implementación
- Asegúrate de no duplicar mecanismos de rate limiting: elimina o ajusta el uso del middleware de .NET `RateLimiting` si usas `AspNetCoreRateLimit`.
- `AddMemoryCache()` es requerido por `AspNetCoreRateLimit`.
- En entornos con múltiples instancias, usa un store compartido (Redis) para counters si es necesario.

Pruebas
- Ejecuta la API y prueba con `curl`:
  - `curl -X POST https://localhost:44395/api/usuario/Login -H "Content-Type: application/json" -d '{"NombreUsuario":"test","Password":"x"}' -i`
  - Llama 6 veces en 15 minutos para verificar que la sexta respuesta sea 429.

Buenas prácticas de seguridad
- Nunca guardar `Jwt:Key` en repositorio. En producción usa:
  - Variables de entorno, Azure Key Vault o Secret Manager del host.
- Usa HTTPS en producción y `RequireHttpsMetadata = true` en JWT.
- Rotación de claves: plan para rotar `Jwt:Key` y aceptar claves antiguas durante ventana de transición si son necesarias.
- Requiere longitudes seguras (>= 32 bytes) para HMAC-SHA256.

Observabilidad y logging
- Habilita logs para `Microsoft.AspNetCore.Authentication` y `Microsoft.IdentityModel` en desarrollo para depurar tokens.
- Registra intentos de login fallidos (sin loguear contraseñas) para análisis de seguridad.

Despliegue
- Asegúrate de inyectar `Jwt:Key` en el entorno del servidor:
  - Linux systemd: export env vars en el entorno del servicio.
  - Azure App Service: Configuration > Application settings.
- Configura HTTPS y políticas CORS (actualmente `AllowAnyOrigin` para desarrollo; restringir en producción).

Tareas recomendadas a futuro
- Implementar refresh tokens con almacenamiento seguro.
- Añadir pruebas automatizadas (unit + integration) para endpoints de auth.
- Usar un store centralizado para rate limiting si escalas horizontalmente.
- Integrar Health Checks y readiness/liveness endpoints.



Fin del README.
