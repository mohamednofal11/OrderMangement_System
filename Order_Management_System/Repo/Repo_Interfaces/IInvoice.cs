using Order_Management_System.Entity;

namespace Order_Management_System.Repo.Repo_Interfaces
{
    public interface IInvoiceRepo
    {
        /// <summary>Returns null when the invoice does not exist.</summary>
        Task<Invoice?> Get_Invoice_ById(int id);

        Task<IEnumerable<Invoice>> Get_All_Invoice();
    }
}
