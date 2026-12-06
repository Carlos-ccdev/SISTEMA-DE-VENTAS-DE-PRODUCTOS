-- QR payments: sale, stock and payment are saved in one transaction.
-- Run once against DBSISTEMA after taking a backup: sqlcmd -I -f 65001 -b -d DBSISTEMA -i 001_qr_payment.sql
-- Safe to run again. Compatible with SQL Server 2014.
SET ANSI_NULLS ON;
SET QUOTED_IDENTIFIER ON;
GO

IF COL_LENGTH('dbo.PAGO', 'NumeroTransaccion') IS NULL
    ALTER TABLE dbo.PAGO ADD NumeroTransaccion VARCHAR(50) NULL;
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'UX_PAGO_NumeroTransaccion' AND object_id = OBJECT_ID('dbo.PAGO'))
    CREATE UNIQUE INDEX UX_PAGO_NumeroTransaccion ON dbo.PAGO (NumeroTransaccion)
    WHERE NumeroTransaccion IS NOT NULL;
GO

ALTER TRIGGER trg_InsertPagoOnVenta
ON VENTA
AFTER INSERT
AS
BEGIN
    SET NOCOUNT ON;

    INSERT INTO PAGO (IdVenta, MetodoPago, EstadoPago, FechaRegistro, NumeroDocumento, DocumentoCliente, NombreCliente, TotalAPagar)
    SELECT IdVenta, MetodoPago, 1, GETDATE(), NumeroDocumento, DocumentoCliente, NombreCliente, MontoTotal
    FROM INSERTED
    WHERE MetodoPago IN ('Efectivo', 'QR');
END;
GO

ALTER PROCEDURE [dbo].[usp_RegistrarVenta]
(
    @IdUsuario INT,
    @TipoDocumento VARCHAR(50),
    @NumeroDocumento VARCHAR(50),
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
