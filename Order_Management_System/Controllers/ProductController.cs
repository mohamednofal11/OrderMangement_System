using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Order_Management_System.DTO;
using Order_Management_System.Security;
using Order_Management_System.Services.Service_Interfaces;

namespace Order_Management_System.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class ProductsController : ControllerBase
    {
        private readonly IProductService _productService;

        public ProductsController(IProductService productService)
        {
            _productService = productService;
        }

        [HttpGet]
        public async Task<ActionResult<List<Productdto>>> GetAll()
        {
            return Ok(await _productService.Get_All_Product());
        }

        [HttpGet("{id:int}")]
        public async Task<ActionResult<Productdto>> GetById(int id)
        {
            return Ok(await _productService.Get_Product_By_id(id));
        }

        [HttpPost]
        [Authorize(Roles = RoleNames.Admin)]
        public async Task<ActionResult<Productdto>> Create([FromBody] Product_Without_id dto)
        {
            var created = await _productService.Add_new_product(dto);
            return CreatedAtAction(nameof(GetById), new { id = created.product_id }, created);
        }

        [HttpPut("{id:int}")]
        [Authorize(Roles = RoleNames.Admin)]
        public async Task<ActionResult<Productdto>> Update(int id, [FromBody] Product_Without_id dto)
        {
            return Ok(await _productService.Update_product(id, dto));
        }
    }
}
