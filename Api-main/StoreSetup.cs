using Microsoft.Data.SqlClient;

internal static class StoreSetup
{
    internal static async Task<bool> CheckAsync(WebApplication app)
    {
        await using var db = new SqlConnection(app.Configuration.GetConnectionString("DefaultConnection"));
        Console.WriteLine($"Север 56 • {db.DataSource} • {db.Database}");
        try
        {
            await db.OpenAsync();
            using var check = new SqlCommand("""
                SELECT COUNT(*) FROM sys.tables
                WHERE schema_id = SCHEMA_ID(N'dbo') AND name IN
                ('CartItems','Carts','Categories','Clothes','ClothingSizes','Favorites',
                 'OrderItems','Orders','PickupPoints','Reviews','Users')
                """, db);
            if (Convert.ToInt32(await check.ExecuteScalarAsync()) != 11)
            {
                Console.Error.WriteLine("Не хватает таблиц. Для пустой базы выполните Sever56_DB.sql в SSMS. Если уже есть таблицы, проверьте схему.");
                return false;
            }
            using var verify = new SqlCommand("SELECT COUNT(Sku) FROM dbo.Clothes", db);
            Console.WriteLine($"Подключение установлено. Товаров в базе: {await verify.ExecuteScalarAsync()}");
            return true;
        }
        catch (SqlException ex)
        {
            Console.Error.WriteLine(ex.Message);
            Console.Error.WriteLine("Проверьте сервер и права Windows. Если Sever56_DB ещё нет, выполните Sever56_DB.sql в SSMS.");
            return false;
        }
    }
}
