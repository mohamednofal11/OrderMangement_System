using Order_Management_System.DTO;

namespace Order_Management_System.Service.IService
{
    public interface iserviceInvoice
    {
        /// <summary>Throws NotFoundException when the invoice does not exist.</summary>
        Task<InvoicesDTO> Get_Invoice_ById(int id);

        Task<IEnumerable<InvoicesDTO>> Get_All_Invoice();
    }
}
