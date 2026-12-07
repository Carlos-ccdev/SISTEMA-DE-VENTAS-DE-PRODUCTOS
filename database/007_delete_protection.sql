-- Deletion protection: records with history are not deleted, and new sales are linked to their client.
-- Run after 001-006, after taking a backup: sqlcmd -I -f 65001 -b -d DBSISTEMA -i 007_delete_protection.sql
-- Safe to run again. Compatible with SQL Server 2014. Existing rows are not changed.
SET ANSI_NULLS ON;
SET QUOTED_IDENTIFIER ON;
GO

IF OBJECT_ID('dbo.usp_RegistrarVenta', 'P') IS NULL
    EXEC('CREATE PROCEDURE dbo.usp_RegistrarVenta AS RETURN;');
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

        -- The client is linked only on an unambiguous match, so that it cannot be deleted later
        DECLARE @Document VARCHAR(50) = LTRIM(RTRIM(ISNULL(@DocumentoCliente, '')));
        DECLARE @Name VARCHAR(200) = LTRIM(RTRIM(ISNULL(@NombreCliente, '')));
        DECLARE @IdCliente INT;

        SELECT @IdCliente = CASE WHEN COUNT(*) = 1 THEN MIN(IdCliente) END
        FROM CLIENTE
        WHERE (@Document <> '' AND LTRIM(RTRIM(Documento)) = @Document)
           OR (@Document = '' AND @Name NOT IN ('', 'Cliente general')
               AND LTRIM(RTRIM(ISNULL(Documento, ''))) = '' AND LTRIM(RTRIM(NombreCompleto)) = @Name);

        INSERT INTO VENTA(IdUsuario, TipoDocumento, NumeroDocumento, DocumentoCliente, NombreCliente,
                          MontoPago, MontoCambio, MontoTotal, MetodoPago, FechaRegistro, IdCliente)
        VALUES(@IdUsuario, @TipoDocumento, @NumeroDocumento, @DocumentoCliente, @NombreCliente,
               @MontoPago, @MontoCambio, @MontoTotal, @MetodoPago, GETDATE(), @IdCliente);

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

IF OBJECT_ID('dbo.sp_EliminarCategoria', 'P') IS NULL
    EXEC('CREATE PROCEDURE dbo.sp_EliminarCategoria AS RETURN;');
GO

ALTER PROCEDURE dbo.sp_EliminarCategoria
(
    @IdCategoria INT,
    @Resultado BIT OUTPUT,
    @Mensaje VARCHAR(500) OUTPUT
)
AS
BEGIN
    SET @Resultado = 0;

    IF EXISTS (SELECT 1 FROM dbo.PRODUCTO WHERE IdCategoria = @IdCategoria)
    BEGIN
        SET @Mensaje = 'No se puede eliminar la categoría porque tiene productos. Puede marcarla como No Activo.';
        RETURN;
    END;

    DELETE FROM dbo.CATEGORIA WHERE IdCategoria = @IdCategoria;
    SET @Resultado = 1;
END;
GO

IF OBJECT_ID('dbo.sp_EliminarProveedor', 'P') IS NULL
    EXEC('CREATE PROCEDURE dbo.sp_EliminarProveedor AS RETURN;');
GO

ALTER PROCEDURE dbo.sp_EliminarProveedor
(
    @IdProveedor INT,
    @Resultado BIT OUTPUT,
    @Mensaje VARCHAR(500) OUTPUT
)
AS
BEGIN
    SET @Resultado = 0;

    -- Voided purchases count too: they are part of the history
    IF EXISTS (SELECT 1 FROM dbo.COMPRA WHERE IdProveedor = @IdProveedor)
    BEGIN
        SET @Mensaje = 'No se puede eliminar el proveedor porque tiene compras registradas. Puede marcarlo como No Activo.';
        RETURN;
    END;

    DELETE FROM dbo.PROVEEDOR WHERE IdProveedor = @IdProveedor;
    SET @Resultado = 1;
END;
GO

IF OBJECT_ID('dbo.SP_EliminarProducto', 'P') IS NULL
    EXEC('CREATE PROCEDURE dbo.SP_EliminarProducto AS RETURN;');
GO

ALTER PROCEDURE dbo.SP_EliminarProducto
(
    @IdProducto INT,
    @Respuesta INT OUTPUT,
    @Mensaje VARCHAR(500) OUTPUT
)
AS
BEGIN
    SET NOCOUNT ON;
    SET @Respuesta = 0;
    SET @Mensaje = '';

    IF NOT EXISTS (SELECT 1 FROM dbo.PRODUCTO WHERE IdProducto = @IdProducto)
    BEGIN
        SET @Mensaje = 'El producto no existe.';
        RETURN;
    END;

    -- Voided movements count too: they are part of the history
    IF EXISTS (SELECT 1 FROM dbo.DETALLE_COMPRA WHERE IdProducto = @IdProducto)
       OR EXISTS (SELECT 1 FROM dbo.DETALLE_VENTA WHERE IdProducto = @IdProducto)
    BEGIN
        SET @Mensaje = 'No se puede eliminar el producto porque tiene compras o ventas registradas. Puede marcarlo como No Activo.';
        RETURN;
    END;

    IF EXISTS (SELECT 1 FROM dbo.PRODUCTO WHERE IdProducto = @IdProducto AND Stock > 0)
    BEGIN
        SET @Mensaje = 'No se puede eliminar el producto porque tiene stock. Puede marcarlo como No Activo.';
        RETURN;
    END;

    BEGIN TRY
        DELETE FROM dbo.PRODUCTO WHERE IdProducto = @IdProducto;

        SET @Respuesta = 1;
        SET @Mensaje = 'Producto eliminado correctamente.';
    END TRY
    BEGIN CATCH
        SET @Mensaje = ERROR_MESSAGE();
    END CATCH
END;
GO

IF OBJECT_ID('dbo.sp_EliminarCliente', 'P') IS NULL
    EXEC('CREATE PROCEDURE dbo.sp_EliminarCliente AS RETURN;');
GO

ALTER PROCEDURE dbo.sp_EliminarCliente
(
    @IdCliente INT,
    @Resultado INT OUTPUT,
    @Mensaje NVARCHAR(500) OUTPUT
)
AS
BEGIN
    SET NOCOUNT ON;
    SET @Resultado = 0;

    IF NOT EXISTS (SELECT 1 FROM dbo.CLIENTE WHERE IdCliente = @IdCliente)
    BEGIN
        SET @Mensaje = 'El cliente no existe.';
        RETURN;
    END;

    -- Sales without IdCliente keep the client only as text: match the document, or the name
    -- when the sale has no document. "Cliente general" is not a registered person.
    IF EXISTS (SELECT 1 FROM dbo.VENTA WHERE IdCliente = @IdCliente)
       OR EXISTS (
            SELECT 1
            FROM dbo.CLIENTE c
            CROSS JOIN dbo.VENTA v
            LEFT JOIN dbo.PAGO p ON p.IdVenta = v.IdVenta
            CROSS APPLY (VALUES
                (LTRIM(RTRIM(ISNULL(v.DocumentoCliente, ''))), LTRIM(RTRIM(ISNULL(v.NombreCliente, '')))),
                (LTRIM(RTRIM(ISNULL(p.DocumentoCliente, ''))), LTRIM(RTRIM(ISNULL(p.NombreCliente, ''))))
            ) s (Document, Name)
            WHERE c.IdCliente = @IdCliente
              AND v.IdCliente IS NULL
              AND ((s.Document <> '' AND s.Document = LTRIM(RTRIM(c.Documento)))
                   OR (s.Document = '' AND s.Name NOT IN ('', 'Cliente general')
                       AND s.Name = LTRIM(RTRIM(c.NombreCompleto)))))
    BEGIN
        SET @Mensaje = 'No se puede eliminar el cliente porque tiene ventas registradas. Puede marcarlo como No Activo.';
        RETURN;
    END;

    BEGIN TRY
        DELETE FROM dbo.CLIENTE WHERE IdCliente = @IdCliente;

        SET @Resultado = 1;
        SET @Mensaje = 'Cliente eliminado definitivamente.';
    END TRY
    BEGIN CATCH
        SET @Mensaje = ERROR_MESSAGE();
    END CATCH
END;
GO

IF OBJECT_ID('dbo.RolEliminar', 'P') IS NULL
    EXEC('CREATE PROCEDURE dbo.RolEliminar AS RETURN;');
GO

ALTER PROCEDURE dbo.RolEliminar
(
    @IdRol INT,
    @Respuesta BIT OUTPUT,
    @Mensaje VARCHAR(500) OUTPUT
)
AS
BEGIN
    SET NOCOUNT ON;
    SET @Respuesta = 0;
    SET @Mensaje = '';

    IF EXISTS (SELECT 1 FROM dbo.USUARIO WHERE IdRol = @IdRol)
    BEGIN
        SET @Mensaje = 'No se puede eliminar el rol porque tiene usuarios. Cambie primero el rol de esos usuarios.';
        RETURN;
    END;

    -- The permissions are never removed as a side effect
    IF EXISTS (SELECT 1 FROM dbo.PERMISO WHERE IdRol = @IdRol)
    BEGIN
        SET @Mensaje = 'No se puede eliminar el rol porque tiene permisos asignados. Elimine primero sus permisos.';
        RETURN;
    END;

    BEGIN TRY
        DELETE FROM dbo.ROL WHERE IdRol = @IdRol;
        SET @Respuesta = 1;
    END TRY
    BEGIN CATCH
        SET @Mensaje = ERROR_MESSAGE();
    END CATCH
END;
GO

IF OBJECT_ID('dbo.SP_ELIMINARPERMISO', 'P') IS NULL
    EXEC('CREATE PROCEDURE dbo.SP_ELIMINARPERMISO AS RETURN;');
GO

ALTER PROCEDURE dbo.SP_ELIMINARPERMISO
(
    @IdPermiso INT,
    @Respuesta BIT OUTPUT,
    @Mensaje VARCHAR(500) OUTPUT,
    @IdUsuarioActual INT = NULL
)
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;
    SET @Respuesta = 0;
    SET @Mensaje = '';

    BEGIN TRY
        BEGIN TRANSACTION;

        -- Serialized with user deletion, so two sessions cannot remove the last two administrators
        EXEC sp_getapplock @Resource = 'ADMINISTRATOR', @LockMode = 'Exclusive', @LockOwner = 'Transaction';

        DECLARE @IdRol INT, @Menu VARCHAR(100);
        SELECT @IdRol = IdRol, @Menu = NombreMenu FROM dbo.PERMISO WHERE IdPermiso = @IdPermiso;

        IF @@ROWCOUNT = 0
            SET @Mensaje = 'El permiso no existe.';
        -- Administrators are the users with the menuusuarios permission
        ELSE IF @Menu = 'menuusuarios'
             AND NOT EXISTS (SELECT 1 FROM dbo.PERMISO WHERE IdRol = @IdRol AND NombreMenu = 'menuusuarios' AND IdPermiso <> @IdPermiso)
             AND EXISTS (SELECT 1 FROM dbo.USUARIO WHERE IdUsuario = @IdUsuarioActual AND IdRol = @IdRol)
            SET @Mensaje = 'No puede quitar el permiso de administrador de su propio rol.';
        ELSE IF @Menu = 'menuusuarios'
             AND EXISTS (SELECT 1 FROM dbo.USUARIO WHERE IdRol = @IdRol AND Estado = 1)
             AND NOT EXISTS (SELECT 1 FROM dbo.USUARIO u INNER JOIN dbo.PERMISO p ON p.IdRol = u.IdRol
                             WHERE u.Estado = 1 AND p.NombreMenu = 'menuusuarios' AND p.IdPermiso <> @IdPermiso)
            SET @Mensaje = 'No se puede eliminar el permiso porque el sistema quedaría sin administrador.';
        ELSE
        BEGIN
            DELETE FROM dbo.PERMISO WHERE IdPermiso = @IdPermiso;
            SET @Respuesta = 1;
            SET @Mensaje = 'Permiso eliminado correctamente.';
        END;

        COMMIT TRANSACTION;
    END TRY
    BEGIN CATCH
        IF XACT_STATE() <> 0
            ROLLBACK TRANSACTION;

        SET @Respuesta = 0;
        SET @Mensaje = ERROR_MESSAGE();
    END CATCH
END;
GO

IF OBJECT_ID('dbo.SP_ELIMINARUSUARIO', 'P') IS NULL
    EXEC('CREATE PROCEDURE dbo.SP_ELIMINARUSUARIO AS RETURN;');
GO

ALTER PROCEDURE dbo.SP_ELIMINARUSUARIO
(
    @IdUsuario INT,
    @Respuesta BIT OUTPUT,
    @Mensaje VARCHAR(500) OUTPUT,
    @IdUsuarioActual INT = NULL
)
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;
    SET @Respuesta = 0;
    SET @Mensaje = '';

    BEGIN TRY
        BEGIN TRANSACTION;

        -- Serialized with permission deletion, so two sessions cannot remove the last two administrators
        EXEC sp_getapplock @Resource = 'ADMINISTRATOR', @LockMode = 'Exclusive', @LockOwner = 'Transaction';

        IF NOT EXISTS (SELECT 1 FROM dbo.USUARIO WHERE IdUsuario = @IdUsuario)
            SET @Mensaje = 'El usuario especificado no existe.';
        ELSE IF @IdUsuario = @IdUsuarioActual
            SET @Mensaje = 'No puede eliminar su propio usuario.';
        -- Administrators are the users with the menuusuarios permission
        ELSE IF EXISTS (SELECT 1 FROM dbo.USUARIO u INNER JOIN dbo.PERMISO p ON p.IdRol = u.IdRol
                        WHERE u.IdUsuario = @IdUsuario AND u.Estado = 1 AND p.NombreMenu = 'menuusuarios')
             AND NOT EXISTS (SELECT 1 FROM dbo.USUARIO u INNER JOIN dbo.PERMISO p ON p.IdRol = u.IdRol
                             WHERE u.IdUsuario <> @IdUsuario AND u.Estado = 1 AND p.NombreMenu = 'menuusuarios')
            SET @Mensaje = 'No se puede eliminar el último administrador del sistema.';
        ELSE IF EXISTS (SELECT 1 FROM dbo.VENTA WHERE IdUsuario = @IdUsuario OR IdUsuarioAnulacion = @IdUsuario)
             OR EXISTS (SELECT 1 FROM dbo.COMPRA WHERE IdUsuario = @IdUsuario OR IdUsuarioAnulacion = @IdUsuario)
             OR EXISTS (SELECT 1 FROM dbo.CIERRE_CAJA WHERE IdUsuario = @IdUsuario)
            SET @Mensaje = 'No se puede eliminar el usuario porque tiene ventas, compras, anulaciones o cierres de caja registrados. Puede marcarlo como No Activo.';
        ELSE
        BEGIN
            DELETE FROM dbo.USUARIO WHERE IdUsuario = @IdUsuario;
            SET @Respuesta = 1;
            SET @Mensaje = 'Usuario eliminado correctamente.';
        END;

        COMMIT TRANSACTION;
    END TRY
    BEGIN CATCH
        IF XACT_STATE() <> 0
            ROLLBACK TRANSACTION;

        SET @Respuesta = 0;
        SET @Mensaje = ERROR_MESSAGE();
    END CATCH
END;
GO
