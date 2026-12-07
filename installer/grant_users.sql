-- Optional installer step: lets the local Windows group "Users" work with DBSISTEMA.
-- Grants only read, write and execute inside this database. Safe to run again.
USE [DBSISTEMA];
GO

-- Well-known SID S-1-5-32-545, resolved to its name in the language of this Windows
DECLARE @sid VARBINARY(85) = 0x01020000000000052000000021020000;
DECLARE @login SYSNAME = SUSER_SNAME(@sid);
DECLARE @user SYSNAME;
DECLARE @sql NVARCHAR(MAX);

IF @login IS NULL
BEGIN
    RAISERROR('The local Users group could not be resolved.', 16, 1);
    RETURN;
END;

IF SUSER_ID(@login) IS NULL
BEGIN
    SET @sql = N'CREATE LOGIN ' + QUOTENAME(@login) + N' FROM WINDOWS;';
    EXEC (@sql);
END;

SELECT @user = name FROM sys.database_principals WHERE sid = SUSER_SID(@login);

IF @user IS NULL
BEGIN
    SET @user = @login;
    SET @sql = N'CREATE USER ' + QUOTENAME(@user) + N' FOR LOGIN ' + QUOTENAME(@login) + N';';
    EXEC (@sql);
END;

-- sp_addrolemember also exists on SQL Server versions without ALTER ROLE ADD MEMBER
EXEC sp_addrolemember N'db_datareader', @user;
EXEC sp_addrolemember N'db_datawriter', @user;

SET @sql = N'GRANT EXECUTE TO ' + QUOTENAME(@user) + N';';
EXEC (@sql);
GO
