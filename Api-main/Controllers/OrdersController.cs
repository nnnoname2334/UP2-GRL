using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PR3_API.DTO;
using PR3_API.Models;
using System.Data;

namespace PR3_API.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    [Authorize(Roles = "User,Admin")]
    public class OrdersController : ControllerBase
    {
        private const decimal DeliveryMinimum = 600m;
        private const string StatusPlaced = "Placed";
        private const string StatusProcessing = "Processing";
        private const string StatusShipped = "Shipped";
        private const string StatusReadyForPickup = "ReadyForPickup";
        private const string StatusReceived = "Received";
        private const string StatusCancelled = "Cancelled";

        private readonly PR3_API_DBContext _context;

        public OrdersController(PR3_API_DBContext context)
        {
            _context = context;
        }

        // POST /api/Orders/buy-now
        // Покупка одного товара без предварительного добавления в корзину.
        [HttpPost("buy-now")]
        public async Task<ActionResult<OrderCreatedDto>> BuyNow(BuyNowOrderDto dto)
        {
            if (!TryGetUserId(out var userId))
                return Unauthorized("Не удалось определить пользователя из токена.");

            var lines = new List<RequestedOrderLine>
            {
                new(dto.ClothingSizeId, dto.Quantity)
            };

            return await CreateOrderAsync(userId, lines, dto, fromCart: false);
        }

        // POST /api/Orders/from-cart
        // Оформление всех позиций текущей корзины.
        [HttpPost("from-cart")]
        public async Task<ActionResult<OrderCreatedDto>> CreateFromCart(OrderCheckoutDto dto)
        {
            if (!TryGetUserId(out var userId))
                return Unauthorized("Не удалось определить пользователя из токена.");

            return await CreateOrderAsync(userId, null, dto, fromCart: true);
        }

        // GET /api/Orders/my?sort=newest|oldest
        [HttpGet("my")]
        public async Task<ActionResult<List<OrderSummaryDto>>> GetMyOrders(
            [FromQuery] string sort = "newest")
        {
            if (!TryGetUserId(out var userId))
                return Unauthorized("Не удалось определить пользователя из токена.");

            var query = _context.Orders
                .AsNoTracking()
                .Include(o => o.OrderItems)
                .Where(o => o.UserId == userId);

            if (string.Equals(sort, "newest", StringComparison.OrdinalIgnoreCase) ||
                string.Equals(sort, "desc", StringComparison.OrdinalIgnoreCase))
            {
                query = query.OrderByDescending(o => o.CreatedAt);
            }
            else if (string.Equals(sort, "oldest", StringComparison.OrdinalIgnoreCase) ||
                     string.Equals(sort, "asc", StringComparison.OrdinalIgnoreCase))
            {
                query = query.OrderBy(o => o.CreatedAt);
            }
            else
            {
                return BadRequest("Параметр sort должен иметь значение newest или oldest.");
            }

            var orders = await query.ToListAsync();
            return Ok(orders.Select(MapSummary).ToList());
        }

        // GET /api/Orders/my/15
        [HttpGet("my/{id:int}")]
        public async Task<ActionResult<OrderDetailsDto>> GetMyOrder(int id)
        {
            if (!TryGetUserId(out var userId))
                return Unauthorized("Не удалось определить пользователя из токена.");

            var order = await _context.Orders
                .AsNoTracking()
                .Include(o => o.OrderItems)
                .FirstOrDefaultAsync(o => o.Id == id && o.UserId == userId);

            if (order == null)
                return NotFound("Заказ не найден.");

            return Ok(MapDetails(order));
        }

        // GET /api/Orders/admin?status=Processing
        [Authorize(Roles = "Admin")]
        [HttpGet("admin")]
        public async Task<ActionResult<List<OrderSummaryDto>>> GetAllOrders(
            [FromQuery] string? status = null)
        {
            var query = _context.Orders
                .AsNoTracking()
                .Include(o => o.OrderItems)
                .Include(o => o.User)
                .AsQueryable();

            if (!string.IsNullOrWhiteSpace(status))
            {
                if (!IsKnownStatus(status))
                    return BadRequest("Передан неизвестный статус заказа.");

                query = query.Where(o => o.Status == status);
            }

            var orders = await query
                .OrderByDescending(o => o.CreatedAt)
                .ToListAsync();

            return Ok(orders.Select(MapSummary).ToList());
        }

        // GET /api/Orders/admin/15
        [Authorize(Roles = "Admin")]
        [HttpGet("admin/{id:int}")]
        public async Task<ActionResult<OrderDetailsDto>> GetOrderForAdmin(int id)
        {
            var order = await _context.Orders
                .AsNoTracking()
                .Include(o => o.OrderItems)
                .Include(o => o.User)
                .FirstOrDefaultAsync(o => o.Id == id);

            if (order == null)
                return NotFound("Заказ не найден.");

            return Ok(MapDetails(order));
        }

        // PUT /api/Orders/15/status
        [Authorize(Roles = "Admin")]
        [HttpPut("{id:int}/status")]
        public async Task<IActionResult> UpdateOrderStatus(
            int id,
            UpdateOrderStatusDto dto)
        {
            var requestedStatus = dto.Status?.Trim();
            if (string.IsNullOrWhiteSpace(requestedStatus) || !IsKnownStatus(requestedStatus))
                return BadRequest("Недопустимый статус заказа.");

            await using var transaction = await _context.Database.BeginTransactionAsync(IsolationLevel.Serializable);

            try
            {
                var order = await _context.Orders
                    .Include(o => o.OrderItems)
                    .FirstOrDefaultAsync(o => o.Id == id);

                if (order == null)
                {
                    await transaction.RollbackAsync();
                    return NotFound("Заказ не найден.");
                }

                if (!CanTransition(order, requestedStatus))
                {
                    await transaction.RollbackAsync();
                    return BadRequest($"Нельзя изменить статус заказа с «{GetStatusLabel(order.Status)}» на «{GetStatusLabel(requestedStatus)}».");
                }

                // При отмене возвращаем позиции на склад ровно один раз.
                if (requestedStatus == StatusCancelled)
                {
                    foreach (var item in order.OrderItems)
                    {
                        var affected = await _context.ClothingSizes
                            .Where(s => s.Id == item.ClothingSizeId)
                            .ExecuteUpdateAsync(update => update.SetProperty(
                                s => s.Quantity,
                                s => s.Quantity + item.Quantity));

                        if (affected != 1)
                            throw new InvalidOperationException("Не удалось восстановить складской остаток отменённого заказа.");
                    }
                }

                order.Status = requestedStatus;
                await _context.SaveChangesAsync();
                await transaction.CommitAsync();

                return Ok(new
                {
                    message = "Статус заказа изменён.",
                    orderId = order.Id,
                    status = order.Status,
                    statusLabel = GetStatusLabel(order.Status)
                });
            }
            catch
            {
                await transaction.RollbackAsync();
                throw;
            }
        }

        private async Task<ActionResult<OrderCreatedDto>> CreateOrderAsync(
            int userId,
            List<RequestedOrderLine>? requestedLines,
            OrderCheckoutDto checkout,
            bool fromCart)
        {
            await using var transaction = await _context.Database.BeginTransactionAsync(IsolationLevel.Serializable);

            try
            {
                List<CartItem>? cartItems = null;
                if (fromCart)
                {
                    var cart = await _context.Carts
                        .FirstOrDefaultAsync(c => c.UserId == userId);

                    if (cart == null)
                    {
                        await transaction.RollbackAsync();
                        return BadRequest("Корзина пуста.");
                    }

                    cartItems = await _context.CartItems
                        .Where(i => i.CartId == cart.Id)
                        .ToListAsync();

                    requestedLines = cartItems
                        .Select(i => new RequestedOrderLine(i.ClothingSizeId, i.Quantity))
                        .ToList();
                }

                if (requestedLines == null || requestedLines.Count == 0)
                {
                    await transaction.RollbackAsync();
                    return BadRequest("Нельзя оформить пустой заказ.");
                }

                if (requestedLines.Any(i => i.Quantity <= 0) ||
                    requestedLines.GroupBy(i => i.ClothingSizeId).Any(g => g.Count() > 1))
                {
                    await transaction.RollbackAsync();
                    return BadRequest("В заказе обнаружены некорректные или повторяющиеся позиции.");
                }

                var sizeIds = requestedLines.Select(i => i.ClothingSizeId).ToList();
                var products = await _context.ClothingSizes
                    .AsNoTracking()
                    .Where(s => sizeIds.Contains(s.Id))
                    .Select(s => new
                    {
                        ClothingSizeId = s.Id,
                        ClotheId = s.ClotheId,
                        ProductName = s.Clothe.Name,
                        UnitPrice = s.Clothe.Price,
                        IsAvailable = s.Clothe.IsAvailable,
                        LetterSize = s.LetterSize,
                        NumericSize = s.NumericSize,
                        AvailableQuantity = s.Quantity
                    })
                    .ToListAsync();

                if (products.Count != requestedLines.Count)
                {
                    await transaction.RollbackAsync();
                    return BadRequest("Один или несколько выбранных размеров больше не существуют.");
                }

                var productBySizeId = products.ToDictionary(p => p.ClothingSizeId);
                decimal totalPrice = 0m;

                foreach (var line in requestedLines)
                {
                    var product = productBySizeId[line.ClothingSizeId];

                    if (!product.IsAvailable)
                    {
                        await transaction.RollbackAsync();
                        return BadRequest($"Товар «{product.ProductName}» снят с продажи.");
                    }

                    if (product.AvailableQuantity < line.Quantity)
                    {
                        await transaction.RollbackAsync();
                        return BadRequest($"Недостаточно товара «{product.ProductName}» выбранного размера. Доступно: {product.AvailableQuantity}.");
                    }

                    totalPrice += product.UnitPrice * line.Quantity;
                }

                var deliveryMethod = checkout.DeliveryMethod?.Trim();
                if (string.Equals(deliveryMethod, "Delivery", StringComparison.OrdinalIgnoreCase))
                    deliveryMethod = "Delivery";
                else if (string.Equals(deliveryMethod, "Pickup", StringComparison.OrdinalIgnoreCase))
                    deliveryMethod = "Pickup";
                else
                {
                    await transaction.RollbackAsync();
                    return BadRequest("Способ получения должен быть Delivery или Pickup.");
                }

                if (totalPrice < DeliveryMinimum && deliveryMethod != "Pickup")
                {
                    await transaction.RollbackAsync();
                    return BadRequest("При стоимости заказа меньше 600 рублей доступен только самовывоз из ПВЗ.");
                }

                PickupPoint? pickupPoint = null;
                string? deliveryAddress = null;

                if (deliveryMethod == "Delivery")
                {
                    if (checkout.PickupPointId.HasValue)
                    {
                        await transaction.RollbackAsync();
                        return BadRequest("При доставке по адресу нельзя выбирать ПВЗ.");
                    }

                    deliveryAddress = checkout.DeliveryAddress?.Trim();
                    if (string.IsNullOrWhiteSpace(deliveryAddress))
                    {
                        await transaction.RollbackAsync();
                        return BadRequest("Для доставки необходимо указать адрес.");
                    }
                }
                else
                {
                    if (!checkout.PickupPointId.HasValue)
                    {
                        await transaction.RollbackAsync();
                        return BadRequest("Для самовывоза необходимо выбрать ПВЗ.");
                    }

                    if (!string.IsNullOrWhiteSpace(checkout.DeliveryAddress))
                    {
                        await transaction.RollbackAsync();
                        return BadRequest("При самовывозе адрес доставки указывать не нужно.");
                    }

                    pickupPoint = await _context.PickupPoints
                        .AsNoTracking()
                        .FirstOrDefaultAsync(p => p.Id == checkout.PickupPointId.Value && p.IsActive);

                    if (pickupPoint == null)
                    {
                        await transaction.RollbackAsync();
                        return BadRequest("Выбранный ПВЗ не найден или не работает.");
                    }
                }

                var order = new Order
                {
                    UserId = userId,
                    CreatedAt = DateTime.UtcNow,
                    Status = StatusPlaced,
                    TotalPrice = totalPrice,
                    DeliveryMethod = deliveryMethod,
                    DeliveryAddress = deliveryAddress,
                    PickupPointId = pickupPoint?.Id,
                    PickupPointNameSnapshot = pickupPoint?.Name,
                    PickupPointAddressSnapshot = pickupPoint?.Address
                };

                _context.Orders.Add(order);
                await _context.SaveChangesAsync();

                var orderItems = new List<OrderItem>();

                foreach (var line in requestedLines)
                {
                    var product = productBySizeId[line.ClothingSizeId];

                    // Условное атомарное списание не позволяет продать больше остатка,
                    // даже если несколько клиентов оформляют заказ одновременно.
                    var affected = await _context.ClothingSizes
                        .Where(s => s.Id == line.ClothingSizeId &&
                                    s.Quantity >= line.Quantity &&
                                    s.Clothe.IsAvailable)
                        .ExecuteUpdateAsync(update => update.SetProperty(
                            s => s.Quantity,
                            s => s.Quantity - line.Quantity));

                    if (affected != 1)
                    {
                        await transaction.RollbackAsync();
                        return BadRequest($"Не удалось зарезервировать товар «{product.ProductName}»: остаток изменился или товар снят с продажи.");
                    }

                    orderItems.Add(new OrderItem
                    {
                        OrderId = order.Id,
                        ClothingSizeId = product.ClothingSizeId,
                        Quantity = line.Quantity,
                        UnitPrice = product.UnitPrice,
                        ProductNameSnapshot = product.ProductName,
                        LetterSizeSnapshot = product.LetterSize,
                        NumericSizeSnapshot = product.NumericSize
                    });
                }

                _context.OrderItems.AddRange(orderItems);

                if (cartItems != null)
                    _context.CartItems.RemoveRange(cartItems);

                await _context.SaveChangesAsync();
                await transaction.CommitAsync();

                return Ok(new OrderCreatedDto
                {
                    Message = "Заказ успешно оформлен.",
                    OrderId = order.Id,
                    CreatedAt = order.CreatedAt,
                    Status = order.Status,
                    StatusLabel = GetStatusLabel(order.Status),
                    DeliveryMethod = order.DeliveryMethod,
                    TotalPrice = order.TotalPrice
                });
            }
            catch
            {
                await transaction.RollbackAsync();
                throw;
            }
        }

        private static OrderSummaryDto MapSummary(Order order)
        {
            return new OrderSummaryDto
            {
                Id = order.Id,
                UserId = order.UserId,
                CustomerLogin = order.User?.Login,
                CreatedAt = order.CreatedAt,
                Status = order.Status,
                StatusLabel = GetStatusLabel(order.Status),
                DeliveryMethod = order.DeliveryMethod,
                DeliveryMethodLabel = GetDeliveryMethodLabel(order.DeliveryMethod),
                TotalPrice = order.TotalPrice,
                TotalQuantity = order.OrderItems.Sum(i => i.Quantity)
            };
        }

        private static OrderDetailsDto MapDetails(Order order)
        {
            return new OrderDetailsDto
            {
                Id = order.Id,
                UserId = order.UserId,
                CustomerLogin = order.User?.Login,
                CreatedAt = order.CreatedAt,
                Status = order.Status,
                StatusLabel = GetStatusLabel(order.Status),
                DeliveryMethod = order.DeliveryMethod,
                DeliveryMethodLabel = GetDeliveryMethodLabel(order.DeliveryMethod),
                TotalPrice = order.TotalPrice,
                TotalQuantity = order.OrderItems.Sum(i => i.Quantity),
                DeliveryAddress = order.DeliveryAddress,
                PickupPointId = order.PickupPointId,
                PickupPointName = order.PickupPointNameSnapshot,
                PickupPointAddress = order.PickupPointAddressSnapshot,
                Items = order.OrderItems
                    .OrderBy(i => i.Id)
                    .Select(i => new OrderItemHistoryDto
                    {
                        Id = i.Id,
                        ProductName = i.ProductNameSnapshot,
                        UnitPrice = i.UnitPrice,
                        Quantity = i.Quantity,
                        LineTotal = i.UnitPrice * i.Quantity,
                        LetterSize = i.LetterSizeSnapshot,
                        NumericSize = i.NumericSizeSnapshot
                    })
                    .ToList()
            };
        }

        private static string GetStatusLabel(string status) => status switch
        {
            StatusPlaced => "Оформлен",
            StatusProcessing => "В обработке",
            StatusShipped => "Передан в доставку",
            StatusReadyForPickup => "Готов к выдаче",
            StatusReceived => "Получен",
            StatusCancelled => "Отменён",
            _ => status
        };

        private static string GetDeliveryMethodLabel(string? method) => method switch
        {
            "Delivery" => "Доставка по адресу",
            "Pickup" => "Самовывоз из ПВЗ",
            _ => "Способ получения не указан (старый заказ)"
        };

        private static bool IsKnownStatus(string status) => status is
            StatusPlaced or StatusProcessing or StatusShipped or
            StatusReadyForPickup or StatusReceived or StatusCancelled;

        private static bool CanTransition(Order order, string newStatus)
        {
            if (order.Status == StatusPlaced)
                return newStatus is StatusProcessing or StatusCancelled;

            if (order.Status == StatusProcessing)
            {
                if (newStatus == StatusCancelled)
                    return true;
                if (newStatus == StatusShipped)
                    return order.DeliveryMethod == "Delivery";
                if (newStatus == StatusReadyForPickup)
                    return order.DeliveryMethod == "Pickup";
            }

            if (order.Status == StatusShipped || order.Status == StatusReadyForPickup)
                return newStatus is StatusReceived or StatusCancelled;

            return false;
        }

        private bool TryGetUserId(out int userId)
        {
            var value = User.FindFirst("sub")?.Value;
            return int.TryParse(value, out userId);
        }

        private sealed record RequestedOrderLine(int ClothingSizeId, int Quantity);
    }
}
