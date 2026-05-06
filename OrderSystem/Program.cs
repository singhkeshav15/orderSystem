using System.Data;
using Microsoft.Data.SqlClient;

// ============================================================
//  ADO.NET High-Performance Order System
//  Single-file version — structured into clear sections
//
//  SECTIONS:
//   1. Enums
//   2. Domain Entities  (Product, Inventory, OrderItem)
//   3. Order Aggregate Root  (abstract base class)
//   4. Order Types  (Regular, Express, Bulk)
//   5. Data Access Layer  (IDbExecutor + SqlDbExecutor)
//   6. Repositories  (Order, Product)
//   7. Order Service
//   8. Demo (Main)
// ============================================================


// ============================================================
// SECTION 1 — ENUMS
// ============================================================

enum OrderStatus { Pending, Confirmed, Cancelled }


// ============================================================
// SECTION 2 — DOMAIN ENTITIES
// ============================================================

class Product
{
    public int     ProductId { get; set; }
    public string  Name      { get; set; } = "";
    public decimal Price     { get; set; }
}

class Inventory
{
    public int ProductId         { get; set; }
    public int QuantityAvailable { get; set; }

    // Simple guard — used before adding an item
    public bool HasStock(int requested) => QuantityAvailable >= requested;
}

class OrderItem
{
    public int     OrderItemId  { get; set; }
    public int     OrderId      { get; set; }
    public int     ProductId    { get; set; }
    public string  ProductName  { get; set; } = "";
    public int     Quantity     { get; set; }
    public decimal UnitPrice    { get; set; }

    // Computed — never stored in DB
    public decimal LineTotal => Quantity * UnitPrice;

    public override string ToString() =>
        $"  {ProductName} x{Quantity} @ {UnitPrice:C} = {LineTotal:C}";
}


// ============================================================
// SECTION 3 — ORDER AGGREGATE ROOT (Abstract Base Class)
//
// WHY AGGREGATE ROOT?
//   Order is the main controller. Nothing outside this class
//   can directly add or remove items. All rules live here.
// ============================================================

abstract class Order
{
    public int         OrderId    { get; set; }
    public int         CustomerId { get; set; }
    public OrderStatus Status     { get; private set; } = OrderStatus.Pending;
    public DateTime    CreatedAt  { get; set; } = DateTime.UtcNow;

    // Private list — only Order can modify it (encapsulation)
    private readonly List<OrderItem> _items = new();
    public IReadOnlyList<OrderItem> Items => _items.AsReadOnly();

    // -- Add Item --
    // Rule: quantity must be positive
    // Rule: if same product exists, just increase quantity
    public void AddItem(Product product, int quantity)
    {
        if (quantity <= 0)
            throw new ArgumentException($"Quantity must be > 0. Got: {quantity}");

        var existing = _items.FirstOrDefault(i => i.ProductId == product.ProductId);
        if (existing != null)
        {
            existing.Quantity += quantity;
            return;
        }

        _items.Add(new OrderItem
        {
            ProductId   = product.ProductId,
            ProductName = product.Name,
            Quantity    = quantity,
            UnitPrice   = product.Price
        });
    }

    // -- Remove Item --
    // Rule: product must already be in the order
    public void RemoveItem(int productId)
    {
        var item = _items.FirstOrDefault(i => i.ProductId == productId)
            ?? throw new InvalidOperationException($"Product #{productId} not found in order.");

        _items.Remove(item);
    }

    // -- Checkout --
    // Rule: order must be Pending and must have items
    public void Checkout()
    {
        if (Status != OrderStatus.Pending)
            throw new InvalidOperationException($"Cannot checkout. Status is '{Status}'.");

        if (_items.Count == 0)
            throw new InvalidOperationException("Cannot checkout an empty order.");

        Status = OrderStatus.Confirmed;
    }

    // -- Pricing (each subclass defines its own strategy)
    public abstract decimal CalculateTotal();
    public abstract string  OrderType { get; }

    // -- Summary display
    public override string ToString()
    {
        var sb = new System.Text.StringBuilder();
        sb.AppendLine($"[{OrderType}] Order #{OrderId} | Customer #{CustomerId} | {Status}");
        foreach (var item in _items)
            sb.AppendLine(item.ToString());
        sb.AppendLine($"  TOTAL: {CalculateTotal():C}");
        return sb.ToString();
    }
}


// ============================================================
// SECTION 4 — ORDER TYPES (Polymorphism)
//
// Each type overrides CalculateTotal() with its own rule.
// ============================================================

// Regular: no changes, just sum of line totals
class RegularOrder : Order
{
    public override string  OrderType      => "Regular Order";
    public override decimal CalculateTotal() => Items.Sum(i => i.LineTotal);
}

// Express: flat surcharge added on top
class ExpressOrder : Order
{
    public const decimal Surcharge = 50m;

    public override string  OrderType      => "Express Order";
    public override decimal CalculateTotal() => Items.Sum(i => i.LineTotal) + Surcharge;
}

// Bulk: 10% discount when total quantity is 10 or more
class BulkOrder : Order
{
    public const int     Threshold    = 10;
    public const decimal DiscountRate = 0.10m;

    public override string OrderType => "Bulk Order";

    public override decimal CalculateTotal()
    {
        decimal total = Items.Sum(i => i.LineTotal);
        bool    qualifies = Items.Sum(i => i.Quantity) >= Threshold;
        return qualifies ? total * (1 - DiscountRate) : total;
    }
}


// ============================================================
// SECTION 5 — DATA ACCESS LAYER (IDbExecutor + SqlDbExecutor)
//
// WHY IDbExecutor?
//   Hides ADO.NET plumbing behind a simple interface.
//   Repositories only call Query / Execute / ExecuteScalar.
//   No raw SqlConnection in business code.
// ============================================================

interface IDbExecutor
{
    // Run a SELECT → map each row to T
    IEnumerable<T> Query<T>(string sql, Func<IDataReader, T> map, params SqlParameter[] parameters);

    // Run INSERT / UPDATE / DELETE → returns rows affected
    int Execute(string sql, params SqlParameter[] parameters);

    // Run INSERT with OUTPUT INSERTED.Id → returns new PK
    int ExecuteScalar(string sql, params SqlParameter[] parameters);
}

class SqlDbExecutor : IDbExecutor
{
    private readonly string _connectionString;

    public SqlDbExecutor(string connectionString)
    {
        _connectionString = connectionString;
    }

    public IEnumerable<T> Query<T>(string sql, Func<IDataReader, T> map, params SqlParameter[] parameters)
    {
        var results = new List<T>();

        using var conn = new SqlConnection(_connectionString);
        conn.Open();

        using var cmd = BuildCommand(conn, sql, parameters);
        using var reader = cmd.ExecuteReader();

        while (reader.Read())
            results.Add(map(reader));

        return results;
    }

    public int Execute(string sql, params SqlParameter[] parameters)
    {
        using var conn = new SqlConnection(_connectionString);
        conn.Open();

        using var cmd = BuildCommand(conn, sql, parameters);
        return cmd.ExecuteNonQuery();
    }

    public int ExecuteScalar(string sql, params SqlParameter[] parameters)
    {
        using var conn = new SqlConnection(_connectionString);
        conn.Open();

        using var cmd = BuildCommand(conn, sql, parameters);
        return Convert.ToInt32(cmd.ExecuteScalar());
    }

    // Shared helper — attaches parameters to prevent SQL injection
    private static SqlCommand BuildCommand(SqlConnection conn, string sql, SqlParameter[] parameters)
    {
        var cmd = new SqlCommand(sql, conn);
        if (parameters?.Length > 0)
            cmd.Parameters.AddRange(parameters);
        return cmd;
    }
}


// ============================================================
// SECTION 6 — REPOSITORIES
//
// Each repository handles one table/aggregate.
// Uses IDbExecutor — no SqlConnection here.
// ============================================================

class ProductRepository
{
    private readonly IDbExecutor _db;
    public ProductRepository(IDbExecutor db) => _db = db;

    public Product? GetById(int id) =>
        _db.Query("SELECT ProductId, Name, Price FROM Products WHERE ProductId = @Id",
            r => new Product { ProductId = r.GetInt32(0), Name = r.GetString(1), Price = r.GetDecimal(2) },
            new SqlParameter("@Id", id))
        .FirstOrDefault();

    public Inventory? GetInventory(int productId) =>
        _db.Query("SELECT ProductId, QuantityAvailable FROM Inventory WHERE ProductId = @Id",
            r => new Inventory { ProductId = r.GetInt32(0), QuantityAvailable = r.GetInt32(1) },
            new SqlParameter("@Id", productId))
        .FirstOrDefault();

    public void UpdateInventory(int productId, int newQty) =>
        _db.Execute("UPDATE Inventory SET QuantityAvailable = @Qty WHERE ProductId = @Id",
            new SqlParameter("@Qty", newQty),
            new SqlParameter("@Id", productId));
}

class OrderRepository
{
    private readonly IDbExecutor _db;
    public OrderRepository(IDbExecutor db) => _db = db;

    // Insert order header → return new OrderId
    public int CreateOrder(Order order) =>
        _db.ExecuteScalar(
            "INSERT INTO Orders (CustomerId, OrderType, Status, CreatedAt) OUTPUT INSERTED.OrderId VALUES (@Cid, @Type, @Status, @Date)",
            new SqlParameter("@Cid",    order.CustomerId),
            new SqlParameter("@Type",   order.OrderType),
            new SqlParameter("@Status", order.Status.ToString()),
            new SqlParameter("@Date",   order.CreatedAt));

    // Insert an item → return new OrderItemId
    public int AddItem(OrderItem item) =>
        _db.ExecuteScalar(
            "INSERT INTO OrderItems (OrderId, ProductId, Quantity, UnitPrice) OUTPUT INSERTED.OrderItemId VALUES (@Oid, @Pid, @Qty, @Price)",
            new SqlParameter("@Oid",   item.OrderId),
            new SqlParameter("@Pid",   item.ProductId),
            new SqlParameter("@Qty",   item.Quantity),
            new SqlParameter("@Price", item.UnitPrice));

    // Delete an item
    public void RemoveItem(int orderId, int productId) =>
        _db.Execute("DELETE FROM OrderItems WHERE OrderId = @Oid AND ProductId = @Pid",
            new SqlParameter("@Oid", orderId),
            new SqlParameter("@Pid", productId));

    // Update status after checkout
    public void UpdateStatus(int orderId, OrderStatus status) =>
        _db.Execute("UPDATE Orders SET Status = @Status WHERE OrderId = @Id",
            new SqlParameter("@Status", status.ToString()),
            new SqlParameter("@Id",     orderId));

    // Fetch full order summary (JOIN)
    public string GetSummary(int orderId)
    {
        var items = _db.Query(
            @"SELECT p.Name, oi.Quantity, oi.UnitPrice
              FROM OrderItems oi
              JOIN Products p ON p.ProductId = oi.ProductId
              WHERE oi.OrderId = @Id",
            r => $"  {r.GetString(0)} x{r.GetInt32(1)} @ {r.GetDecimal(2):C}",
            new SqlParameter("@Id", orderId));

        return $"Order #{orderId} Items:\n" + string.Join("\n", items);
    }
}


// ============================================================
// SECTION 7 — ORDER SERVICE
//
// Orchestrates the full order lifecycle.
// Calls the aggregate for business rules,
// calls repositories for persistence.
// ============================================================

class OrderService
{
    private readonly OrderRepository   _orderRepo;
    private readonly ProductRepository _productRepo;

    public OrderService(OrderRepository orderRepo, ProductRepository productRepo)
    {
        _orderRepo   = orderRepo;
        _productRepo = productRepo;
    }

    // 1. Create Order — factory picks the right subtype
    public Order CreateOrder(int customerId, string type)
    {
        Order order = type.ToLower() switch
        {
            "express" => new ExpressOrder(),
            "bulk"    => new BulkOrder(),
            _         => new RegularOrder()
        };
        order.CustomerId = customerId;
        order.OrderId    = _orderRepo.CreateOrder(order);
        Console.WriteLine($"Created {order.OrderType} #{order.OrderId}");
        return order;
    }

    // 2. Add Item — checks inventory, then delegates to aggregate
    public void AddItem(Order order, int productId, int qty)
    {
        var product   = _productRepo.GetById(productId)
            ?? throw new Exception($"Product #{productId} not found.");

        var inventory = _productRepo.GetInventory(productId)
            ?? throw new Exception($"No inventory for Product #{productId}.");

        if (!inventory.HasStock(qty))
            throw new Exception($"Not enough stock. Available: {inventory.QuantityAvailable}");

        order.AddItem(product, qty);   // ← aggregate enforces qty > 0 rule

        _orderRepo.AddItem(new OrderItem
        {
            OrderId   = order.OrderId,
            ProductId = productId,
            Quantity  = qty,
            UnitPrice = product.Price
        });

        Console.WriteLine($"  Added '{product.Name}' x{qty}");
    }

    // 3. Remove Item
    public void RemoveItem(Order order, int productId)
    {
        order.RemoveItem(productId);               // aggregate validates
        _orderRepo.RemoveItem(order.OrderId, productId);
        Console.WriteLine($"  Removed Product #{productId}");
    }

    // 4. Checkout — confirm order + deduct inventory
    public void Checkout(Order order)
    {
        order.Checkout();                          // aggregate validates
        _orderRepo.UpdateStatus(order.OrderId, OrderStatus.Confirmed);

        foreach (var item in order.Items)
        {
            var inv = _productRepo.GetInventory(item.ProductId);
            if (inv != null)
                _productRepo.UpdateInventory(item.ProductId, inv.QuantityAvailable - item.Quantity);
        }

        Console.WriteLine($"  Checked out. Total: {order.CalculateTotal():C}");
    }

    // 5. Fetch Summary
    public void PrintSummary(int orderId) =>
        Console.WriteLine(_orderRepo.GetSummary(orderId));
}


// ============================================================
// SECTION 8 — DEMO (Main)
// ============================================================

Console.WriteLine("=== ADO.NET Order System Demo ===\n");

// NOTE: Change this connection string to point at your SQL Server.
// Run SQL/schema.sql first to create tables and seed data.
const string connString =
    "Server=(localdb)\\MSSQLLocalDB;Database=OrderSystemDb;Trusted_Connection=True;";

var db          = new SqlDbExecutor(connString);
var orderRepo   = new OrderRepository(db);
var productRepo = new ProductRepository(db);
var service     = new OrderService(orderRepo, productRepo);

// -- Scenario 1: Regular Order
Console.WriteLine("-- Regular Order --");
var regular = service.CreateOrder(customerId: 1, type: "regular");
service.AddItem(regular, productId: 1, qty: 2);   // Laptop x2
service.AddItem(regular, productId: 2, qty: 3);   // Mouse x3
Console.WriteLine(regular);
service.Checkout(regular);

// -- Scenario 2: Express Order
Console.WriteLine("-- Express Order (+₹50 surcharge) --");
var express = service.CreateOrder(customerId: 2, type: "express");
service.AddItem(express, productId: 3, qty: 1);   // Keyboard x1
Console.WriteLine(express);
service.Checkout(express);

// -- Scenario 3: Bulk Order
Console.WriteLine("-- Bulk Order (10% off when qty >= 10) --");
var bulk = service.CreateOrder(customerId: 3, type: "bulk");
service.AddItem(bulk, productId: 2, qty: 6);      // Mouse x6
service.AddItem(bulk, productId: 5, qty: 5);      // USB Hub x5 → total=11
Console.WriteLine(bulk);
service.Checkout(bulk);

// -- Scenario 4: Validation guard
Console.WriteLine("-- Validation: qty=0 must throw --");
try
{
    var bad = service.CreateOrder(customerId: 4, type: "regular");
    bad.AddItem(new Product { ProductId = 1, Name = "Test", Price = 100 }, quantity: 0);
}
catch (ArgumentException ex)
{
    Console.WriteLine($"  Caught: {ex.Message}");
}

Console.WriteLine("\nDone.");
