using System.Data;
using ChudoObuvApp.Models;
using Microsoft.Data.SqlClient;

namespace ChudoObuvApp.Services
{
    public class DatabaseService
    {
        private readonly string _connectionString;

        public DatabaseService(SettingsService settingsService)
        {
            _connectionString = settingsService.GetConnectionString();
        }

        public async Task TestConnectionAsync()
        {
            await using SqlConnection connection = new SqlConnection(_connectionString);
            await connection.OpenAsync();
        }

        public async Task<UserAccount?> GetUserByLoginAsync(string login)
        {
            const string sql = @"
                SELECT
                    u.UserId,
                    u.LastName,
                    u.FirstName,
                    u.MiddleName,
                    u.Login,
                    u.RoleId,
                    r.RoleName
                FROM dbo.Users AS u
                INNER JOIN dbo.Roles AS r ON r.RoleId = u.RoleId
                WHERE LOWER(u.Login) = LOWER(@Login);";

            await using SqlConnection connection = new SqlConnection(_connectionString);
            await connection.OpenAsync();

            await using SqlCommand command = new SqlCommand(sql, connection);
            command.Parameters.AddWithValue("@Login", login.Trim());

            await using SqlDataReader reader = await command.ExecuteReaderAsync();
            if (await reader.ReadAsync())
            {
                return MapUserAccount(reader);
            }

            return null;
        }

        public async Task<List<UserAccount>> GetAllUsersAsync()
        {
            const string sql = @"
                SELECT
                    u.UserId,
                    u.LastName,
                    u.FirstName,
                    u.MiddleName,
                    u.Login,
                    u.RoleId,
                    r.RoleName
                FROM dbo.Users AS u
                INNER JOIN dbo.Roles AS r ON r.RoleId = u.RoleId
                ORDER BY u.LastName, u.FirstName, u.MiddleName;";

            List<UserAccount> users = new List<UserAccount>();

            await using SqlConnection connection = new SqlConnection(_connectionString);
            await connection.OpenAsync();

            await using SqlCommand command = new SqlCommand(sql, connection);
            await using SqlDataReader reader = await command.ExecuteReaderAsync();

            while (await reader.ReadAsync())
            {
                users.Add(MapUserAccount(reader));
            }

            return users;
        }

        public async Task<List<CategoryItem>> GetCategoriesAsync()
        {
            const string sql = @"
                SELECT CategoryId, CategoryName
                FROM dbo.Categories
                ORDER BY CategoryName;";

            List<CategoryItem> categories = new List<CategoryItem>();

            await using SqlConnection connection = new SqlConnection(_connectionString);
            await connection.OpenAsync();

            await using SqlCommand command = new SqlCommand(sql, connection);
            await using SqlDataReader reader = await command.ExecuteReaderAsync();

            while (await reader.ReadAsync())
            {
                CategoryItem item = new CategoryItem
                {
                    CategoryId = reader.GetInt32(0),
                    CategoryName = reader.GetString(1)
                };
                categories.Add(item);
            }

            return categories;
        }

        public async Task<List<ProductCatalogItem>> GetCatalogProductsAsync(DateTime calculationDate)
        {
            (DateTime prevMonthStart, DateTime prevMonthEnd) =
                DiscountCalculator.GetPreviousCalendarMonthRange(calculationDate);

            const string sql = @"
                SELECT
                    p.ProductId,
                    p.CategoryId,
                    c.CategoryName,
                    p.SubcategoryId,
                    sc.SubcategoryName,
                    p.ManufacturerId,
                    m.ManufacturerName,
                    p.ProductName,
                    p.ImageFileName,
                    p.Description,
                    p.Composition,
                    p.BasePrice,
                    ISNULL(stock.TotalQuantity, 0) AS TotalQuantity,
                    CASE
                        WHEN EXISTS (
                            SELECT 1
                            FROM dbo.OrderItems AS oi
                            INNER JOIN dbo.Orders AS o ON o.OrderId = oi.OrderId
                            INNER JOIN dbo.StockItems AS si ON si.StockItemId = oi.StockItemId
                            WHERE si.ProductId = p.ProductId
                              AND o.OrderDate >= @PrevMonthStart
                              AND o.OrderDate <= @PrevMonthEnd
                        ) THEN CAST(1 AS BIT)
                        ELSE CAST(0 AS BIT)
                    END AS HasPreviousMonthOrders
                FROM dbo.Products AS p
                INNER JOIN dbo.Categories AS c ON c.CategoryId = p.CategoryId
                INNER JOIN dbo.Subcategories AS sc ON sc.SubcategoryId = p.SubcategoryId
                INNER JOIN dbo.Manufacturers AS m ON m.ManufacturerId = p.ManufacturerId
                LEFT JOIN (
                    SELECT ProductId, SUM(AvailableQuantity) AS TotalQuantity
                    FROM dbo.StockItems
                    GROUP BY ProductId
                ) AS stock ON stock.ProductId = p.ProductId
                ORDER BY p.ProductId;";

            List<ProductCatalogItem> products = new List<ProductCatalogItem>();

            await using SqlConnection connection = new SqlConnection(_connectionString);
            await connection.OpenAsync();

            await using SqlCommand command = new SqlCommand(sql, connection);
            command.Parameters.Add("@PrevMonthStart", SqlDbType.Date).Value = prevMonthStart.Date;
            command.Parameters.Add("@PrevMonthEnd", SqlDbType.Date).Value = prevMonthEnd.Date;

            await using SqlDataReader reader = await command.ExecuteReaderAsync();
            while (await reader.ReadAsync())
            {
                products.Add(MapProductCatalogItem(reader));
            }

            return products;
        }

        public async Task<ProductCatalogItem?> GetProductByIdAsync(int productId, DateTime calculationDate)
        {
            (DateTime prevMonthStart, DateTime prevMonthEnd) =
                DiscountCalculator.GetPreviousCalendarMonthRange(calculationDate);

            const string sql = @"
                SELECT
                    p.ProductId,
                    p.CategoryId,
                    c.CategoryName,
                    p.SubcategoryId,
                    sc.SubcategoryName,
                    p.ManufacturerId,
                    m.ManufacturerName,
                    p.ProductName,
                    p.ImageFileName,
                    p.Description,
                    p.Composition,
                    p.BasePrice,
                    ISNULL(stock.TotalQuantity, 0) AS TotalQuantity,
                    CASE
                        WHEN EXISTS (
                            SELECT 1
                            FROM dbo.OrderItems AS oi
                            INNER JOIN dbo.Orders AS o ON o.OrderId = oi.OrderId
                            INNER JOIN dbo.StockItems AS si ON si.StockItemId = oi.StockItemId
                            WHERE si.ProductId = p.ProductId
                              AND o.OrderDate >= @PrevMonthStart
                              AND o.OrderDate <= @PrevMonthEnd
                        ) THEN CAST(1 AS BIT)
                        ELSE CAST(0 AS BIT)
                    END AS HasPreviousMonthOrders
                FROM dbo.Products AS p
                INNER JOIN dbo.Categories AS c ON c.CategoryId = p.CategoryId
                INNER JOIN dbo.Subcategories AS sc ON sc.SubcategoryId = p.SubcategoryId
                INNER JOIN dbo.Manufacturers AS m ON m.ManufacturerId = p.ManufacturerId
                LEFT JOIN (
                    SELECT ProductId, SUM(AvailableQuantity) AS TotalQuantity
                    FROM dbo.StockItems
                    GROUP BY ProductId
                ) AS stock ON stock.ProductId = p.ProductId
                WHERE p.ProductId = @ProductId;";

            await using SqlConnection connection = new SqlConnection(_connectionString);
            await connection.OpenAsync();

            await using SqlCommand command = new SqlCommand(sql, connection);
            command.Parameters.Add("@ProductId", SqlDbType.Int).Value = productId;
            command.Parameters.Add("@PrevMonthStart", SqlDbType.Date).Value = prevMonthStart.Date;
            command.Parameters.Add("@PrevMonthEnd", SqlDbType.Date).Value = prevMonthEnd.Date;

            await using SqlDataReader reader = await command.ExecuteReaderAsync();
            if (await reader.ReadAsync())
            {
                return MapProductCatalogItem(reader);
            }

            return null;
        }

        public async Task<List<SizeStockItem>> GetProductSizesAsync(int productId)
        {
            const string sql = @"
                SELECT
                    si.StockItemId,
                    si.SizeId,
                    s.SizeValue,
                    si.AvailableQuantity
                FROM dbo.StockItems AS si
                INNER JOIN dbo.Sizes AS s ON s.SizeId = si.SizeId
                WHERE si.ProductId = @ProductId
                ORDER BY s.SizeValue;";

            List<SizeStockItem> sizes = new List<SizeStockItem>();

            await using SqlConnection connection = new SqlConnection(_connectionString);
            await connection.OpenAsync();

            await using SqlCommand command = new SqlCommand(sql, connection);
            command.Parameters.Add("@ProductId", SqlDbType.Int).Value = productId;

            await using SqlDataReader reader = await command.ExecuteReaderAsync();
            while (await reader.ReadAsync())
            {
                SizeStockItem item = new SizeStockItem
                {
                    StockItemId = reader.GetInt32(0),
                    SizeId = reader.GetInt32(1),
                    SizeValue = reader.GetDecimal(2),
                    AvailableQuantity = reader.GetInt32(3)
                };
                sizes.Add(item);
            }

            return sizes;
        }

        public async Task<(int OrderId, int OrderNumber)> CreateOrderAsync(
            int userId,
            DateTime orderDate,
            IReadOnlyList<CartOrderItem> items)
        {
            if (items.Count == 0)
            {
                throw new InvalidOperationException("Невозможно оформить пустой заказ.");
            }

            await using SqlConnection connection = new SqlConnection(_connectionString);
            await connection.OpenAsync();

            await using SqlTransaction transaction = connection.BeginTransaction();
            try
            {
                const string nextNumberSql = "SELECT ISNULL(MAX(OrderNumber), 0) + 1 FROM dbo.Orders;";
                await using SqlCommand nextNumberCommand = new SqlCommand(nextNumberSql, connection, transaction);
                int nextOrderNumber = Convert.ToInt32(await nextNumberCommand.ExecuteScalarAsync());

                const string insertOrderSql = @"
                    INSERT INTO dbo.Orders (OrderNumber, OrderDate, UserId)
                    OUTPUT INSERTED.OrderId
                    VALUES (@OrderNumber, @OrderDate, @UserId);";

                await using SqlCommand insertOrderCommand = new SqlCommand(insertOrderSql, connection, transaction);
                insertOrderCommand.Parameters.Add("@OrderNumber", SqlDbType.Int).Value = nextOrderNumber;
                insertOrderCommand.Parameters.Add("@OrderDate", SqlDbType.Date).Value = orderDate.Date;
                insertOrderCommand.Parameters.Add("@UserId", SqlDbType.Int).Value = userId;

                int orderId = Convert.ToInt32(await insertOrderCommand.ExecuteScalarAsync());

                foreach (CartOrderItem item in items)
                {
                    // Атомарное списание остатка защищает от заказа сверх наличия на складе
                    const string decrementStockSql = @"
                        UPDATE dbo.StockItems
                        SET AvailableQuantity = AvailableQuantity - @Quantity
                        WHERE StockItemId = @StockItemId
                          AND AvailableQuantity >= @Quantity;";

                    await using SqlCommand decrementCommand = new SqlCommand(decrementStockSql, connection, transaction);
                    decrementCommand.Parameters.Add("@Quantity", SqlDbType.Int).Value = item.Quantity;
                    decrementCommand.Parameters.Add("@StockItemId", SqlDbType.Int).Value = item.StockItemId;

                    int updatedRows = await decrementCommand.ExecuteNonQueryAsync();
                    if (updatedRows == 0)
                    {
                        throw new InvalidOperationException(
                            $"Недостаточно пар на складе для модели «{item.ProductName}» (размер {item.SizeDisplay}).");
                    }

                    const string insertItemSql = @"
                        INSERT INTO dbo.OrderItems (OrderId, StockItemId, Quantity, UnitPrice)
                        VALUES (@OrderId, @StockItemId, @Quantity, @UnitPrice);";

                    await using SqlCommand insertItemCommand = new SqlCommand(insertItemSql, connection, transaction);
                    insertItemCommand.Parameters.Add("@OrderId", SqlDbType.Int).Value = orderId;
                    insertItemCommand.Parameters.Add("@StockItemId", SqlDbType.Int).Value = item.StockItemId;
                    insertItemCommand.Parameters.Add("@Quantity", SqlDbType.Int).Value = item.Quantity;
                    insertItemCommand.Parameters.Add("@UnitPrice", SqlDbType.Decimal).Value = item.UnitPrice;

                    await insertItemCommand.ExecuteNonQueryAsync();
                }

                await transaction.CommitAsync();
                return (orderId, nextOrderNumber);
            }
            catch
            {
                await transaction.RollbackAsync();
                throw;
            }
        }

        public async Task<List<OrderSummary>> GetOrdersAsync()
        {
            const string sql = @"
                SELECT
                    OrderId,
                    OrderNumber,
                    OrderDate,
                    UserId,
                    CustomerFullName,
                    TotalAmount
                FROM dbo.OrderTotalsView
                ORDER BY OrderDate DESC, OrderNumber DESC;";

            List<OrderSummary> orders = new List<OrderSummary>();

            await using SqlConnection connection = new SqlConnection(_connectionString);
            await connection.OpenAsync();

            await using SqlCommand command = new SqlCommand(sql, connection);
            await using SqlDataReader reader = await command.ExecuteReaderAsync();

            while (await reader.ReadAsync())
            {
                OrderSummary summary = new OrderSummary
                {
                    OrderId = reader.GetInt32(0),
                    OrderNumber = reader.GetInt32(1),
                    OrderDate = reader.GetDateTime(2),
                    UserId = reader.GetInt32(3),
                    CustomerFullName = reader.GetString(4),
                    TotalAmount = reader.GetDecimal(5)
                };
                orders.Add(summary);
            }

            return orders;
        }

        public async Task<List<OrderDetailItem>> GetOrderItemsAsync(int orderId)
        {
            const string sql = @"
                SELECT
                    oi.OrderItemId,
                    oi.OrderId,
                    oi.StockItemId,
                    p.ProductName,
                    m.ManufacturerName,
                    s.SizeValue,
                    oi.Quantity,
                    oi.UnitPrice
                FROM dbo.OrderItems AS oi
                INNER JOIN dbo.StockItems AS si ON si.StockItemId = oi.StockItemId
                INNER JOIN dbo.Products AS p ON p.ProductId = si.ProductId
                INNER JOIN dbo.Manufacturers AS m ON m.ManufacturerId = p.ManufacturerId
                INNER JOIN dbo.Sizes AS s ON s.SizeId = si.SizeId
                WHERE oi.OrderId = @OrderId
                ORDER BY oi.OrderItemId;";

            List<OrderDetailItem> items = new List<OrderDetailItem>();

            await using SqlConnection connection = new SqlConnection(_connectionString);
            await connection.OpenAsync();

            await using SqlCommand command = new SqlCommand(sql, connection);
            command.Parameters.Add("@OrderId", SqlDbType.Int).Value = orderId;

            await using SqlDataReader reader = await command.ExecuteReaderAsync();
            while (await reader.ReadAsync())
            {
                OrderDetailItem detail = new OrderDetailItem
                {
                    OrderItemId = reader.GetInt32(0),
                    OrderId = reader.GetInt32(1),
                    StockItemId = reader.GetInt32(2),
                    ProductName = reader.GetString(3),
                    ManufacturerName = reader.GetString(4),
                    SizeValue = reader.GetDecimal(5),
                    Quantity = reader.GetInt32(6),
                    UnitPrice = reader.GetDecimal(7)
                };
                items.Add(detail);
            }

            return items;
        }

        public async Task UpdateOrderDateAsync(int orderId, DateTime newOrderDate)
        {
            const string sql = @"
                UPDATE dbo.Orders
                SET OrderDate = @OrderDate
                WHERE OrderId = @OrderId;";

            await using SqlConnection connection = new SqlConnection(_connectionString);
            await connection.OpenAsync();

            await using SqlCommand command = new SqlCommand(sql, connection);
            command.Parameters.Add("@OrderDate", SqlDbType.Date).Value = newOrderDate.Date;
            command.Parameters.Add("@OrderId", SqlDbType.Int).Value = orderId;

            int affected = await command.ExecuteNonQueryAsync();
            if (affected == 0)
            {
                throw new InvalidOperationException("Выбранный заказ не найден в базе данных.");
            }
        }

        public async Task DeleteOrderItemAsync(int orderItemId)
        {
            await using SqlConnection connection = new SqlConnection(_connectionString);
            await connection.OpenAsync();

            await using SqlTransaction transaction = connection.BeginTransaction();
            try
            {
                // Возвращаем списанное количество обратно на склад перед удалением позиции
                const string selectSql = @"
                    SELECT StockItemId, Quantity
                    FROM dbo.OrderItems
                    WHERE OrderItemId = @OrderItemId;";

                await using SqlCommand selectCommand = new SqlCommand(selectSql, connection, transaction);
                selectCommand.Parameters.Add("@OrderItemId", SqlDbType.Int).Value = orderItemId;

                int stockItemId;
                int quantity;

                await using (SqlDataReader reader = await selectCommand.ExecuteReaderAsync())
                {
                    if (!await reader.ReadAsync())
                    {
                        throw new InvalidOperationException("Позиция заказа не найдена в базе данных.");
                    }

                    stockItemId = reader.GetInt32(0);
                    quantity = reader.GetInt32(1);
                }

                const string restoreStockSql = @"
                    UPDATE dbo.StockItems
                    SET AvailableQuantity = AvailableQuantity + @Quantity
                    WHERE StockItemId = @StockItemId;";

                await using SqlCommand restoreCommand = new SqlCommand(restoreStockSql, connection, transaction);
                restoreCommand.Parameters.Add("@Quantity", SqlDbType.Int).Value = quantity;
                restoreCommand.Parameters.Add("@StockItemId", SqlDbType.Int).Value = stockItemId;
                await restoreCommand.ExecuteNonQueryAsync();

                const string deleteItemSql = @"
                    DELETE FROM dbo.OrderItems
                    WHERE OrderItemId = @OrderItemId;";

                await using SqlCommand deleteCommand = new SqlCommand(deleteItemSql, connection, transaction);
                deleteCommand.Parameters.Add("@OrderItemId", SqlDbType.Int).Value = orderItemId;
                await deleteCommand.ExecuteNonQueryAsync();

                await transaction.CommitAsync();
            }
            catch
            {
                await transaction.RollbackAsync();
                throw;
            }
        }

        public async Task DeleteOrderAsync(int orderId)
        {
            await using SqlConnection connection = new SqlConnection(_connectionString);
            await connection.OpenAsync();

            await using SqlTransaction transaction = connection.BeginTransaction();
            try
            {
                // Возвращаем остатки по всем позициям удаляемого заказа
                const string restoreAllSql = @"
                    UPDATE si
                    SET si.AvailableQuantity = si.AvailableQuantity + oi.Quantity
                    FROM dbo.StockItems AS si
                    INNER JOIN dbo.OrderItems AS oi ON oi.StockItemId = si.StockItemId
                    WHERE oi.OrderId = @OrderId;";

                await using SqlCommand restoreCommand = new SqlCommand(restoreAllSql, connection, transaction);
                restoreCommand.Parameters.Add("@OrderId", SqlDbType.Int).Value = orderId;
                await restoreCommand.ExecuteNonQueryAsync();

                const string deleteOrderSql = @"
                    DELETE FROM dbo.Orders
                    WHERE OrderId = @OrderId;";

                await using SqlCommand deleteCommand = new SqlCommand(deleteOrderSql, connection, transaction);
                deleteCommand.Parameters.Add("@OrderId", SqlDbType.Int).Value = orderId;

                int deleted = await deleteCommand.ExecuteNonQueryAsync();
                if (deleted == 0)
                {
                    throw new InvalidOperationException("Заказ не найден в базе данных.");
                }

                await transaction.CommitAsync();
            }
            catch
            {
                await transaction.RollbackAsync();
                throw;
            }
        }

        private static UserAccount MapUserAccount(SqlDataReader reader)
        {
            int roleId = reader.GetInt32(5);
            string roleName = reader.GetString(6);

            UserAccount account = new UserAccount
            {
                UserId = reader.GetInt32(0),
                LastName = reader.GetString(1),
                FirstName = reader.GetString(2),
                MiddleName = reader.IsDBNull(3) ? string.Empty : reader.GetString(3),
                Login = reader.GetString(4),
                RoleId = roleId,
                RoleName = roleName,
                RoleType = ResolveRoleType(roleId, roleName)
            };

            return account;
        }

        private static UserRoleType ResolveRoleType(int roleId, string roleName)
        {
            string normalized = roleName.Trim().ToLowerInvariant();
            if (normalized.Contains("администратор") || roleId == 3)
            {
                return UserRoleType.Administrator;
            }

            if (normalized.Contains("менеджер") || roleId == 2)
            {
                return UserRoleType.Manager;
            }

            return UserRoleType.AuthorizedClient;
        }

        private static ProductCatalogItem MapProductCatalogItem(SqlDataReader reader)
        {
            string? imageFileName = reader.IsDBNull(8) ? null : reader.GetString(8);
            decimal basePrice = reader.GetDecimal(11);
            int totalQuantity = reader.GetInt32(12);
            bool hasPreviousOrders = reader.GetBoolean(13);

            int discountPercent = DiscountCalculator.CalculateDiscountPercent(hasPreviousOrders);
            decimal discountedPrice = DiscountCalculator.CalculateDiscountedPrice(basePrice, discountPercent);

            ProductCatalogItem product = new ProductCatalogItem
            {
                ProductId = reader.GetInt32(0),
                CategoryId = reader.GetInt32(1),
                CategoryName = reader.GetString(2),
                SubcategoryId = reader.GetInt32(3),
                SubcategoryName = reader.GetString(4),
                ManufacturerId = reader.GetInt32(5),
                ManufacturerName = reader.GetString(6),
                ProductName = reader.GetString(7),
                ImageFileName = imageFileName ?? string.Empty,
                ImageFullPath = ImagePathResolver.ResolveProductImagePath(imageFileName),
                Description = reader.IsDBNull(9) ? string.Empty : reader.GetString(9),
                Composition = reader.IsDBNull(10) ? string.Empty : reader.GetString(10),
                BasePrice = basePrice,
                DiscountPercent = discountPercent,
                DiscountedPrice = discountedPrice,
                TotalStockQuantity = totalQuantity,
                StockStatusText = DiscountCalculator.GetStockStatusText(totalQuantity),
                IsCriticalStock = DiscountCalculator.IsCriticalStock(totalQuantity)
            };

            return product;
        }
    }
}
