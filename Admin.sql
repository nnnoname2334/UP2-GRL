USE [Sever56_DB]
GO
-- Впишите логин своей зарегистрированной учётной записи между кавычками.
DECLARE @Login nvarchar(50) = N'';
IF NULLIF(LTRIM(RTRIM(@Login)), N'') IS NULL
    THROW 50001, N'Сначала укажите свой логин в строке DECLARE.', 1;
UPDATE dbo.Users SET [Role] = N'Admin' WHERE [Login] = @Login;
IF @@ROWCOUNT = 0 THROW 50002, N'Пользователь не найден.', 1;
GO
