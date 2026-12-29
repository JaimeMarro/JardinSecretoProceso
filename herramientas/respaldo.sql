-- Ejecutar en la base que se desea respaldar, con una cuenta autorizada.
SET NOCOUNT ON;
DECLARE @base sysname = DB_NAME();
IF DB_ID() <= 4
    THROW 50000, 'Selecciona la base de la tienda antes de continuar.', 1;

DECLARE @dir nvarchar(1024) = CONVERT(nvarchar(1024), SERVERPROPERTY('InstanceDefaultBackupPath'));
IF @dir IS NULL
    THROW 50001, 'Configura el directorio de copias en SQL Server.', 1;
IF RIGHT(@dir, 1) NOT IN ('/', '\')
    SET @dir += CASE WHEN LEFT(@dir, 1) = '/' THEN '/' ELSE '\' END;

DECLARE @archivo nvarchar(2048) = @dir + @base + '-' + FORMAT(SYSDATETIME(), 'yyyyMMdd-HHmmss-fff') + '.bak';
PRINT @archivo;
BACKUP DATABASE @base TO DISK = @archivo WITH COPY_ONLY, CHECKSUM;
RESTORE VERIFYONLY FROM DISK = @archivo WITH CHECKSUM;
