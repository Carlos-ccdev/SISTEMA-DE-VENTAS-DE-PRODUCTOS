-- Purchase voiding.
-- Run after 001-005, after taking a backup: sqlcmd -I -f 65001 -b -d DBSISTEMA -i 006_void_purchase.sql
-- Safe to run again. Compatible with SQL Server 2014.
SET ANSI_NULLS ON;
SET QUOTED_IDENTIFIER ON;
SET XACT_ABORT ON;
GO

IF COL_LENGTH('dbo.COMPRA', 'Anulada') IS NULL
    ALTER TABLE dbo.COMPRA ADD Anulada BIT NOT NULL CONSTRAINT DF_COMPRA_Anulada DEFAULT (0);
IF COL_LENGTH('dbo.COMPRA', 'FechaAnulacion') IS NULL
    ALTER TABLE dbo.COMPRA ADD FechaAnulacion DATETIME NULL;
IF COL_LENGTH('dbo.COMPRA', 'IdUsuarioAnulacion') IS NULL
    ALTER TABLE dbo.COMPRA ADD IdUsuarioAnulacion INT NULL
        CONSTRAINT FK_COMPRA_USUARIO_ANULACION REFERENCES dbo.USUARIO (IdUsuario);
IF COL_LENGTH('dbo.COMPRA', 'MotivoAnulacion') IS NULL
    ALTER TABLE dbo.COMPRA ADD MotivoAnulacion VARCHAR(250) NULL;
GO

IF OBJECT_ID('dbo.usp_AnularCompra', 'P') IS NULL
    EXEC('CREATE PROCEDURE dbo.usp_AnularCompra AS RETURN;');
GO

-- Product purchase and sale prices are not reverted.
ALTER PROCEDURE dbo.usp_AnularCompra
(
    @IdCompra INT,
    @IdUsuario INT,
    @Motivo VARCHAR(500),
    @Resultado BIT OUTPUT,
    @Mensaje VARCHAR(500) OUTPUT
)
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    SET @Resultado = 0;
    SET @Motivo = LTRIM(RTRIM(ISNULL(@Motivo, '')));

    IF @Motivo = ''
    BEGIN
        SET @Mensaje = 'Indique el motivo de la anulación.';
        RETURN;
    END;

    IF LEN(@Motivo) > 250
    BEGIN
        SET @Mensaje = 'El motivo no puede superar los 250 caracteres.';
        RETURN;
    END;

    -- Administrators are the users with the menuusuarios permission
    IF NOT EXISTS (SELECT 1 FROM dbo.USUARIO u INNER JOIN dbo.PERMISO p ON p.IdRol = u.IdRol
                   WHERE u.IdUsuario = @IdUsuario AND u.Estado = 1 AND p.NombreMenu = 'menuusuarios')
    BEGIN
        SET @Mensaje = 'Solo un administrador puede anular compras.';
        RETURN;
    END;

    BEGIN TRY
        BEGIN TRANSACTION;

        -- The condition and the row lock make a second or concurrent voiding change nothing
        UPDATE dbo.COMPRA
        SET Anulada = 1, FechaAnulacion = GETDATE(), IdUsuarioAnulacion = @IdUsuario, MotivoAnulacion = @Motivo
        WHERE IdCompra = @IdCompra AND Anulada = 0;

        IF @@ROWCOUNT = 0
        BEGIN
            ROLLBACK TRANSACTION;
            SET @Mensaje = 'La compra no existe o ya está anulada.';
            RETURN;
        END;

        -- Grouped, because UPDATE applies only one joined row per product
        DECLARE @lines TABLE (IdProducto INT NOT NULL PRIMARY KEY, Cantidad INT NOT NULL);
        INSERT INTO @lines (IdProducto, Cantidad)
        SELECT IdProducto, SUM(Cantidad) FROM dbo.DETALLE_COMPRA
        WHERE IdCompra = @IdCompra AND IdProducto IS NOT NULL AND Cantidad IS NOT NULL
        GROUP BY IdProducto;

        -- The stock condition is evaluated under the update lock, so a concurrent sale cannot
        -- take the same units between the check and the subtraction
        UPDATE p
        SET p.Stock = p.Stock - l.Cantidad
        FROM dbo.PRODUCTO p
        INNER JOIN @lines l ON l.IdProducto = p.IdProducto
        WHERE p.Stock >= l.Cantidad;

        IF @@ROWCOUNT <> (SELECT COUNT(*) FROM @lines)
        BEGIN
            ROLLBACK TRANSACTION;

            -- Table variables survive the rollback; the stock read here is the restored one
            DECLARE @product VARCHAR(100), @stock INT, @needed INT;
            SELECT TOP 1 @product = p.Nombre, @stock = p.Stock, @needed = l.Cantidad
            FROM @lines l
            INNER JOIN dbo.PRODUCTO p ON p.IdProducto = l.IdProducto
            WHERE p.Stock < l.Cantidad
            ORDER BY p.Nombre;

            SET @Mensaje = 'No se puede anular la compra: no hay stock suficiente' +
                ISNULL(' de ' + @product + ' (stock actual ' + CONVERT(VARCHAR(12), @stock) +
                       ', comprado ' + CONVERT(VARCHAR(12), @needed) + ')', '') + '. No se modificó nada.';
            RETURN;
        END;

        COMMIT TRANSACTION;

        SET @Resultado = 1;
        SET @Mensaje = 'Compra anulada. El stock fue descontado.';
    END TRY
    BEGIN CATCH
        IF XACT_STATE() <> 0
            ROLLBACK TRANSACTION;

        SET @Mensaje = ERROR_MESSAGE();
    END CATCH
END;
GO

IF OBJECT_ID('dbo.sp_ReporteCompras', 'P') IS NULL
    EXEC('CREATE PROCEDURE dbo.sp_ReporteCompras AS RETURN;');
GO

ALTER PROCEDURE dbo.sp_ReporteCompras
(
    @fechainicio VARCHAR(10),
    @fechafin VARCHAR(10),
    @idproveedor INT
)
AS
BEGIN
    SET DATEFORMAT dmy;

    SELECT CONVERT(CHAR(10), c.FechaRegistro, 103) AS FechaRegistro, c.TipoDocumento, c.NumeroDocumento, c.MontoTotal,
           u.NombreCompleto AS UsuarioRegistro,
           pr.Documento AS DocumentoProveedor, pr.RazonSocial,
           p.Codigo AS CodigoProducto, p.Nombre AS NombreProducto, ca.Descripcion AS Categoria,
           dc.PrecioCompra, dc.PrecioVenta, dc.Cantidad, dc.MontoTotal AS SubTotal,
           CASE WHEN c.Anulada = 1 THEN 'ANULADA' ELSE '' END AS Estado
    FROM dbo.COMPRA c
    INNER JOIN dbo.USUARIO u ON u.IdUsuario = c.IdUsuario
    INNER JOIN dbo.PROVEEDOR pr ON pr.IdProveedor = c.IdProveedor
    INNER JOIN dbo.DETALLE_COMPRA dc ON dc.IdCompra = c.IdCompra
    INNER JOIN dbo.PRODUCTO p ON p.IdProducto = dc.IdProducto
    INNER JOIN dbo.CATEGORIA ca ON ca.IdCategoria = p.IdCategoria
    WHERE CONVERT(DATE, c.FechaRegistro) BETWEEN @fechainicio AND @fechafin
      AND pr.IdProveedor = IIF(@idproveedor = 0, pr.IdProveedor, @idproveedor);
END;
GO

PRINT 'Patch 006 applied.';
GO
