# Pruebas

Ejecuta `dotnet test -c Release` en la raíz. Las pruebas unitarias comprueban combinaciones de sabores y extras, cantidades, totales, estados y cambios de fecha con un reloj controlado. Funcionan sin SQL Server.

## Prueba de navegador opcional

Requiere Node.js, Playwright, Google Chrome y una base separada con los datos de demostración. El recorrido crea un pedido ficticio y lo marca entregado. El script restringe la navegación a localhost en el puerto 5185. En una terminal de PowerShell, elige una instancia de prueba y ejecuta lo siguiente.

```powershell
$env:ASPNETCORE_ENVIRONMENT = 'Development'
$env:ASPNETCORE_URLS = 'http://localhost:5185'
$env:ConnectionStrings__MigaBrava = 'Server=(localdb)\MSSQLLocalDB;Database=MigaBrava_Pruebas;Trusted_Connection=True;TrustServerCertificate=True'
dotnet run --project src/MigaBrava --no-launch-profile -- --admin
dotnet run --project src/MigaBrava --no-launch-profile
```

Usa una clave exclusiva de pruebas. Desde una segunda terminal PowerShell 7 en la raíz, ejecuta el recorrido con la misma clave.

```powershell
npm install --prefix tests --no-save --no-package-lock playwright@1.62.1
$env:MIGA_PRUEBA_CLAVE = Read-Host -MaskInput 'Contraseña de pruebas'
try { node tests/navegador.cjs } finally { Remove-Item Env:MIGA_PRUEBA_CLAVE }
```

Cierra ambas terminales después de detener el servidor de pruebas. El test verifica el filtrado, la búsqueda sin tildes, la presentación en varios tamaños, los importes, la sesión del cliente y el flujo de cocina.
