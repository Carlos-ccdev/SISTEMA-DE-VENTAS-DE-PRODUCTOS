-- Password hashes and database-assigned sale numbers.
-- Run after 001-003, after taking a backup: sqlcmd -I -f 65001 -b -d DBSISTEMA -i 004_security_and_numbering.sql
-- Safe to run again. Compatible with SQL Server 2014. Running 001 again afterwards requires running this one again.
SET ANSI_NULLS ON;
SET QUOTED_IDENTIFIER ON;
SET XACT_ABORT ON;
GO

-- Room for PBKDF2 hashes. Existing values are kept; the application hashes them on login.
IF COL_LENGTH('dbo.USUARIO', 'Clave') < 200
    ALTER TABLE dbo.USUARIO ALTER COLUMN Clave VARCHAR(200) NULL;
GO

-- Existing duplicates must be reviewed by a person, so the script stops here if there are any.
IF EXISTS (SELECT NumeroDocumento FROM dbo.VENTA GROUP BY NumeroDocumento HAVING COUNT(*) > 1)
    RAISERROR('VENTA has duplicate NumeroDocumento values. Resolve them before running this script.', 16, 1);
ELSE IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'UX_VENTA_NumeroDocumento' AND object_id = OBJECT_ID('dbo.VENTA'))
    CREATE UNIQUE INDEX UX_VENTA_NumeroDocumento ON dbo.VENTA (NumeroDocumento);
GO

-- A one-row counter instead of a SEQUENCE: a rejected sale rolls its number back, leaving no gaps.
IF OBJECT_ID('dbo.CORRELATIVO_VENTA', 'U') IS NULL
    CREATE TABLE dbo.CORRELATIVO_VENTA
    (
        Id TINYINT NOT NULL CONSTRAINT PK_CORRELATIVO_VENTA PRIMARY KEY CONSTRAINT CK_CORRELATIVO_VENTA CHECK (Id = 1),
        Ultimo INT NOT NULL
    );
GO

IF NOT EXISTS (SELECT 1 FROM dbo.CORRELATIVO_VENTA)
    INSERT INTO dbo.CORRELATIVO_VENTA (Id, Ultimo) VALUES (1, 0);

UPDATE c
SET c.Ultimo = v.Maximo
FROM dbo.CORRELATIVO_VENTA c
CROSS JOIN (SELECT MAX(TRY_CONVERT(INT, NumeroDocumento)) AS Maximo FROM dbo.VENTA) v
WHERE v.Maximo > c.Ultimo;
GO

ALTER PROCEDURE [dbo].[usp_RegistrarVenta]
(
    @IdUsuario INT,
    @TipoDocumento VARCHAR(50),
    @NumeroDocumento VARCHAR(50) = NULL OUTPUT,  -- assigned here; any incoming value is ignored
    @DocumentoCliente VARCHAR(50),
    @NombreCliente VARCHAR(200),
    @MontoPago DECIMAL(18,2),
    @MontoCambio DECIMAL(18,2),
    @MontoTotal DECIMAL(18,2),
    @MetodoPago VARCHAR(50),
    @DetalleVenta [EDetalle_Venta] READONLY,
    @Resultado BIT OUTPUT,
    @Mensaje VARCHAR(500) OUTPUT,
    @IdVenta INT OUTPUT,
    @NumeroTransaccion VARCHAR(50) = NULL
)
AS
BEGIN
    SET NOCOUNT ON;

    SET @NumeroDocumento = NULL;
    SET @NumeroTransaccion = NULLIF(LTRIM(RTRIM(@NumeroTransaccion)), '');

    IF @MetodoPago = 'QR' AND @NumeroTransaccion IS NULL
    BEGIN
        SET @Resultado = 0;
        SET @Mensaje = 'El pago QR requiere el número de transacción.';
        RETURN;
    END;

    IF @MetodoPago = 'QR' AND EXISTS (SELECT 1 FROM PAGO WHERE NumeroTransaccion = @NumeroTransaccion)
    BEGIN
        SET @Resultado = 0;
        SET @Mensaje = 'Ese número de transacción ya fue registrado en otra venta.';
        RETURN;
    END;

    BEGIN TRY

        DECLARE @NuevoIdVenta INT = 0;
        DECLARE @Correlativo INT;
        SET @Resultado = 1;
        SET @Mensaje = '';

        BEGIN TRANSACTION registro;

        IF NOT EXISTS (SELECT 1 FROM @DetalleVenta)
        BEGIN
            SET @Resultado = 0;
            SET @Mensaje = 'La venta no tiene productos en el detalle.';
            ROLLBACK TRANSACTION registro;
            RETURN;
        END;

        -- The counter row stays locked until commit, so concurrent tills wait for their own number
        UPDATE dbo.CORRELATIVO_VENTA SET @Correlativo = Ultimo = Ultimo + 1 WHERE Id = 1;

        IF @Correlativo IS NULL
            RAISERROR('No se pudo generar el número de documento.', 16, 1);

        SET @NumeroDocumento = CASE WHEN @Correlativo < 100000
                                    THEN RIGHT('0000' + CONVERT(VARCHAR(10), @Correlativo), 5)
                                    ELSE CONVERT(VARCHAR(10), @Correlativo) END;

        IF EXISTS (
            SELECT 1
            FROM @DetalleVenta dv
            INNER JOIN PRODUCTO p ON p.IdProducto = dv.IdProducto
            WHERE p.Stock < dv.Cantidad
        )
        BEGIN
            SET @Resultado = 0;
            SET @Mensaje = 'Uno o más productos no tienen stock suficiente.';
            ROLLBACK TRANSACTION registro;
            RETURN;
        END;

        INSERT INTO VENTA(IdUsuario, TipoDocumento, NumeroDocumento, DocumentoCliente, NombreCliente,
                          MontoPago, MontoCambio, MontoTotal, MetodoPago, FechaRegistro)
        VALUES(@IdUsuario, @TipoDocumento, @NumeroDocumento, @DocumentoCliente, @NombreCliente,
               @MontoPago, @MontoCambio, @MontoTotal, @MetodoPago, GETDATE());

        SET @NuevoIdVenta = SCOPE_IDENTITY();
        SET @IdVenta = @NuevoIdVenta;

        -- The payment row is created by trg_InsertPagoOnVenta
        IF @MetodoPago = 'QR'
            UPDATE PAGO SET NumeroTransaccion = @NumeroTransaccion WHERE IdVenta = @NuevoIdVenta;

        INSERT INTO DETALLE_VENTA(IdVenta, IdProducto, PrecioVenta, Cantidad, SubTotal)
        SELECT @NuevoIdVenta, IdProducto, PrecioVenta, Cantidad, SubTotal
        FROM @DetalleVenta;

        UPDATE p
        SET p.Stock = p.Stock - dv.Cantidad
        FROM PRODUCTO p
        INNER JOIN @DetalleVenta dv ON dv.IdProducto = p.IdProducto;

        COMMIT TRANSACTION registro;

        SET @Mensaje = 'Venta registrada correctamente.';

    END TRY
    BEGIN CATCH

        SET @Resultado = 0;
        SET @Mensaje = ERROR_MESSAGE();

        IF @@TRANCOUNT > 0
            ROLLBACK TRANSACTION;

    END CATCH
END;
GO
