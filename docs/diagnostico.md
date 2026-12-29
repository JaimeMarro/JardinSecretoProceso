# Diagnóstico y decisiones de recuperación

La revisión parte de `9f4ed5f` en la rama principal. El código es una aplicación ASP.NET Core MVC con SQL Server. El prototipo PHP es independiente. La compilación de referencia terminó con 12 advertencias. Esta rama conserva el historial y sustituye la implementación de la tienda. La base nueva tiene un esquema propio y datos ficticios.

## Por qué la carta podía aparecer vacía

El script de instalación anterior creaba cinco tablas y un usuario de ejemplo, sin productos. La guía de configuración nombraba otra base y hacía referencia a una conexión en el contexto que ya no existía. La aplicación dependía de una instancia concreta del desarrollador. Un esquema presente con cero productos y una base inexistente son problemas diferentes.

Las opciones permitían precios nulos en SQL y usaban decimales obligatorios en C#. Las claves foráneas de sabores y extras se eliminaban en cascada en SQL, mientras Entity Framework describía otra regla. Un producto podía carecer de categoría y la vista suponía que siempre tenía una. Ahora las migraciones definen restricciones, precisión y relaciones. Las categorías en uso se protegen. Eliminar un plato elimina su foto y sus opciones, conservando la información de pedidos cerrados.

## Experiencia del cliente

La pantalla inicial daba igual protagonismo al acceso del administrador y al menú. El camino habitual exigía datos personales antes de consultar precios. La vista agrupaba por nombres de categorías y repetía cada tarjeta. Los horarios dependían tanto del navegador como del servidor. Había dos implementaciones de carrito, una en almacenamiento local y otra en sesión.

La portada ahora lleva al menú. Las categorías usan sus identificadores, la búsqueda tolera tildes y el servidor calcula los turnos con la hora de El Salvador. La cantidad del encabezado suma unidades. El cliente puede pedir para recoger, consumir en el local o recibir a domicilio. La carta muestra productos disponibles. La personalización usa diálogos nativos con etiquetas y navegación por teclado.

## Integridad de los pedidos

Antes se podía añadir una opción que pertenecía a otro producto. Faltaban controles de disponibilidad, cantidad y vigencia de precios. La salida a WhatsApp vaciaba el carrito y dejaba al negocio sin registro del pedido.

Ahora la selección contiene identificadores y cantidad. El servidor calcula el precio con el catálogo. La confirmación consulta nuevamente los datos en una transacción y exige revisión si algo cambió. Cada cesta tiene una clave única para evitar que el mismo envío duplique una venta. El pedido guarda sus propios importes y descripciones. El enlace opcional a WhatsApp se ofrece después de registrar el pedido. El avance en cocina está sujeto a transiciones permitidas.

## Administración y privacidad

La interfaz anterior incluía contactos, identidad gráfica y un acceso de ejemplo compartido. Cambiar cantidades o borrar el carrito era posible mediante enlaces GET. Las cargas escribían en el sitio público antes de completar la validación. Varias vistas insertaban cadenas en HTML desde JavaScript.

La rama incorpora una identidad ficticia y aprovisionamiento local del administrador mediante consola. Todas las mutaciones usan POST y protección antifalsificación. El panel requiere autenticación y aplica control de versiones al editar productos. La carga comprueba tamaño, dimensiones y formato, decodifica y vuelve a codificar la imagen. Las fotos nuevas quedan en la base. El código de cliente utiliza el contenido de texto y las plantillas Razor codificadas.

El historial anterior sigue siendo accesible en Git. Si un acceso de demostración se utilizó en otro sistema, debe cambiarse allí. No se deben reutilizar contraseñas ni subir respaldos. La nueva rama excluye los archivos del IDE, salidas de compilación, configuraciones privadas y archivos de negocio.

## Próximas decisiones para un restaurante real

1. Definir zonas y costo de envío, cupos, feriados, cancelaciones y disponibilidad de ingredientes. El ejemplo usa horario diario, sin cargo de entrega y sin control de inventario.
2. Acordar conservación y eliminación de datos personales. Crear cuentas individuales por empleado y registrar quién cambia cada pedido.
3. Integrar el mecanismo de pago y notificaciones que el negocio realmente utilice. Hoy la confirmación registra la solicitud. El cliente consulta el estado pulsando Actualizar.
4. Preparar HTTPS, permisos mínimos de SQL, claves de protección persistentes, gestión de secretos, monitoreo y ensayos de recuperación. Para varias instancias, externalizar las sesiones y las claves compartidas.
5. Sustituir la carta y fotografías de demostración, validar el nombre comercial y probar el flujo con personal de cocina y clientes antes de abrirlo al público.
