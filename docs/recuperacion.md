# Copias y recuperación de SQL Server

## Identificar la base

Conéctate a la instancia prevista en SQL Server Management Studio. Antes de instalar, restaurar o migrar, revisa el servidor, la base seleccionada y las cantidades de filas.

```sql
SELECT @@SERVERNAME AS Servidor, DB_NAME() AS BaseActual;
SELECT name, state_desc FROM sys.databases WHERE name LIKE 'MigaBrava%';
SELECT t.name AS Tabla, SUM(p.rows) AS Filas
FROM sys.tables t JOIN sys.partitions p ON p.object_id = t.object_id
WHERE p.index_id IN (0,1)
GROUP BY t.name;
```

Una base en línea puede tener tablas vacías. Verifica también la configuración de entorno y los secretos de usuario del proyecto local. No compartas la salida de comandos que impriman conexiones o claves.

## Crear una copia

Desde la raíz del repositorio, sustituye la instancia del ejemplo por la que corresponda. El script usa el directorio de copias de la instancia de SQL Server, genera un archivo nuevo con fecha, comprueba las sumas de verificación y ejecuta `RESTORE VERIFYONLY`.

```powershell
sqlcmd -S '.\SQLEXPRESS' -E -C -b -d MigaBrava -i herramientas/respaldo.sql
```

El archivo queda en el equipo del servidor de bases de datos. Requiere permiso de escritura para la cuenta de servicio de SQL Server. Las imágenes subidas desde el panel están en la tabla Fotos. Los recursos de ejemplo están en Git. El proyecto anterior guardaba sus imágenes en una carpeta separada, que también se debe conservar si se recuperan datos antiguos.

Mantén una segunda copia cifrada en una ubicación distinta del equipo y fuera de Git. Los respaldos contienen pedidos y credenciales de acceso en forma de hash. Comprueba la recuperación periódicamente. Una migración permite reconstruir el esquema, pero solo una copia de los datos permite recuperar pedidos históricos.

## Ensayar una restauración

Usa una base de destino nueva y archivos físicos nuevos. Primero revisa los nombres lógicos del respaldo elegido.

```sql
USE master;
RESTORE FILELISTONLY FROM DISK = N'C:\Copias\MigaBrava-ejemplo.bak';
```

Ajusta las rutas y los dos nombres lógicos según el resultado. Comprueba que los directorios existen y pertenecen al servidor. El ejemplo se detiene si ya existe la base de ensayo.

```sql
IF DB_ID(N'MigaBrava_Ensayo') IS NOT NULL
    THROW 50000, 'Elige un nombre de destino sin usar.', 1;
RESTORE DATABASE [MigaBrava_Ensayo]
  FROM DISK = N'C:\Copias\MigaBrava-ejemplo.bak'
  WITH CHECKSUM,
  MOVE N'MigaBrava' TO N'C:\Datos\MigaBrava_Ensayo.mdf',
  MOVE N'MigaBrava_log' TO N'C:\Datos\MigaBrava_Ensayo_log.ldf';
DBCC CHECKDB(N'MigaBrava_Ensayo') WITH NO_INFOMSGS;
GO
SELECT COUNT(*) AS Productos FROM MigaBrava_Ensayo.dbo.Productos;
SELECT COUNT(*) AS Pedidos FROM MigaBrava_Ensayo.dbo.Pedidos;
```

Verifica filas, imágenes y totales en una copia de la aplicación antes de cambiar la conexión habitual. Evita sobrescribir archivos existentes. Para volver a la versión original usa otra carpeta de trabajo y su propia conexión. Los esquemas de ambas versiones son diferentes.
