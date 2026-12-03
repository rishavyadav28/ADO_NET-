namespace ADO_NET_Data_Service.Models;

public sealed class CreateOrderRequest
{
    public string CustomerName { get; set; } = "";
    public List<OrderItemRequest> Items { get; set; } = new();
}

public sealed class OrderItemRequest
{
    public int ProductId { get; set; }
    public int Quantity { get; set; }
}
