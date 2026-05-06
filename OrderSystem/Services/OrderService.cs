using OrderSystem.Domain.Entities;
using OrderSystem.Domain.Enums;
using OrderSystem.Repositories;

namespace OrderSystem.Services
{
    /// <summary>
    /// Orchestrates all order operations.
    /// Bridges domain logic (Order aggregate) with persistence (repositories).
    /// </summary>
    public class OrderService
    {
        private readonly IOrderRepository   _orderRepo;
        private readonly IProductRepository _productRepo;

        public OrderService(IOrderRepository orderRepo, IProductRepository productRepo)
        {
            _orderRepo   = orderRepo   ?? throw new ArgumentNullException(nameof(orderRepo));
            _productRepo = productRepo ?? throw new ArgumentNullException(nameof(productRepo));
        }

        // ── 1. Create Order ────────────────────────────────────────────────────────

        /// <summary>
        /// Factory method: creates the correct Order subtype and persists the header.
        /// </summary>
        /// <param name="customerId">Customer placing the order.</param>
        /// <param name="orderType">"Regular" | "Express" | "Bulk"</param>
        public Order CreateOrder(int customerId, string orderType)
        {
            Order order = orderType.ToLower() switch
            {
                "express" => new ExpressOrder(),
                "bulk"    => new BulkOrder(),
                _         => new RegularOrder()     // default: Regular
            };

            order.CustomerId = customerId;
            order.CreatedAt  = DateTime.UtcNow;

            // Persist header to DB — gets back the generated PK
            int newId    = _orderRepo.CreateOrder(order);
            order.OrderId = newId;

            Console.WriteLine($"[OrderService] Created {order.OrderType} #{order.OrderId} for Customer #{customerId}");
            return order;
        }

        // ── 2. Add Item ────────────────────────────────────────────────────────────

        /// <summary>
        /// Validates inventory, delegates add to the aggregate, then persists the item.
        /// </summary>
        public void AddItemToOrder(Order order, int productId, int quantity)
        {
            // a) Load product
            var product = _productRepo.GetById(productId)
                ?? throw new InvalidOperationException($"Product #{productId} not found.");

            // b) Check inventory
            var inventory = _productRepo.GetInventory(productId)
                ?? throw new InvalidOperationException($"No inventory record for Product #{productId}.");

            if (!inventory.HasStock(quantity))
                throw new InvalidOperationException(
                    $"Insufficient stock for '{product.Name}'. " +
                    $"Requested: {quantity}, Available: {inventory.QuantityAvailable}");

            // c) Let the aggregate enforce its own rules (qty > 0 etc.)
            order.AddItem(product, quantity);

            // d) Persist the item
            var addedItem = order.Items.First(i => i.ProductId == productId);
            var itemToSave = new OrderItem
            {
                OrderId     = order.OrderId,
                ProductId   = productId,
                ProductName = product.Name,
                Quantity    = quantity,
                UnitPrice   = product.Price
            };

            int newItemId = _orderRepo.AddItem(itemToSave);
            Console.WriteLine($"[OrderService] Added '{product.Name}' x{quantity} to Order #{order.OrderId} (ItemId: {newItemId})");
        }

        // ── 3. Remove Item ─────────────────────────────────────────────────────────

        /// <summary>
        /// Delegates removal to the aggregate, then deletes from DB.
        /// </summary>
        public void RemoveItemFromOrder(Order order, int productId)
        {
            // Aggregate enforces: throws if product not in order
            order.RemoveItem(productId);

            _orderRepo.RemoveItem(order.OrderId, productId);
            Console.WriteLine($"[OrderService] Removed Product #{productId} from Order #{order.OrderId}");
        }

        // ── 4. Checkout ────────────────────────────────────────────────────────────

        /// <summary>
        /// Confirms the order and deducts inventory for each item.
        /// </summary>
        public void Checkout(Order order)
        {
            // Aggregate enforces: not empty, must be Pending
            order.Checkout();

            // Persist status change
            _orderRepo.UpdateStatus(order.OrderId, OrderStatus.Confirmed);

            // Deduct inventory for each item
            foreach (var item in order.Items)
            {
                var inventory = _productRepo.GetInventory(item.ProductId);
                if (inventory != null)
                {
                    int newQty = inventory.QuantityAvailable - item.Quantity;
                    _productRepo.UpdateInventory(item.ProductId, newQty);
                }
            }

            Console.WriteLine($"[OrderService] Order #{order.OrderId} confirmed. Total: ₹{order.CalculateTotal():F2}");
        }

        // ── 5. Fetch Order Summary ─────────────────────────────────────────────────

        /// <summary>
        /// Returns a formatted order summary from the database.
        /// </summary>
        public OrderSummary GetSummary(int orderId)
        {
            var summary = _orderRepo.GetOrderSummary(orderId)
                ?? throw new InvalidOperationException($"Order #{orderId} not found.");

            return summary;
        }

        /// <summary>
        /// Prints the order summary to the console in a readable format.
        /// </summary>
        public void PrintSummary(int orderId)
        {
            var s = GetSummary(orderId);

            Console.WriteLine();
            Console.WriteLine($"╔══════════════════════════════════════════════╗");
            Console.WriteLine($"  ORDER SUMMARY — #{s.OrderId} [{s.OrderType}]");
            Console.WriteLine($"  Customer : #{s.CustomerId}");
            Console.WriteLine($"  Status   : {s.Status}");
            Console.WriteLine($"  Date     : {s.CreatedAt:yyyy-MM-dd HH:mm} UTC");
            Console.WriteLine($"  Items:");
            foreach (var item in s.Items)
                Console.WriteLine($"    {item}");
            Console.WriteLine($"  Total    : ₹{s.Total:F2}");
            Console.WriteLine($"╚══════════════════════════════════════════════╝");
            Console.WriteLine();
        }
    }
}
