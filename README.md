# Miga Brava

Carta y gestión de pedidos para una hamburguesería ficticia de El Salvador. El cliente puede explorar la carta, cambiar sabores, añadir extras y programar un pedido. Cocina recibe la solicitud en su panel y actualiza el estado. Esta versión evoluciona el proyecto original de Jardín Secreto en una rama independiente.

![Menú de Miga Brava en escritorio](docs/menu.webp)

## Puesta en marcha

Necesitas el SDK de .NET 10 o uno posterior compatible y SQL Server. En Windows el perfil de desarrollo usa SQL Server Express LocalDB de forma predeterminada. Si utilizas otra instancia, define la conexión antes del primer inicio. Utiliza una base exclusiva para la aplicación.

```powershell
dotnet user-secrets set "ConnectionStrings:MigaBrava" 'Server=.\SQLEXPRESS;Database=MigaBrava;Trusted_Connection=True;TrustServerCertificate=True' --project src/MigaBrava
```

Desde la raíz del repositorio, ejecuta lo siguiente.

```powershell
dotnet restore
dotnet run --project src/MigaBrava -- --admin
dotnet run --project src/MigaBrava
```

El primer comando de administración pide una clave de 12 a 128 caracteres para el usuario `admin`. Al repetirlo, cambia la clave e invalida las sesiones administrativas existentes. En desarrollo, el inicio aplica migraciones y carga el catálogo de prueba una sola vez. La cuenta de SQL necesita permiso para crear la base o una base vacía ya aprovisionada en la que pueda crear el esquema.

Abre [el menú local](http://localhost:5184/) y [el panel del equipo](http://localhost:5184/admin). Para los siguientes inicios puedes hacer doble clic en `Iniciar.cmd` en Windows o ejecutar el último comando. Detén el servidor con Ctrl+C.

## Recorrido de demostración

1. Busca «pollo», elige un sabor y añade pepinillos a dos unidades. La bolsa debe mostrar $13.20.
2. En Mi pedido, quita una unidad y comprueba que quedan $6.60. Elige un turno e introduce datos ficticios.
3. Abre el panel en otro perfil del navegador. Acepta el pedido, márcalo listo y después entregado. En el navegador del cliente pulsa Actualizar estado.
4. En Catálogo, edita el producto, ocúltalo y comprueba que desaparece del menú. El pedido anterior conserva sus datos.

| Personalización | Bolsa | Seguimiento |
| --- | --- | --- |
| ![Opciones](docs/personalizar.webp) | ![Bolsa](docs/carrito.webp) | ![Seguimiento](docs/recibo.webp) |

## Configuración

| Clave de entorno | Uso |
| --- | --- |
| `ConnectionStrings__MigaBrava` | Conexión a una base SQL Server independiente. En producción usa autenticación y certificados adecuados para el servidor. |
| `Tienda__Demo` | En desarrollo está activa. Habilita la carga inicial de los nueve productos y los avisos de demostración. Desactivarla no borra datos. |
| `Tienda__Apertura` y `Tienda__Cierre` | Horas enteras de 0 a 23. Por defecto se atiende a diario de 11 a 22, hora de El Salvador. Se ofrecen intervalos de 30 minutos con 20 minutos de anticipación. |
| `Tienda__WhatsApp` | Opcional. Número con código de país, solo dígitos. En blanco se oculta el botón. En el recibo se puede abrir un mensaje con el resumen, sin incluir dirección, teléfono ni nombre del cliente. La persona decide si lo envía. |

No se procesan pagos en línea ni se cobra envío. El pedido se registra en SQL Server antes de mostrar el recibo. La bolsa y el acceso al último pedido viven en la sesión del navegador, con tres horas de inactividad. Reiniciar el proceso borra la sesión en memoria. Los pedidos registrados siguen disponibles en el panel. Usa datos ficticios en la demostración.

## Estructura y comprobaciones

- `src/MigaBrava/Datos` contiene entidades, contexto, migraciones y catálogo de muestra.
- `Servicios/Carrito.cs` calcula importes, comprueba selecciones y administra la sesión.
- `Controllers` separa carta, confirmación, acceso, catálogo y estados de cocina.
- `Views` y `wwwroot` contienen las vistas Razor, estilos, JavaScript, fotos y fuentes locales. La personalización de productos requiere JavaScript.
- `tests` contiene las pruebas xUnit y la [prueba de navegador](docs/pruebas.md).

```powershell
dotnet test -c Release
dotnet publish src/MigaBrava -c Release -o ../MigaBrava-publicada
```

Para instalar fuera de desarrollo, configura la conexión y ejecuta `dotnet MigaBrava.dll --instalar` desde la carpeta publicada. Después ejecuta `dotnet MigaBrava.dll --admin` desde una consola privada. El servicio web normal arranca con `dotnet MigaBrava.dll` y no migra automáticamente en producción. Revisa los [pendientes antes de operar con clientes reales](docs/diagnostico.md#próximas-decisiones-para-un-restaurante-real).

## Mantenimiento

Consulta la [guía de respaldo y recuperación](docs/recuperacion.md), el [diagnóstico](docs/diagnostico.md), los [ejercicios para estudiar el proyecto](docs/aprender.md) y los [prompts de las imágenes](docs/imagenes.md). Las fuentes DM Sans y Fraunces se distribuyen con sus licencias OFL en `wwwroot/fonts`.
