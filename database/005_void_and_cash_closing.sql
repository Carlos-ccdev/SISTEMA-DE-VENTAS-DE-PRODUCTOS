-- Sale voiding and cash closing.
-- Run after 001-004, after taking a backup: sqlcmd -I -f 65001 -b -d DBSISTEMA -i 005_void_and_cash_closing.sql
-- Safe to run again. Compatible with SQL Server 2014. Running 003 again afterwards requires running this one again.
SET ANSI_NULLS ON;
SET QUOTED_IDENTIFIER ON;
SET XACT_ABORT ON;
GO

-- One row per cash closing. Rows are never edited once the closing is committed.
IF OBJECT_ID('dbo.CIERRE_CAJA', 'U') IS NULL
    CREATE TABLE dbo.CIERRE_CAJA
    (
        IdCierre INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_CIERRE_CAJA PRIMARY KEY,
        IdUsuario INT NOT NULL CONSTRAINT FK_CIERRE_CAJA_USUARIO REFERENCES dbo.USUARIO (IdUsuario),
        FechaCierre DATETIME NOT NULL DEFAULT (GETDATE()),
        MontoApertura DECIMAL(12,2) NOT NULL,
        VentasEfectivo DECIMAL(12,2) NOT NULL,
        CantidadEfectivo INT NOT NULL,
        VentasQR DECIMAL(12,2) NOT NULL,
        CantidadQR INT NOT NULL,
        MontoEsperado DECIMAL(12,2) NOT NULL,
        MontoContado DECIMAL(12,2) NOT NULL,
        Diferencia DECIMAL(12,2) NOT NULL,
        Observacion VARCHAR(250) NULL
    );
GO

IF COL_LENGTH('dbo.VENTA', 'Anulada') IS NULL
    ALTER TABLE dbo.VENTA ADD Anulada BIT NOT NULL CONSTRAINT DF_VENTA_Anulada DEFAULT (0);
IF COL_LENGTH('dbo.VENTA', 'FechaAnulacion') IS NULL
    ALTER TABLE dbo.VENTA ADD FechaAnulacion DATETIME NULL;
IF COL_LENGTH('dbo.VENTA', 'IdUsuarioAnulacion') IS NULL
    ALTER TABLE dbo.VENTA ADD IdUsuarioAnulacion INT NULL
        CONSTRAINT FK_VENTA_USUARIO_ANULACION REFERENCES dbo.USUARIO (IdUsuario);
IF COL_LENGTH('dbo.VENTA', 'MotivoAnulacion') IS NULL
    ALTER TABLE dbo.VENTA ADD MotivoAnulacion VARCHAR(250) NULL;
-- NULL means the sale is not part of any cash closing yet
IF COL_LENGTH('dbo.VENTA', 'IdCierre') IS NULL
    ALTER TABLE dbo.VENTA ADD IdCierre INT NULL CONSTRAINT FK_VENTA_CIERRE_CAJA REFERENCES dbo.CIERRE_CAJA (IdCierre);
GO

IF OBJECT_ID('dbo.usp_AnularVenta', 'P') IS NULL
    EXEC('CREATE PROCEDURE dbo.usp_AnularVenta AS RETURN;');
GO

ALTER PROCEDURE dbo.usp_AnularVenta
(
    @IdVenta INT,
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
        SET @Mensaje = 'Solo un administrador puede anular ventas.';
        RETURN;
    END;

    BEGIN TRY
        BEGIN TRANSACTION;

        -- The condition and the row lock make a second or concurrent voiding change nothing
        UPDATE dbo.VENTA
        SET Anulada = 1, FechaAnulacion = GETDATE(), IdUsuarioAnulacion = @IdUsuario, MotivoAnulacion = @Motivo
        WHERE IdVenta = @IdVenta AND Anulada = 0;

        IF @@ROWCOUNT = 0
        BEGIN
            ROLLBACK TRANSACTION;
            SET @Mensaje = 'La venta no existe o ya está anulada.';
            RETURN;
        END;

        -- Grouped, because UPDATE applies only one joined row per product
        UPDATE p
        SET p.Stock = p.Stock + d.Cantidad
        FROM dbo.PRODUCTO p
        INNER JOIN (SELECT IdProducto, SUM(Cantidad) AS Cantidad FROM dbo.DETALLE_VENTA
                    WHERE IdVenta = @IdVenta GROUP BY IdProducto) d ON d.IdProducto = p.IdProducto;

        COMMIT TRANSACTION;

        SET @Resultado = 1;
        SET @Mensaje = 'Venta anulada. El stock fue devuelto.';
    END TRY
    BEGIN CATCH
        IF XACT_STATE() <> 0
            ROLLBACK TRANSACTION;

        SET @Mensaje = ERROR_MESSAGE();
    END CATCH
END;
GO

IF OBJECT_ID('dbo.usp_RegistrarCierreCaja', 'P') IS NULL
    EXEC('CREATE PROCEDURE dbo.usp_RegistrarCierreCaja AS RETURN;');
GO

-- A closing takes every sale that is not voided and not in an earlier closing. Dates are not
-- compared, so a sale can neither be counted twice nor fall between two closings.
ALTER PROCEDURE dbo.usp_RegistrarCierreCaja
(
    @IdUsuario INT,
    @MontoApertura DECIMAL(12,2),
    @MontoContado DECIMAL(12,2),
    @Observacion VARCHAR(500) = NULL,
    @Resultado BIT OUTPUT,
    @Mensaje VARCHAR(500) OUTPUT,
    @IdCierre INT OUTPUT
)
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    SET @Resultado = 0;
    SET @IdCierre = 0;
    SET @Observacion = NULLIF(LTRIM(RTRIM(@Observacion)), '');

    IF @MontoApertura IS NULL OR @MontoApertura < 0 OR @MontoContado IS NULL OR @MontoContado < 0
    BEGIN
        SET @Mensaje = 'El monto de apertura y el efectivo contado no pueden ser negativos.';
        RETURN;
    END;

    IF LEN(@Observacion) > 250
    BEGIN
        SET @Mensaje = 'La observación no puede superar los 250 caracteres.';
        RETURN;
    END;

    IF NOT EXISTS (SELECT 1 FROM dbo.USUARIO u INNER JOIN dbo.PERMISO p ON p.IdRol = u.IdRol
                   WHERE u.IdUsuario = @IdUsuario AND u.Estado = 1 AND p.NombreMenu = 'menuventas')
    BEGIN
        SET @Mensaje = 'No tiene permiso para cerrar la caja.';
        RETURN;
    END;

    BEGIN TRY
        BEGIN TRANSACTION;

        -- One closing at a time
        DECLARE @lock INT;
        EXEC @lock = sp_getapplock @Resource = 'CIERRE_CAJA', @LockMode = 'Exclusive',
                                   @LockOwner = 'Transaction', @LockTimeout = 10000;
        IF @lock < 0
            RAISERROR('Otro cierre de caja está en curso. Intente nuevamente.', 16, 1);

        INSERT INTO dbo.CIERRE_CAJA (IdUsuario, MontoApertura, VentasEfectivo, CantidadEfectivo, VentasQR, CantidadQR,
                                     MontoEsperado, MontoContado, Diferencia, Observacion)
        VALUES (@IdUsuario, @MontoApertura, 0, 0, 0, 0, 0, @MontoContado, 0, @Observacion);

        SET @IdCierre = SCOPE_IDENTITY();

        -- The figures are read from the rows stamped here, not from a separate query
        UPDATE dbo.VENTA SET IdCierre = @IdCierre WHERE IdCierre IS NULL AND Anulada = 0;

        UPDATE c
        SET c.VentasEfectivo = t.Efectivo,
            c.CantidadEfectivo = t.CantidadEfectivo,
            c.VentasQR = t.QR,
            c.CantidadQR = t.CantidadQR,
            c.MontoEsperado = c.MontoApertura + t.Efectivo,
            c.Diferencia = c.MontoContado - (c.MontoApertura + t.Efectivo)
        FROM dbo.CIERRE_CAJA c
        CROSS JOIN (
            SELECT ISNULL(SUM(CASE WHEN m.Method = 'Efectivo' THEN m.MontoTotal ELSE 0 END), 0) AS Efectivo,
                   ISNULL(SUM(CASE WHEN m.Method = 'Efectivo' THEN 1 ELSE 0 END), 0) AS CantidadEfectivo,
                   ISNULL(SUM(CASE WHEN m.Method = 'QR' THEN m.MontoTotal ELSE 0 END), 0) AS QR,
                   ISNULL(SUM(CASE WHEN m.Method = 'QR' THEN 1 ELSE 0 END), 0) AS CantidadQR
            FROM (SELECT v.MontoTotal,
                         COALESCE(v.MetodoPago, (SELECT TOP 1 p.MetodoPago FROM dbo.PAGO p WHERE p.IdVenta = v.IdVenta)) AS Method
                  FROM dbo.VENTA v WHERE v.IdCierre = @IdCierre) m
        ) t
        WHERE c.IdCierre = @IdCierre;

        COMMIT TRANSACTION;

        SET @Resultado = 1;
        SET @Mensaje = 'Cierre de caja registrado.';
    END TRY
    BEGIN CATCH
        IF XACT_STATE() <> 0
            ROLLBACK TRANSACTION;

        SET @IdCierre = 0;
        SET @Mensaje = ERROR_MESSAGE();
    END CATCH
END;
GO

ALTER PROCEDURE dbo.sp_ReportePago
(
    @fechainicio DATE,
    @fechafin DATE,
    @metodopago VARCHAR(50) = ''
)
AS
BEGIN
    SET NOCOUNT ON;

    SELECT p.IdPago,
           CONVERT(CHAR(10), p.FechaRegistro, 103) AS FechaRegistro,
           p.MetodoPago,
           p.NumeroTransaccion,
           v.TipoDocumento,
           v.NumeroDocumento,
           v.DocumentoCliente,
           v.NombreCliente,
           p.TotalAPagar AS MontoTotal,
           u.NombreCompleto AS UsuarioRegistro,
           CASE WHEN v.Anulada = 1 THEN 'ANULADA' ELSE '' END AS Estado
    FROM dbo.PAGO p
    INNER JOIN dbo.VENTA v ON v.IdVenta = p.IdVenta
    INNER JOIN dbo.USUARIO u ON u.IdUsuario = v.IdUsuario
    WHERE p.FechaRegistro >= @fechainicio
      AND p.FechaRegistro < DATEADD(DAY, 1, @fechafin)
      AND (@metodopago = '' OR p.MetodoPago = @metodopago)
    ORDER BY p.FechaRegistro, p.IdPago;
END;
GO

ALTER PROCEDURE dbo.sp_ReporteVentas
(
    @fechainicio VARCHAR(10),
    @fechafin VARCHAR(10)
)
AS
BEGIN
    SET DATEFORMAT dmy;

    SELECT CONVERT(CHAR(10), v.FechaRegistro, 103) AS FechaRegistro, v.TipoDocumento, v.NumeroDocumento, v.MontoTotal,
           u.NombreCompleto AS UsuarioRegistro,
           v.DocumentoCliente, v.NombreCliente,
           p.Codigo AS CodigoProducto, p.Nombre AS NombreProducto, ca.Descripcion AS Categoria,
           dv.PrecioVenta, dv.Cantidad, dv.SubTotal,
           CASE WHEN v.Anulada = 1 THEN 'ANULADA' ELSE '' END AS Estado
    FROM dbo.VENTA v
    INNER JOIN dbo.USUARIO u ON u.IdUsuario = v.IdUsuario
    INNER JOIN dbo.DETALLE_VENTA dv ON dv.IdVenta = v.IdVenta
    INNER JOIN dbo.PRODUCTO p ON p.IdProducto = dv.IdProducto
    INNER JOIN dbo.CATEGORIA ca ON ca.IdCategoria = p.IdCategoria
    WHERE CONVERT(DATE, v.FechaRegistro) BETWEEN @fechainicio AND @fechafin;
END;
GO

PRINT 'Patch 005 applied.';
GO
