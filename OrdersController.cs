using Microsoft.AspNetCore.Mvc;
using ADO_NET_Data_Service.Models;
using ADO_NET_Data_Service.Repositories;

namespace ADO_NET_Data_Service.Controllers;

[ApiController]
[Route("api/[controller]")]
public sealed class OrdersController : ControllerBase
{
    private readonly IProductRepository _repository;

    public OrdersController(IProductRepository repository) => _repository = repository;

    [HttpPost]
    public async Task<IActionResult> Create(CreateOrderRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.CustomerName) || request.Items.Count == 0 ||
            request.Items.Any(x => x.ProductId <= 0 || x.Quantity <= 0))
            return BadRequest(new { message = "Customer name and valid order items are required." });

        try
        {
            var orderId = await _repository.CreateOrderAsync(request);
            return Ok(new { orderId, message = "Order created successfully." });
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }
}
