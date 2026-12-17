using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Order_Management_System.DTO;
using Order_Management_System.Security;
using Order_Management_System.Service.IService;

namespace Order_Management_System.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    [Authorize(Roles = RoleNames.Admin)]
    public class InvoicesController : ControllerBase
    {
        private readonly iserviceInvoice _invoiceService;

        public InvoicesController(iserviceInvoice invoiceService)
        {
            _invoiceService = invoiceService;
        }

        [HttpGet]
        public async Task<ActionResult<IEnumerable<InvoicesDTO>>> GetAllInvoices()
        {
            return Ok(await _invoiceService.Get_All_Invoice());
        }

        [HttpGet("{id:int}")]
        public async Task<ActionResult<InvoicesDTO>> GetInvoiceById(int id)
        {
            return Ok(await _invoiceService.Get_Invoice_ById(id));
        }
    }
}
