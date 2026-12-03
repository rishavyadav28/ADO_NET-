using System.Data;
using Microsoft.Data.SqlClient;
using ADO_NET_Data_Service.Models;

namespace ADO_NET_Data_Service.Repositories;

public sealed class ProductRepository : IProductRepository
{
    private readonly string _connectionString;

    public ProductRepository(IConfiguration configuration)
    {
        _connectionString = configuration.GetConnectionString("DefaultConnection")
            ?? throw new InvalidOperationException("DefaultConnection is missing.");
    }

    // Connected model: SqlConnection + SqlCommand + SqlDataReader.
    public async Task<IReadOnlyList<Product>> GetAllConnectedAsync()
    {
        const string sql = """
            SELECT ProductId, Name, Price, Stock
            FROM Products
            ORDER BY ProductId;
            """;

        var products = new List<Product>();
        await using var connection = new SqlConnection(_connectionString);
        await using var command = new SqlCommand(sql, connection);
        await connection.OpenAsync();
        await using var reader = await command.ExecuteReaderAsync();

        while (await reader.ReadAsync())
        {
            products.Add(MapProduct(reader));
        }

        return products;
    }

    // Disconnected model: SqlDataAdapter fills a DataSet; connection is not held by the caller.
    public Task<IReadOnlyList<Product>> GetAllDisconnectedAsync()
    {
        const string sql = """
            SELECT ProductId, Name, Price, Stock
            FROM Products
            ORDER BY ProductId;
            """;

        var products = new List<Product>();
        using var connection = new SqlConnection(_connectionString);
        using var adapter = new SqlDataAdapter(sql, connection);
        using var dataSet = new DataSet();
        adapter.Fill(dataSet, "Products");

        foreach (DataRow row in dataSet.Tables["Products"]!.Rows)
        {
            products.Add(new Product
            {
                ProductId = Convert.ToInt32(row["ProductId"]),
                Name = Convert.ToString(row["Name"]) ?? "",
                Price = Convert.ToDecimal(row["Price"]),
                Stock = Convert.ToInt32(row["Stock"])
            });
        }

        return Task.FromResult<IReadOnlyList<Product>>(products);
    }

    public async Task<Product?> GetByIdAsync(int id)
    {
        const string sql = """
            SELECT ProductId, Name, Price, Stock
            FROM Products
            WHERE ProductId = @ProductId;
            """;

        await using var connection = new SqlConnection(_connectionString);
        await using var command = new SqlCommand(sql, connection);
        command.Parameters.Add("@ProductId", SqlDbType.Int).Value = id;
        await connection.OpenAsync();
        await using var reader = await command.ExecuteReaderAsync();

        return await reader.ReadAsync() ? MapProduct(reader) : null;
    }

    public async Task<int> CreateAsync(Product product)
    {
        const string sql = """
            INSERT INTO Products (Name, Price, Stock)
            OUTPUT INSERTED.ProductId
            VALUES (@Name, @Price, @Stock);
            """;

        await using var connection = new SqlConnection(_connectionString);
        await using var command = new SqlCommand(sql, connection);
        AddProductParameters(command, product);
        await connection.OpenAsync();
        return Convert.ToInt32(await command.ExecuteScalarAsync());
    }

    public async Task<bool> UpdateAsync(Product product)
    {
        const string sql = """
            UPDATE Products
            SET Name = @Name, Price = @Price, Stock = @Stock
            WHERE ProductId = @ProductId;
            """;

        await using var connection = new SqlConnection(_connectionString);
        await using var command = new SqlCommand(sql, connection);
        AddProductParameters(command, product);
        command.Parameters.Add("@ProductId", SqlDbType.Int).Value = product.ProductId;
        await connection.OpenAsync();
        return await command.ExecuteNonQueryAsync() > 0;
    }

    public async Task<bool> DeleteAsync(int id)
    {
        const string sql = "DELETE FROM Products WHERE ProductId = @ProductId;";
        await using var connection = new SqlConnection(_connectionString);
        await using var command = new SqlCommand(sql, connection);
        command.Parameters.Add("@ProductId", SqlDbType.Int).Value = id;
        await connection.OpenAsync();
        return await command.ExecuteNonQueryAsync() > 0;
    }

    // One transaction changes Orders, OrderItems and Products stock atomically.
    public async Task<int> CreateOrderAsync(CreateOrderRequest request)
    {
        await using var connection = new SqlConnection(_connectionString);
        await connection.OpenAsync();
        await using var transaction = (SqlTransaction)await connection.BeginTransactionAsync();

        try
        {
            const string orderSql = """
                INSERT INTO Orders (CustomerName, CreatedAt)
                OUTPUT INSERTED.OrderId
                VALUES (@CustomerName, SYSUTCDATETIME());
                """;

            int orderId;
            await using (var orderCommand = new SqlCommand(orderSql, connection, transaction))
            {
                orderCommand.Parameters.Add("@CustomerName", SqlDbType.NVarChar, 100).Value =
                    request.CustomerName;
                orderId = Convert.ToInt32(await orderCommand.ExecuteScalarAsync());
            }

            foreach (var item in request.Items)
            {
                const string stockSql = """
                    UPDATE Products
                    SET Stock = Stock - @Quantity
                    WHERE ProductId = @ProductId AND Stock >= @Quantity;
                    """;

                await using (var stockCommand = new SqlCommand(stockSql, connection, transaction))
                {
                    stockCommand.Parameters.Add("@Quantity", SqlDbType.Int).Value = item.Quantity;
                    stockCommand.Parameters.Add("@ProductId", SqlDbType.Int).Value = item.ProductId;
                    if (await stockCommand.ExecuteNonQueryAsync() == 0)
                        throw new InvalidOperationException(
                            $"Product {item.ProductId} does not exist or has insufficient stock.");
                }

                const string itemSql = """
                    INSERT INTO OrderItems (OrderId, ProductId, Quantity)
                    VALUES (@OrderId, @ProductId, @Quantity);
                    """;

                await using var itemCommand = new SqlCommand(itemSql, connection, transaction);
                itemCommand.Parameters.Add("@OrderId", SqlDbType.Int).Value = orderId;
                itemCommand.Parameters.Add("@ProductId", SqlDbType.Int).Value = item.ProductId;
                itemCommand.Parameters.Add("@Quantity", SqlDbType.Int).Value = item.Quantity;
                await itemCommand.ExecuteNonQueryAsync();
            }

            await transaction.CommitAsync();
            return orderId;
        }
        catch
        {
            await transaction.RollbackAsync();
            throw;
        }
    }

    private static Product MapProduct(SqlDataReader reader) => new()
    {
        ProductId = reader.GetInt32(reader.GetOrdinal("ProductId")),
        Name = reader.GetString(reader.GetOrdinal("Name")),
        Price = reader.GetDecimal(reader.GetOrdinal("Price")),
        Stock = reader.GetInt32(reader.GetOrdinal("Stock"))
    };

    private static void AddProductParameters(SqlCommand command, Product product)
    {
        command.Parameters.Add("@Name", SqlDbType.NVarChar, 100).Value = product.Name;
        var price = command.Parameters.Add("@Price", SqlDbType.Decimal);
        price.Precision = 10;
        price.Scale = 2;
        price.Value = product.Price;
        command.Parameters.Add("@Stock", SqlDbType.Int).Value = product.Stock;
    }
}
