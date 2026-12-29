# Aprende a mantener Miga Brava

## Sigue un pedido con el depurador

1. En Visual Studio abre `MigaBrava.sln` y elige el perfil MigaBrava. Coloca un punto de interrupción en `Carrito.Cotizar` y otro en el POST `CarritoController.Confirmar`.
2. Elige dos unidades de Pollo Crujiente y añade pepinillos. Antes de pulsar Agregar, calcula el total a mano. Al detenerse el depurador, revisa `s.Cantidad`, `p.Precio`, `opciones` y `linea.Subtotal`.
3. Antes de confirmar, predice qué información existe en SQL y cuál vive en la sesión. Observa cuándo se ejecuta `SaveChangesAsync` y en qué momento se limpia la bolsa.
4. Abre el panel en otro perfil de navegador, acepta el pedido y actualiza Seguimiento. Encuentra la propiedad que decide qué estados se permiten.

Consulta tu propia base de práctica sin mostrar datos de contacto.

```sql
SELECT p.Id, p.Estado, p.Total, SUM(d.Cantidad * d.Unitario) AS Recalculado
FROM Pedidos AS p
JOIN Detalles AS d ON d.PedidoId = p.Id
GROUP BY p.Id, p.Estado, p.Total
ORDER BY p.Id DESC;
```

## Tres sesiones de 45 minutos

Reserva los primeros 20 minutos para intentarlo tú. Usa 15 para contrastar tu solución con ayuda. Dedica los últimos 10 a cerrar el chat, repetir el cambio o explicar en voz alta qué comprobaste.

| Sesión | Objetivo | Prueba de que lo entiendes |
| --- | --- | --- |
| C# | Permitir hasta 10 unidades por combinación en una rama de práctica | Prueba los límites 0, 1, 10 y 11. Revisa servicio, interfaz y restricción SQL antes de proponer una migración. |
| SQL y EF | Obtener los tres platos más pedidos entre dos fechas | Excluye cancelados y decide si quieres sumar unidades o contar pedidos. Explica qué ocurre al renombrar un plato. |
| Depuración | Cambiar un precio mientras el cliente confirma | Abre dos sesiones, reproduce el cambio y explica por qué se pide una nueva revisión del total. |

## Cómo pedir ayuda

- «Hazme una pregunta a la vez sobre el flujo desde el botón Agregar hasta la base. Espera mi respuesta antes de dar pistas».
- «Este es mi intento. Señala un caso límite que olvidé y dame una pista, sin escribir la solución».
- «Actúa como entrevistador. Pídeme justificar dónde calculo el precio y qué pasa si se envía el formulario dos veces».

Para presentar el proyecto, diferencia tu trabajo original, lo que cambiaste con ayuda y lo que puedes demostrar por tu cuenta. Una buena demostración es reproducir un fallo, explicar su causa y ejecutar una prueba que lo evita.
