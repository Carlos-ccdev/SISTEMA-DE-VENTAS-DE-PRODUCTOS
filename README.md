# Sistema de Ventas - Aplicación de Escritorio

Sistema de ventas para una tienda de productos electrónicos de un solo local, desarrollado en C# (Windows Forms) con arquitectura en capas y SQL Server.

## Funcionalidades

**Ventas y pagos**
- Registro de ventas, también a "Cliente general" sin registrar un cliente
- Pago en efectivo o por QR: se muestra el QR del negocio y se registra el número de transacción
- Consulta de pagos
- Nota de venta en PDF
- Anulación de ventas con motivo obligatorio (solo administrador); el stock se repone

**Compras e inventario**
- Productos, categorías, proveedores y compras
- Cambio de precio de venta por el administrador
- Anulación de compras con motivo obligatorio

**Control**
- Cierre de caja con historial
- Reportes, con exportación a PDF y Excel
- Usuarios, roles y permisos; siempre queda al menos un administrador activo
- Contraseñas guardadas como hash
- Respaldo y restauración de la base de datos desde la aplicación

## Tecnologías

- C# / .NET Framework 4.8 (Windows Forms)
- SQL Server 2014 o superior
- PDFsharp y HtmlRenderer (PDF), ClosedXML (Excel)
- FontAwesome.Sharp (iconos)

## Arquitectura

| Proyecto | Responsabilidad |
|---|---|
| `CapaPresentacion` | Interfaz de usuario |
| `CapaNegocio` | Reglas del sistema |
| `CapaDatos` | Acceso a SQL Server |
| `CapaEntidad` | Modelos |
| `database` | Scripts SQL |
| `installer` | Script de Inno Setup |

## Instalación

Requisitos: Windows, Visual Studio, SQL Server y `sqlcmd`.

1. Clonar el repositorio:

   ```bash
   git clone https://github.com/Carlos-ccdev/SISTEMA-DE-VENTAS-DE-PRODUCTOS.git
   ```

2. Crear la base de datos (instalación nueva):

   ```bash
   sqlcmd -S .\SQLEXPRESS -E -I -f 65001 -b -i database/000_install.sql
   ```

3. Abrir `CursoSistemaVenta.sln`, restaurar los paquetes NuGet y ejecutar.

4. En el primer inicio la aplicación pide crear el usuario administrador. No existe una contraseña por defecto.

La conexión por defecto es `.\SQLEXPRESS` con seguridad integrada. Si no conecta, la aplicación permite configurar otro servidor.

### Actualizar una instalación anterior

Hacer un respaldo y ejecutar en orden los scripts `001` a `008` de `database`. No ejecutarlos después de `000_install.sql`, que ya los incluye.

## Estado del proyecto

En desarrollo. La compilación y los scripts SQL se probaron; falta una pasada manual completa de la interfaz. El instalador de `installer` todavía no se compiló ni se probó.

## Autor

Carlos Colque
