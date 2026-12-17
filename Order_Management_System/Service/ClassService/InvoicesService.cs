using Order_Management_System.DTO;
using Order_Management_System.Entity;
using Order_Management_System.Exceptions;
using Order_Management_System.Repo.Repo_Interfaces;
using Order_Management_System.Service.IService;

namespace Order_Management_System.Service.ClassService
{
    public class InvoicesService : iserviceInvoice
    {
        private readonly IInvoiceRepo _invoiceRepo;

        public InvoicesService(IInvoiceRepo invoiceRepo)
        {
            _invoiceRepo = invoiceRepo;
        }

        public async Task<IEnumerable<InvoicesDTO>> Get_All_Invoice()
        {
            var invoices = await _invoiceRepo.Get_All_Invoice();
            return invoices.Select(ToDto).ToList();
        }

        public async Task<InvoicesDTO> Get_Invoice_ById(int id)
        {
            var invoice = await _invoiceRepo.Get_Invoice_ById(id)
                ?? throw new NotFoundException($"Invoice {id} was not found.");
            return ToDto(invoice);
        }

        private static InvoicesDTO ToDto(Invoice invoice) => new()
        {
            Invoic_id = invoice.Invoic_id,
            OrderId = invoice.order_id,
            InvoiceDate = invoice.InvoiceDate,
            TotalAmount = invoice.TotalAmount,
            order_date = invoice.order.order_date,
            status = invoice.order.status,
            PaymentMethod = invoice.order.PaymentMethod
        };
    }
}
