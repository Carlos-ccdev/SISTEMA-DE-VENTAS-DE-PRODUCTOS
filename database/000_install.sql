-- Fresh installation of the whole database, equivalent to the schema after patches 001-008.
-- Do NOT run patches 001-008 afterwards. They are only for upgrading older installations.
-- Run on a clean SQL Server 2014 or later:  sqlcmd -S <server> -E -I -f 65001 -b -i 000_install.sql
-- Stops without changes if DBSISTEMA already contains tables.
-- No users are created: the application asks for the administrator on first start.
SET ANSI_NULLS ON;
SET QUOTED_IDENTIFIER ON;
SET ANSI_PADDING ON;
GO

IF DB_ID(N'DBSISTEMA') IS NULL
    CREATE DATABASE [DBSISTEMA] COLLATE Modern_Spanish_CI_AS;
GO

USE [DBSISTEMA];
GO

-- SET NOEXEC ON skips every following batch, so nothing is touched in the wrong or a used database.
IF DB_NAME() <> N'DBSISTEMA'
BEGIN
    RAISERROR('Could not switch to database DBSISTEMA. Nothing was installed.', 16, 1);
    SET NOEXEC ON;
END
ELSE IF EXISTS (SELECT 1 FROM sys.tables WHERE is_ms_shipped = 0)
BEGIN
    RAISERROR('DBSISTEMA already contains tables. Nothing was installed.', 16, 1);
    SET NOEXEC ON;
END;
GO

---------------------------------------------------------------- Tables

CREATE TABLE dbo.ROL
(
    IdRol INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_ROL PRIMARY KEY,
    Descripcion VARCHAR(50) NULL,
    FechaRegistro DATETIME NULL DEFAULT (GETDATE())
);

CREATE TABLE dbo.PERMISO
(
    IdPermiso INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_PERMISO PRIMARY KEY,
    IdRol INT NULL CONSTRAINT FK_PERMISO_ROL REFERENCES dbo.ROL (IdRol),
    NombreMenu VARCHAR(100) NULL,
    FechaRegistro DATETIME NULL DEFAULT (GETDATE())
);

CREATE TABLE dbo.NEGOCIO
(
    IdNegocio INT NOT NULL CONSTRAINT PK_NEGOCIO PRIMARY KEY,
    Nombre VARCHAR(60) NULL,
    RUC VARCHAR(60) NULL,
    Direccion VARCHAR(150) NULL,
    Logo VARBINARY(MAX) NULL,
    ImagenQR VARBINARY(MAX) NULL
);

CREATE TABLE dbo.USUARIO
(
    IdUsuario INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_USUARIO PRIMARY KEY,
    Documento VARCHAR(50) NULL,
    NombreCompleto VARCHAR(50) NULL,
    Correo VARCHAR(50) NULL CONSTRAINT UQ_USUARIO_Correo UNIQUE,
    Clave VARCHAR(200) NULL,
    IdRol INT NULL CONSTRAINT FK_USUARIO_ROL REFERENCES dbo.ROL (IdRol),
    Estado BIT NULL,
    FechaRegistro DATETIME NULL DEFAULT (GETDATE()),
    IdNegocio INT NULL CONSTRAINT FK_USUARIO_NEGOCIO REFERENCES dbo.NEGOCIO (IdNegocio)
);

CREATE TABLE dbo.CATEGORIA
(
    IdCategoria INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_CATEGORIA PRIMARY KEY,
    Descripcion VARCHAR(100) NULL,
    Estado BIT NULL,
    FechaRegistro DATETIME NULL DEFAULT (GETDATE())
);

CREATE TABLE dbo.PRODUCTO
(
    IdProducto INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_PRODUCTO PRIMARY KEY,
    Codigo VARCHAR(50) NULL,
    Nombre VARCHAR(50) NULL,
    Descripcion VARCHAR(50) NULL,
    IdCategoria INT NULL CONSTRAINT FK_PRODUCTO_CATEGORIA REFERENCES dbo.CATEGORIA (IdCategoria),
    Stock INT NOT NULL DEFAULT ((0)) CONSTRAINT CK_Producto_Stock CHECK (Stock >= 0),
    PrecioCompra DECIMAL(10,2) NULL DEFAULT ((0)),
    PrecioVenta DECIMAL(10,2) NULL DEFAULT ((0)),
    Estado BIT NULL,
    FechaRegistro DATETIME NULL DEFAULT (GETDATE())
);

CREATE TABLE dbo.CLIENTE
(
    IdCliente INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_CLIENTE PRIMARY KEY,
    Documento VARCHAR(50) NULL,
    NombreCompleto VARCHAR(50) NULL,
    Correo VARCHAR(50) NULL,
    Telefono VARCHAR(50) NULL,
    Estado BIT NULL,
    FechaRegistro DATETIME NULL DEFAULT (GETDATE())
);

CREATE TABLE dbo.PROVEEDOR
(
    IdProveedor INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_PROVEEDOR PRIMARY KEY,
    Documento VARCHAR(50) NULL,
    RazonSocial VARCHAR(50) NULL,
    Correo VARCHAR(50) NULL,
    Telefono VARCHAR(50) NULL,
    Estado BIT NULL,
    FechaRegistro DATETIME NULL DEFAULT (GETDATE())
);

CREATE TABLE dbo.COMPRA
(
    IdCompra INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_COMPRA PRIMARY KEY,
    IdUsuario INT NULL CONSTRAINT FK_COMPRA_USUARIO REFERENCES dbo.USUARIO (IdUsuario),
    IdProveedor INT NULL CONSTRAINT FK_COMPRA_PROVEEDOR REFERENCES dbo.PROVEEDOR (IdProveedor),
    TipoDocumento VARCHAR(50) NULL,
    NumeroDocumento VARCHAR(50) NULL,
    MontoTotal DECIMAL(10,2) NULL,
    FechaRegistro DATETIME NULL DEFAULT (GETDATE()),
    Anulada BIT NOT NULL CONSTRAINT DF_COMPRA_Anulada DEFAULT (0),
    FechaAnulacion DATETIME NULL,
    IdUsuarioAnulacion INT NULL CONSTRAINT FK_COMPRA_USUARIO_ANULACION REFERENCES dbo.USUARIO (IdUsuario),
    MotivoAnulacion VARCHAR(250) NULL
);

CREATE TABLE dbo.DETALLE_COMPRA
(
    IdDetalleCompra INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_DETALLE_COMPRA PRIMARY KEY,
    IdCompra INT NULL CONSTRAINT FK_DETALLE_COMPRA_COMPRA REFERENCES dbo.COMPRA (IdCompra),
    IdProducto INT NULL CONSTRAINT FK_DETALLE_COMPRA_PRODUCTO REFERENCES dbo.PRODUCTO (IdProducto),
    PrecioCompra DECIMAL(10,2) NULL DEFAULT ((0)),
    PrecioVenta DECIMAL(10,2) NULL DEFAULT ((0)),
    Cantidad INT NULL,
    MontoTotal DECIMAL(10,2) NULL,
    FechaRegistro DATETIME NULL DEFAULT (GETDATE())
);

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

CREATE TABLE dbo.VENTA
(
    IdVenta INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_VENTA PRIMARY KEY,
    IdUsuario INT NULL CONSTRAINT FK_VENTA_USUARIO REFERENCES dbo.USUARIO (IdUsuario),
    TipoDocumento VARCHAR(50) NULL,
    NumeroDocumento VARCHAR(50) NULL,
    DocumentoCliente VARCHAR(50) NULL,
    NombreCliente VARCHAR(100) NULL,
    MontoPago DECIMAL(10,2) NULL,
    MontoCambio DECIMAL(10,2) NULL,
    MontoTotal DECIMAL(10,2) NULL,
    FechaRegistro DATETIME NULL DEFAULT (GETDATE()),
    IdCliente INT NULL CONSTRAINT FK_VENTA_CLIENTE REFERENCES dbo.CLIENTE (IdCliente),
    MetodoPago VARCHAR(50) NULL,
    Anulada BIT NOT NULL CONSTRAINT DF_VENTA_Anulada DEFAULT (0),
    FechaAnulacion DATETIME NULL,
    IdUsuarioAnulacion INT NULL CONSTRAINT FK_VENTA_USUARIO_ANULACION REFERENCES dbo.USUARIO (IdUsuario),
    MotivoAnulacion VARCHAR(250) NULL,
    -- NULL means the sale is not part of any cash closing yet
    IdCierre INT NULL CONSTRAINT FK_VENTA_CIERRE_CAJA REFERENCES dbo.CIERRE_CAJA (IdCierre)
);

CREATE TABLE dbo.DETALLE_VENTA
(
    IdDetalleVenta INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_DETALLE_VENTA PRIMARY KEY,
    IdVenta INT NULL CONSTRAINT FK_DETALLE_VENTA_VENTA REFERENCES dbo.VENTA (IdVenta),
    IdProducto INT NULL CONSTRAINT FK_DETALLE_VENTA_PRODUCTO REFERENCES dbo.PRODUCTO (IdProducto),
    PrecioVenta DECIMAL(10,2) NULL,
    Cantidad INT NULL,
    SubTotal DECIMAL(10,2) NULL,
    FechaRegistro DATETIME NULL DEFAULT (GETDATE())
);

CREATE TABLE dbo.PAGO
(
    IdPago INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_PAGO PRIMARY KEY,
    IdVenta INT NOT NULL CONSTRAINT FK_PAGO_VENTA REFERENCES dbo.VENTA (IdVenta),
    MetodoPago VARCHAR(50) NOT NULL,
    ComprobanteQR VARBINARY(MAX) NULL,
    EstadoPago BIT NULL,
    FechaRegistro DATETIME NULL DEFAULT (GETDATE()),
    NumeroDocumento VARCHAR(50) NULL,
    DocumentoCliente VARCHAR(50) NULL,
    NombreCliente VARCHAR(100) NULL,
    TotalAPagar DECIMAL(10,2) NULL,
    NumeroTransaccion VARCHAR(50) NULL
);

CREATE TABLE dbo.DETALLE_PAGO
(
    IdDetallePago INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_DETALLE_PAGO PRIMARY KEY,
    IdPago INT NOT NULL CONSTRAINT FK_DETALLE_PAGO_PAGO REFERENCES dbo.PAGO (IdPago),
    Descripcion VARCHAR(100) NULL,
    Monto DECIMAL(10,2) NULL,
    FechaRegistro DATETIME NULL DEFAULT (GETDATE())
);

-- One-row counter for sale numbers
CREATE TABLE dbo.CORRELATIVO_VENTA
(
    Id TINYINT NOT NULL CONSTRAINT PK_CORRELATIVO_VENTA PRIMARY KEY CONSTRAINT CK_CORRELATIVO_VENTA CHECK (Id = 1),
    Ultimo INT NOT NULL
);
GO

CREATE UNIQUE INDEX UX_PAGO_NumeroTransaccion ON dbo.PAGO (NumeroTransaccion) WHERE NumeroTransaccion IS NOT NULL;
CREATE UNIQUE INDEX UX_VENTA_NumeroDocumento ON dbo.VENTA (NumeroDocumento);
GO

---------------------------------------------------------------- Sequence and table types

CREATE SEQUENCE dbo.SeqCompra AS INT START WITH 1 INCREMENT BY 1;
GO

CREATE TYPE dbo.EDetalle_Compra AS TABLE
(
    IdProducto INT NULL,
    PrecioCompra DECIMAL(18,2) NULL,
    PrecioVenta DECIMAL(18,2) NULL,
    Cantidad INT NULL,
    MontoTotal DECIMAL(18,2) NULL
);
GO

CREATE TYPE dbo.EDetalle_Venta AS TABLE
(
    IdProducto INT NULL,
    PrecioVenta DECIMAL(18,2) NULL,
    Cantidad INT NULL,
    SubTotal DECIMAL(18,2) NULL
);
GO

---------------------------------------------------------------- Trigger and stored procedures
GO

CREATE TRIGGER trg_InsertPagoOnVenta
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

CREATE PROC [dbo].[RolEditar](
    @IdRol int,
    @Descripcion varchar(50),
    @Respuesta bit output,
    @Mensaje varchar(500) output
)
AS
BEGIN
    SET @Respuesta = 0
    SET @Mensaje = ''

    IF NOT EXISTS(SELECT * FROM Rol WHERE Descripcion = @Descripcion AND @IdRol != Idrol)
    BEGIN
        UPDATE Rol 
        SET Descripcion = @Descripcion
        WHERE Idrol = @IdRol

        SET @Respuesta = 1
    END
    ELSE
    BEGIN
        SET @Mensaje = 'No se puede repetir la descripción del rol.'
    END
END

GO

CREATE PROCEDURE dbo.RolEliminar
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
CREATE PROC [dbo].[RolRegistrar](
    @Descripcion varchar(50),
    @IdRolResultado int output,
    @Mensaje varchar(500) output
)
AS
BEGIN
    SET @IdRolResultado = 0
    SET @Mensaje = ''

    IF NOT EXISTS(SELECT * FROM Rol WHERE Descripcion = @Descripcion)
    BEGIN
        INSERT INTO Rol(Descripcion) 
        VALUES(@Descripcion)

        SET @IdRolResultado = SCOPE_IDENTITY()
    END
    ELSE
    BEGIN
        SET @Mensaje = 'No se puede repetir la descripción del rol.'
    END
END
GO

Create procedure sp_EditarCategoria(
@IdCategoria int,
@Descripcion varchar(50),
@Estado bit,
@Resultado bit output,
@Mensaje varchar(500) output
)
as
begin
	SET @Resultado = 1
	IF NOT EXISTS (SELECT * FROM CATEGORIA WHERE Descripcion =@Descripcion and IdCategoria != @IdCategoria)
		update CATEGORIA set
		Descripcion = @Descripcion,
		Estado = @Estado
		where IdCategoria = @IdCategoria
	ELSE
	begin
		SET @Resultado = 0
		set @Mensaje = 'No se puede repetir la descripcion de una categoria'
	end

end


GO
CREATE PROCEDURE SP_EDITARPERMISO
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


CREATE PROCEDURE [dbo].[SP_EDITARUSUARIO]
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

CREATE PROCEDURE dbo.sp_EliminarCategoria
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
CREATE PROCEDURE dbo.sp_EliminarCliente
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

CREATE PROCEDURE dbo.SP_ELIMINARPERMISO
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

CREATE PROCEDURE dbo.SP_EliminarProducto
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

CREATE PROCEDURE dbo.sp_EliminarProveedor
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

CREATE PROCEDURE dbo.SP_ELIMINARUSUARIO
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
CREATE PROC [dbo].[sp_ModificarCliente]
(
    @IdCliente INT,
    @Documento NVARCHAR(50),
    @NombreCompleto NVARCHAR(100),
    @Correo NVARCHAR(100),
    @Telefono NVARCHAR(20),
    @Estado BIT,
    @Resultado INT OUTPUT,
    @Mensaje NVARCHAR(500) OUTPUT
)
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    BEGIN TRY
        BEGIN TRAN;

        -- Verificar existencia del cliente
        IF NOT EXISTS (SELECT 1 FROM CLIENTE WHERE IdCliente = @IdCliente)
        BEGIN
            SET @Resultado = 0;
            SET @Mensaje = 'El cliente no existe.';
        END
        ELSE IF EXISTS (SELECT 1 FROM CLIENTE WHERE Documento = @Documento AND IdCliente != @IdCliente)
        BEGIN
            SET @Resultado = 0;
            SET @Mensaje = 'El número de documento ya está registrado por otro cliente.';
        END
        ELSE IF EXISTS (SELECT 1 FROM CLIENTE WHERE Correo = @Correo AND IdCliente != @IdCliente)
        BEGIN
            SET @Resultado = 0;
            SET @Mensaje = 'El correo electrónico ya está registrado por otro cliente.';
        END
        ELSE
        BEGIN
            UPDATE CLIENTE
            SET Documento = @Documento,
                NombreCompleto = @NombreCompleto,
                Correo = @Correo,
                Telefono = @Telefono,
                Estado = @Estado
            WHERE IdCliente = @IdCliente;

            SET @Resultado = 1;
            SET @Mensaje = 'Cliente modificado correctamente.';
        END

        COMMIT TRAN;
    END TRY
    BEGIN CATCH
        ROLLBACK TRAN;
        SET @Resultado = 0;
        SET @Mensaje = ERROR_MESSAGE();
    END CATCH
END

GO

CREATE PROC [dbo].[sp_ModificarProducto](
    @IdProducto INT,
    @Codigo VARCHAR(20),
    @Nombre VARCHAR(30),
    @Descripcion VARCHAR(30),
    @IdCategoria INT,
    @Estado BIT,
    @Resultado INT OUTPUT,
    @Mensaje VARCHAR(500) OUTPUT
)
AS
BEGIN
    SET NOCOUNT ON;
    SET @Resultado = 0;
    SET @Mensaje = '';

    -- Validar que el producto exista
    IF NOT EXISTS(SELECT 1 FROM PRODUCTO WHERE IdProducto = @IdProducto)
    BEGIN
        SET @Mensaje = 'El producto no existe';
        RETURN;
    END

    -- Validar campos obligatorios
    IF (LTRIM(RTRIM(@Codigo)) = '' OR LTRIM(RTRIM(@Nombre)) = '' OR LTRIM(RTRIM(@Descripcion)) = '')
    BEGIN
        SET @Mensaje = 'Todos los campos son obligatorios';
        RETURN;
    END

    -- Validar categoría existente
    IF NOT EXISTS(SELECT 1 FROM CATEGORIA WHERE IdCategoria = @IdCategoria)
    BEGIN
        SET @Mensaje = 'La categoría no existe';
        RETURN;
    END

    -- Validar código único (excepto en el mismo producto)
    IF EXISTS(SELECT 1 FROM PRODUCTO WHERE Codigo = @Codigo AND IdProducto <> @IdProducto)
    BEGIN
        SET @Mensaje = 'Ya existe otro producto con el mismo código';
        RETURN;
    END

    BEGIN TRY
        UPDATE PRODUCTO
        SET Codigo = @Codigo,
            Nombre = @Nombre,
            Descripcion = @Descripcion,
            IdCategoria = @IdCategoria,
            Estado = @Estado
        WHERE IdProducto = @IdProducto;

        SET @Resultado = 1;
        SET @Mensaje = 'Producto actualizado correctamente';
    END TRY
    BEGIN CATCH
        SET @Mensaje = ERROR_MESSAGE();
        SET @Resultado = 0;
    END CATCH
END

GO

create PROC sp_ModificarProveedor(
@IdProveedor int,
@Documento varchar(50),
@RazonSocial varchar(50),
@Correo varchar(50),
@Telefono varchar(50),
@Estado bit,
@Resultado bit output,
@Mensaje varchar(500) output
)as
begin
	SET @Resultado = 1
	DECLARE @IDPERSONA INT 
	IF NOT EXISTS (SELECT * FROM PROVEEDOR WHERE Documento = @Documento and IdProveedor != @IdProveedor)
	begin
		update PROVEEDOR set
		Documento = @Documento,
		RazonSocial = @RazonSocial,
		Correo = @Correo,
		Telefono = @Telefono,
		Estado = @Estado
		where IdProveedor = @IdProveedor
	end
	else
	begin
		SET @Resultado = 0
		set @Mensaje = 'El numero de documento ya existe'
	end
end



GO

create PROC SP_RegistrarCategoria(
@Descripcion varchar(50),
@Estado bit,
@Resultado int output,
@Mensaje varchar(500) output
)as
begin
	SET @Resultado = 0
	IF NOT EXISTS (SELECT * FROM CATEGORIA WHERE Descripcion = @Descripcion)
	begin
		insert into CATEGORIA(Descripcion,Estado) values (@Descripcion,@Estado)
		set @Resultado = SCOPE_IDENTITY()
	end
	ELSE
		set @Mensaje = 'No se puede repetir la descripcion de una categoria'
	
end



GO
CREATE PROC [dbo].[sp_RegistrarCliente]
(
    @Documento NVARCHAR(50),
    @NombreCompleto NVARCHAR(100),
    @Correo NVARCHAR(100),
    @Telefono NVARCHAR(20),
    @Estado BIT,
    @Resultado INT OUTPUT,
    @Mensaje NVARCHAR(500) OUTPUT
)
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    BEGIN TRY
        BEGIN TRAN;

        IF EXISTS (SELECT 1 FROM CLIENTE WHERE Documento = @Documento)
        BEGIN
            SET @Resultado = 0;
            SET @Mensaje = 'El número de documento ya existe.';
        END
        ELSE IF EXISTS (SELECT 1 FROM CLIENTE WHERE Correo = @Correo)
        BEGIN
            SET @Resultado = 0;
            SET @Mensaje = 'El correo electrónico ya está registrado.';
        END
        ELSE
        BEGIN
            INSERT INTO CLIENTE (Documento, NombreCompleto, Correo, Telefono, Estado, FechaRegistro)
            VALUES (@Documento, @NombreCompleto, @Correo, @Telefono, @Estado, GETDATE());

            SET @Resultado = SCOPE_IDENTITY();
            SET @Mensaje = 'Cliente registrado correctamente.';
        END

        COMMIT TRAN;
    END TRY
    BEGIN CATCH
        ROLLBACK TRAN;
        SET @Resultado = 0;
        SET @Mensaje = ERROR_MESSAGE();
    END CATCH
END

GO
CREATE PROCEDURE [dbo].[sp_RegistrarCompra](
    @IdUsuario INT,
    @IdProveedor INT,
    @TipoDocumento VARCHAR(50),
    @NumeroDocumento VARCHAR(50),
    @MontoTotal DECIMAL(18,2),
    @DetalleCompra [EDetalle_Compra] READONLY,
    @Resultado BIT OUTPUT,
    @Mensaje VARCHAR(500) OUTPUT
)
AS
BEGIN
    BEGIN TRY
        DECLARE @IdCompra INT = 0;
        SET @Resultado = 1;
        SET @Mensaje = '';

        BEGIN TRANSACTION registro;

        --  1. Validar duplicado de documento (misma boleta/factura en el mismo proveedor)
        IF EXISTS (SELECT 1 FROM COMPRA WHERE NumeroDocumento = @NumeroDocumento AND IdProveedor = @IdProveedor)
        BEGIN
            SET @Resultado = 0;
            SET @Mensaje = 'Ya existe una compra registrada con este documento para este proveedor.';
            ROLLBACK TRANSACTION registro;
            RETURN;
        END;

        --  2. Validar que existan detalles
        IF NOT EXISTS (SELECT 1 FROM @DetalleCompra)
        BEGIN
            SET @Resultado = 0;
            SET @Mensaje = 'La compra debe tener al menos un producto en el detalle.';
            ROLLBACK TRANSACTION registro;
            RETURN;
        END;

        --  3. Insertar cabecera de compra
        INSERT INTO COMPRA(IdUsuario, IdProveedor, TipoDocumento, NumeroDocumento, MontoTotal)
        VALUES(@IdUsuario, @IdProveedor, @TipoDocumento, @NumeroDocumento, @MontoTotal);

        SET @IdCompra = SCOPE_IDENTITY();

        --  4. Insertar detalle (solo datos válidos)
        INSERT INTO DETALLE_COMPRA(IdCompra, IdProducto, PrecioCompra, PrecioVenta, Cantidad, MontoTotal)
        SELECT 
            @IdCompra, IdProducto, PrecioCompra, PrecioVenta, Cantidad, MontoTotal
        FROM @DetalleCompra
        WHERE Cantidad > 0 AND PrecioCompra > 0 AND PrecioVenta > 0;

        -- Validar que realmente se insertaron detalles
        IF NOT EXISTS (SELECT 1 FROM DETALLE_COMPRA WHERE IdCompra = @IdCompra)
        BEGIN
            SET @Resultado = 0;
            SET @Mensaje = 'No se insertó ningún detalle válido (revise cantidades y precios).';
            ROLLBACK TRANSACTION registro;
            RETURN;
        END;

        --  5. Actualizar stock y precios
        UPDATE p
        SET 
            p.Stock = p.Stock + dc.Cantidad,
            p.PrecioCompra = dc.PrecioCompra,
            p.PrecioVenta = dc.PrecioVenta
        FROM PRODUCTO p
        INNER JOIN @DetalleCompra dc ON dc.IdProducto = p.IdProducto;

        COMMIT TRANSACTION registro;

        SET @Mensaje = 'Compra registrada correctamente.';

    END TRY
    BEGIN CATCH
    SET @Resultado = 0;
    SET @Mensaje = ERROR_MESSAGE();

    IF @@TRANCOUNT > 0
        ROLLBACK TRANSACTION registro;
	END CATCH

END;
GO
CREATE PROCEDURE [dbo].[sp_RegistrarPago]
    @IdVenta INT = NULL,
    @NumeroDocumento VARCHAR(50) = NULL,
    @DocumentoCliente VARCHAR(50) = NULL,
    @NombreCliente VARCHAR(100) = NULL,
    @MetodoPago VARCHAR(50) = NULL,
    @TotalAPagar DECIMAL(10, 2) = NULL,
    @FechaRegistro DATETIME = NULL,
    @ComprobanteQR VARBINARY(MAX) = NULL,
    @EstadoPago BIT = NULL
AS
BEGIN
    SET NOCOUNT ON;

    
    SET @IdVenta = ISNULL(@IdVenta, 0);
    SET @NumeroDocumento = ISNULL(@NumeroDocumento, '');
    SET @DocumentoCliente = ISNULL(@DocumentoCliente, '');
    SET @NombreCliente = ISNULL(@NombreCliente, '');
    SET @MetodoPago = ISNULL(@MetodoPago, 'QR');           -- Valor por defecto
    SET @TotalAPagar = ISNULL(@TotalAPagar, 0);
    SET @FechaRegistro = ISNULL(@FechaRegistro, GETDATE());
    SET @EstadoPago = ISNULL(@EstadoPago, 1);              -- Pagado por defecto

   
    INSERT INTO PAGO (
        IdVenta,
        NumeroDocumento,
        DocumentoCliente,
        NombreCliente,
        MetodoPago,
        TotalAPagar,
        FechaRegistro,
        ComprobanteQR,
        EstadoPago
    )
    VALUES (
        @IdVenta,
        @NumeroDocumento,
        @DocumentoCliente,
        @NombreCliente,
        @MetodoPago,
        @TotalAPagar,
        @FechaRegistro,
        @ComprobanteQR,
        @EstadoPago
    );

    
    SELECT SCOPE_IDENTITY() AS IdPago;
END

GO

CREATE PROCEDURE SP_REGISTRARPERMISO
    @IdRol INT,
    @NombreMenu VARCHAR(100),
    @IdPermisoResultado INT OUTPUT,
    @Mensaje VARCHAR(500) OUTPUT
AS
BEGIN
    SET NOCOUNT ON;
    BEGIN TRY
        INSERT INTO PERMISO (IdRol, NombreMenu, FechaRegistro)
        VALUES (@IdRol, @NombreMenu, GETDATE());

        SET @IdPermisoResultado = SCOPE_IDENTITY();
        SET @Mensaje = 'Permiso registrado correctamente';
    END TRY
    BEGIN CATCH
        SET @IdPermisoResultado = 0;
        SET @Mensaje = ERROR_MESSAGE();
    END CATCH
END;

GO
CREATE PROC [dbo].[sp_RegistrarProducto](
    @Codigo VARCHAR(20),
    @Nombre VARCHAR(30),
    @Descripcion VARCHAR(30),
    @IdCategoria INT,
    @Estado BIT,
    @Resultado INT OUTPUT,
    @Mensaje VARCHAR(500) OUTPUT
)
AS
BEGIN
    SET NOCOUNT ON;
    SET @Resultado = 0;
    SET @Mensaje = '';

    -- Validar campos obligatorios
    IF (LTRIM(RTRIM(@Codigo)) = '' OR LTRIM(RTRIM(@Nombre)) = '' OR LTRIM(RTRIM(@Descripcion)) = '')
    BEGIN
        SET @Mensaje = 'Todos los campos son obligatorios';
        RETURN;
    END

    -- Validar categoría existente
    IF NOT EXISTS(SELECT 1 FROM CATEGORIA WHERE IdCategoria = @IdCategoria)
    BEGIN
        SET @Mensaje = 'La categoría no existe';
        RETURN;
    END

    -- Validar código único
    IF EXISTS(SELECT 1 FROM PRODUCTO WHERE Codigo = @Codigo)
    BEGIN
        SET @Mensaje = 'Ya existe un producto con el mismo código';
        RETURN;
    END

    BEGIN TRY
        INSERT INTO PRODUCTO(Codigo, Nombre, Descripcion, IdCategoria, Estado, Stock, PrecioCompra, PrecioVenta, FechaRegistro)
        VALUES(@Codigo, @Nombre, @Descripcion, @IdCategoria, @Estado, 0, 0, 0, GETDATE());

        SET @Resultado = SCOPE_IDENTITY();
        SET @Mensaje = 'Producto registrado correctamente';
    END TRY
    BEGIN CATCH
        SET @Mensaje = ERROR_MESSAGE();
        SET @Resultado = 0;
    END CATCH
END

GO
create PROC sp_RegistrarProveedor(
@Documento varchar(50),
@RazonSocial varchar(50),
@Correo varchar(50),
@Telefono varchar(50),
@Estado bit,
@Resultado int output,
@Mensaje varchar(500) output
)as
begin
	SET @Resultado = 0
	DECLARE @IDPERSONA INT 
	IF NOT EXISTS (SELECT * FROM PROVEEDOR WHERE Documento = @Documento)
	begin
		insert into PROVEEDOR(Documento,RazonSocial,Correo,Telefono,Estado) values (
		@Documento,@RazonSocial,@Correo,@Telefono,@Estado)

		set @Resultado = SCOPE_IDENTITY()
	end
	else
		set @Mensaje = 'El numero de documento ya existe'
end


GO

CREATE PROCEDURE [dbo].[SP_REGISTRARUSUARIO]
(
    @Documento          VARCHAR(50),
    @NombreCompleto     VARCHAR(100),
    @Correo             VARCHAR(100),
    @Clave              VARCHAR(200),  -- mayor longitud si se guarda hash
    @IdRol              INT,
    @Estado             BIT,
    @IdUsuarioResultado INT OUTPUT,
    @Mensaje            VARCHAR(500) OUTPUT
)
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON; -- asegura rollback automático si ocurre error grave

    SET @IdUsuarioResultado = 0;
    SET @Mensaje = '';

    BEGIN TRY
        BEGIN TRANSACTION;

        ---------------------------------------
        -- VALIDACIONES DE CAMPOS OBLIGATORIOS
        ---------------------------------------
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
        -- VALIDACIONES DE DUPLICADOS
        ---------------------------------------
        IF EXISTS (SELECT 1 FROM Usuario WHERE Documento = @Documento)
        BEGIN
            SET @Mensaje = 'El documento ya está registrado en otro usuario.';
            ROLLBACK TRANSACTION;
            RETURN;
        END

        IF EXISTS (SELECT 1 FROM Usuario WHERE Correo = @Correo)
        BEGIN
            SET @Mensaje = 'El correo ya está registrado en otro usuario.';
            ROLLBACK TRANSACTION;
            RETURN;
        END

        ---------------------------------------
        -- INSERCIÓN DE USUARIO
        ---------------------------------------
        INSERT INTO Usuario
        (
            Documento,
            NombreCompleto,
            Correo,
            Clave,          -- Se recomienda guardar HASH, no texto plano
            IdRol,
            Estado,
            FechaRegistro
        )
        VALUES
        (
            @Documento,
            @NombreCompleto,
            @Correo,
            @Clave,
            @IdRol,
            @Estado,
            GETDATE()
        );

        SET @IdUsuarioResultado = SCOPE_IDENTITY();
        SET @Mensaje = 'OK';

        COMMIT TRANSACTION;
    END TRY
    BEGIN CATCH
        IF XACT_STATE() <> 0
            ROLLBACK TRANSACTION;

        DECLARE @ErrorMessage NVARCHAR(4000) = ERROR_MESSAGE();
        DECLARE @ErrorNumber INT = ERROR_NUMBER();

        SET @Mensaje = CONCAT('Error al registrar usuario: ', @ErrorMessage, ' (Código ', @ErrorNumber, ')');
        SET @IdUsuarioResultado = 0;

        -- Opcional: relanzar error para manejo externo
        -- THROW;
    END CATCH
END


GO


create PROC sp_ReporteCompras(
 @fechainicio varchar(10),
 @fechafin varchar(10),
 @idproveedor int
 )
  as
 begin

  SET DATEFORMAT dmy;
   select 
 convert(char(10),c.FechaRegistro,103)[FechaRegistro],c.TipoDocumento,c.NumeroDocumento,c.MontoTotal,
 u.NombreCompleto[UsuarioRegistro],
 pr.Documento[DocumentoProveedor],pr.RazonSocial,
 p.Codigo[CodigoProducto],p.Nombre[NombreProducto],ca.Descripcion[Categoria],dc.PrecioCompra,dc.PrecioVenta,dc.Cantidad,dc.MontoTotal[SubTotal],
 case when c.Anulada = 1 then 'ANULADA' else '' end[Estado]
 from COMPRA c
 inner join USUARIO u on u.IdUsuario = c.IdUsuario
 inner join PROVEEDOR pr on pr.IdProveedor = c.IdProveedor
 inner join DETALLE_COMPRA dc on dc.IdCompra = c.IdCompra
 inner join PRODUCTO p on p.IdProducto = dc.IdProducto
 inner join CATEGORIA ca on ca.IdCategoria = p.IdCategoria
 where CONVERT(date,c.FechaRegistro) between @fechainicio and @fechafin
 and pr.IdProveedor = iif(@idproveedor=0,pr.IdProveedor,@idproveedor)
 end


GO

CREATE PROCEDURE dbo.sp_ReportePago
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

 CREATE PROC sp_ReporteVentas(
 @fechainicio varchar(10),
 @fechafin varchar(10)
 )
 as
 begin
 SET DATEFORMAT dmy;  
 select 
 convert(char(10),v.FechaRegistro,103)[FechaRegistro],v.TipoDocumento,v.NumeroDocumento,v.MontoTotal,
 u.NombreCompleto[UsuarioRegistro],
 v.DocumentoCliente,v.NombreCliente,
 p.Codigo[CodigoProducto],p.Nombre[NombreProducto],ca.Descripcion[Categoria],dv.PrecioVenta,dv.Cantidad,dv.SubTotal,
 case when v.Anulada = 1 then 'ANULADA' else '' end[Estado]
 from VENTA v
 inner join USUARIO u on u.IdUsuario = v.IdUsuario
 inner join DETALLE_VENTA dv on dv.IdVenta = v.IdVenta
 inner join PRODUCTO p on p.IdProducto = dv.IdProducto
 inner join CATEGORIA ca on ca.IdCategoria = p.IdCategoria
 where CONVERT(date,v.FechaRegistro) between @fechainicio and @fechafin
end

GO

CREATE PROCEDURE [dbo].[usp_RegistrarVenta]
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

CREATE PROCEDURE dbo.usp_AnularVenta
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

-- Product purchase and sale prices are not reverted.
CREATE PROCEDURE dbo.usp_AnularCompra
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

-- A closing takes every sale that is not voided and not in an earlier closing. Dates are not
-- compared, so a sale can neither be counted twice nor fall between two closings.
CREATE PROCEDURE dbo.usp_RegistrarCierreCaja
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

CREATE PROCEDURE dbo.usp_CambiarPrecioVenta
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

---------------------------------------------------------------- Required data

SET XACT_ABORT ON;
BEGIN TRANSACTION;

SET IDENTITY_INSERT dbo.ROL ON;
INSERT INTO dbo.ROL (IdRol, Descripcion) VALUES (1, 'ADMINISTRADOR'), (2, 'EMPLEADO');
SET IDENTITY_INSERT dbo.ROL OFF;

-- NombreMenu is the name of the menu item in the main window; the home item needs no permission.
INSERT INTO dbo.PERMISO (IdRol, NombreMenu) VALUES
    (1, 'menuusuarios'), (1, 'menuventas'), (1, 'menucompras'), (1, 'menureportes'), (1, 'menuacercade'),
    (2, 'menuventas'), (2, 'menucompras'), (2, 'menureportes'), (2, 'menuacercade');

-- The application only reads and updates the row with IdNegocio = 1.
INSERT INTO dbo.NEGOCIO (IdNegocio, Nombre, RUC, Direccion) VALUES (1, 'MI NEGOCIO', '', '');

INSERT INTO dbo.CORRELATIVO_VENTA (Id, Ultimo) VALUES (1, 0);

COMMIT TRANSACTION;
GO

PRINT 'DBSISTEMA installed.';
GO
SET NOEXEC OFF;
GO
