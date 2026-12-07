-- Sale price edit for administrators, and the administrator guard on user and permission edits.
-- Run after 001-007, after taking a backup: sqlcmd -I -f 65001 -b -d DBSISTEMA -i 008_price_and_admin_guard.sql
-- Safe to run again. Compatible with SQL Server 2014. Existing rows are not changed.
SET ANSI_NULLS ON;
SET QUOTED_IDENTIFIER ON;
GO

IF OBJECT_ID('dbo.usp_CambiarPrecioVenta', 'P') IS NULL
    EXEC('CREATE PROCEDURE dbo.usp_CambiarPrecioVenta AS RETURN;');
GO

ALTER PROCEDURE dbo.usp_CambiarPrecioVenta
(
    @IdProducto INT,
    @PrecioVenta DECIMAL(18,2),
    @IdUsuario INT,
    @Resultado BIT OUTPUT,
    @Mensaje VARCHAR(500) OUTPUT
)
AS
BEGIN
    SET NOCOUNT ON;
    SET @Resultado = 0;
    SET @Mensaje = '';

    -- Administrators are the users with the menuusuarios permission
    IF NOT EXISTS (SELECT 1 FROM dbo.USUARIO u INNER JOIN dbo.PERMISO p ON p.IdRol = u.IdRol
                   WHERE u.IdUsuario = @IdUsuario AND u.Estado = 1 AND p.NombreMenu = 'menuusuarios')
        SET @Mensaje = 'Solo un administrador puede cambiar el precio de venta.';
    ELSE IF @PrecioVenta IS NULL OR @PrecioVenta <= 0
        SET @Mensaje = 'El precio de venta debe ser mayor que cero.';
    ELSE IF @PrecioVenta > 99999999.99
        SET @Mensaje = 'El precio de venta supera el máximo permitido.';
    ELSE
    BEGIN
        -- The purchase price is compared in the update itself, so a purchase registered meanwhile counts
        UPDATE dbo.PRODUCTO SET PrecioVenta = @PrecioVenta
        WHERE IdProducto = @IdProducto AND @PrecioVenta >= ISNULL(PrecioCompra, 0);

        IF @@ROWCOUNT = 1
        BEGIN
            SET @Resultado = 1;
            SET @Mensaje = 'Precio de venta actualizado.';
        END
        ELSE IF EXISTS (SELECT 1 FROM dbo.PRODUCTO WHERE IdProducto = @IdProducto)
            SET @Mensaje = 'El precio de venta no puede ser menor que el precio de compra.';
        ELSE
            SET @Mensaje = 'El producto no existe.';
    END;
END;
GO

IF OBJECT_ID('dbo.SP_EDITARUSUARIO', 'P') IS NULL
    EXEC('CREATE PROCEDURE dbo.SP_EDITARUSUARIO AS RETURN;');
GO

ALTER PROCEDURE [dbo].[SP_EDITARUSUARIO]
(
    @IdUsuario          INT,
    @Documento          VARCHAR(50),
    @NombreCompleto     VARCHAR(100),
    @Correo             VARCHAR(100),
    @Clave              VARCHAR(200),  -- mayor longitud por si se usa hash
    @IdRol              INT,
    @Estado             BIT,
    @Respuesta          BIT OUTPUT,
    @Mensaje            VARCHAR(500) OUTPUT,
    @IdUsuarioActual    INT = NULL
)
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON; -- garantiza rollback si ocurre error grave

    SET @Respuesta = 0;
    SET @Mensaje = '';

    BEGIN TRY
        BEGIN TRANSACTION;

        -- Serialized with the other administrator changes, so two sessions cannot remove the last two administrators
        EXEC sp_getapplock @Resource = 'ADMINISTRATOR', @LockMode = 'Exclusive', @LockOwner = 'Transaction';

        ---------------------------------------
        -- VALIDACIONES DE CAMPOS OBLIGATORIOS
        ---------------------------------------
        IF @IdUsuario IS NULL OR @IdUsuario <= 0
        BEGIN
            SET @Mensaje = 'El Id de usuario no es válido.';
            ROLLBACK TRANSACTION;
            RETURN;
        END

        IF LTRIM(RTRIM(@Documento)) = ''
        BEGIN
            SET @Mensaje = 'El campo Documento es obligatorio.';
            ROLLBACK TRANSACTION;
            RETURN;
        END

        IF LTRIM(RTRIM(@NombreCompleto)) = ''
        BEGIN
            SET @Mensaje = 'El campo Nombre Completo es obligatorio.';
            ROLLBACK TRANSACTION;
            RETURN;
        END

        IF LTRIM(RTRIM(@Correo)) = ''
        BEGIN
            SET @Mensaje = 'El campo Correo es obligatorio.';
            ROLLBACK TRANSACTION;
            RETURN;
        END

        IF LTRIM(RTRIM(@Clave)) = ''
        BEGIN
            SET @Mensaje = 'El campo Clave es obligatorio.';
            ROLLBACK TRANSACTION;
            RETURN;
        END

        ---------------------------------------
        -- VALIDAR FORMATO DE CORREO (BÁSICO)
        ---------------------------------------
        IF @Correo NOT LIKE '_%@_%._%' 
        BEGIN
            SET @Mensaje = 'El formato del correo no es válido.';
            ROLLBACK TRANSACTION;
            RETURN;
        END

        ---------------------------------------
        -- VALIDAR EXISTENCIA DEL USUARIO
        ---------------------------------------
        IF NOT EXISTS (SELECT 1 FROM Usuario WHERE IdUsuario = @IdUsuario)
        BEGIN
            SET @Mensaje = 'El usuario especificado no existe.';
            ROLLBACK TRANSACTION;
            RETURN;
        END

        ---------------------------------------
        -- ADMINISTRATOR GUARD
        ---------------------------------------
        -- Administrators are the users with the menuusuarios permission
        IF EXISTS (SELECT 1 FROM dbo.USUARIO u INNER JOIN dbo.PERMISO p ON p.IdRol = u.IdRol
                   WHERE u.IdUsuario = @IdUsuario AND u.Estado = 1 AND p.NombreMenu = 'menuusuarios')
           AND (ISNULL(@Estado, 0) = 0
                OR NOT EXISTS (SELECT 1 FROM dbo.PERMISO WHERE IdRol = @IdRol AND NombreMenu = 'menuusuarios'))
        BEGIN
            IF @IdUsuario = @IdUsuarioActual
                SET @Mensaje = 'No puede quitar el acceso de administrador a su propio usuario.';
            ELSE IF NOT EXISTS (SELECT 1 FROM dbo.USUARIO u INNER JOIN dbo.PERMISO p ON p.IdRol = u.IdRol
                                WHERE u.IdUsuario <> @IdUsuario AND u.Estado = 1 AND p.NombreMenu = 'menuusuarios')
                SET @Mensaje = 'No se puede desactivar ni cambiar el rol del último administrador del sistema.';

            IF @Mensaje <> ''
            BEGIN
                ROLLBACK TRANSACTION;
                RETURN;
            END
        END

        ---------------------------------------
        -- VALIDAR DUPLICADOS EN DOCUMENTO Y CORREO
        ---------------------------------------
        IF EXISTS (SELECT 1 FROM Usuario WHERE Documento = @Documento AND IdUsuario <> @IdUsuario)
        BEGIN
            SET @Mensaje = 'El documento ya está registrado en otro usuario.';
            ROLLBACK TRANSACTION;
            RETURN;
        END

        IF EXISTS (SELECT 1 FROM Usuario WHERE Correo = @Correo AND IdUsuario <> @IdUsuario)
        BEGIN
            SET @Mensaje = 'El correo ya está registrado en otro usuario.';
            ROLLBACK TRANSACTION;
            RETURN;
        END

        ---------------------------------------
        -- ACTUALIZACIÓN DE USUARIO
        ---------------------------------------
        UPDATE Usuario
        SET
            Documento      = @Documento,
            NombreCompleto = @NombreCompleto,
            Correo         = @Correo,
            Clave          = @Clave,       -- se recomienda almacenar HASH
            IdRol          = @IdRol,
            Estado         = @Estado
        WHERE IdUsuario = @IdUsuario;

        IF @@ROWCOUNT = 0
        BEGIN
            SET @Mensaje = 'No se realizó ninguna actualización (posiblemente datos idénticos).';
            ROLLBACK TRANSACTION;
            RETURN;
        END

        SET @Respuesta = 1;
        SET @Mensaje = 'OK';

        COMMIT TRANSACTION;
    END TRY
    BEGIN CATCH
        IF XACT_STATE() <> 0
            ROLLBACK TRANSACTION;

        DECLARE @ErrorMessage NVARCHAR(4000) = ERROR_MESSAGE();
        DECLARE @ErrorNumber INT = ERROR_NUMBER();

        SET @Mensaje = CONCAT('Error al editar usuario: ', @ErrorMessage, ' (Código ', @ErrorNumber, ')');
        SET @Respuesta = 0;

  
    END CATCH
END
GO

IF OBJECT_ID('dbo.SP_EDITARPERMISO', 'P') IS NULL
    EXEC('CREATE PROCEDURE dbo.SP_EDITARPERMISO AS RETURN;');
GO

ALTER PROCEDURE SP_EDITARPERMISO
    @IdPermiso INT,
    @IdRol INT,
    @NombreMenu VARCHAR(100),
    @Respuesta BIT OUTPUT,
    @Mensaje VARCHAR(500) OUTPUT,
    @IdUsuarioActual INT = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;
    SET @Respuesta = 0;
    SET @Mensaje = '';

    BEGIN TRY
        BEGIN TRANSACTION;

        -- Serialized with the other administrator changes, so two sessions cannot remove the last two administrators
        EXEC sp_getapplock @Resource = 'ADMINISTRATOR', @LockMode = 'Exclusive', @LockOwner = 'Transaction';

        DECLARE @OldIdRol INT, @OldMenu VARCHAR(100), @RemovesAdministrator BIT = 0;
        SELECT @OldIdRol = IdRol, @OldMenu = NombreMenu FROM dbo.PERMISO WHERE IdPermiso = @IdPermiso;

        IF @@ROWCOUNT = 0
            SET @Mensaje = 'No se encontró el permiso';
        -- The old role stops being an administrator role: its only menuusuarios permission goes away
        ELSE IF @OldMenu = 'menuusuarios'
             AND (ISNULL(@NombreMenu, '') <> 'menuusuarios' OR ISNULL(@IdRol, 0) <> ISNULL(@OldIdRol, 0))
             AND NOT EXISTS (SELECT 1 FROM dbo.PERMISO WHERE IdRol = @OldIdRol AND NombreMenu = 'menuusuarios' AND IdPermiso <> @IdPermiso)
            SET @RemovesAdministrator = 1;

        IF @RemovesAdministrator = 1
           AND EXISTS (SELECT 1 FROM dbo.USUARIO WHERE IdUsuario = @IdUsuarioActual AND IdRol = @OldIdRol)
            SET @Mensaje = 'No puede quitar el permiso de administrador de su propio rol.';
        ELSE IF @RemovesAdministrator = 1
             AND EXISTS (SELECT 1 FROM dbo.USUARIO WHERE IdRol = @OldIdRol AND Estado = 1)
             AND NOT EXISTS (SELECT 1 FROM dbo.USUARIO u INNER JOIN dbo.PERMISO p ON p.IdRol = u.IdRol
                             WHERE u.Estado = 1 AND p.NombreMenu = 'menuusuarios' AND p.IdPermiso <> @IdPermiso)
             -- Moving the permission to a role with active users keeps an administrator
             AND NOT EXISTS (SELECT 1 FROM dbo.USUARIO WHERE Estado = 1 AND IdRol = @IdRol AND @NombreMenu = 'menuusuarios')
            SET @Mensaje = 'No se puede cambiar el permiso porque el sistema quedaría sin administrador.';

        IF @Mensaje = ''
        BEGIN
            UPDATE dbo.PERMISO
            SET IdRol = @IdRol,
                NombreMenu = @NombreMenu
            WHERE IdPermiso = @IdPermiso;

            SET @Respuesta = 1;
            SET @Mensaje = 'Permiso actualizado correctamente';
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
