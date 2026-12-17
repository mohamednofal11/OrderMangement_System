using Microsoft.EntityFrameworkCore;
using Order_Management_System.Context;
using Order_Management_System.Entity;
using Order_Management_System.Repo.Repo_Interfaces;

namespace Order_Management_System.Repo.Repo_classes
{
    public class InvoiceRepo : IInvoiceRepo
    {
        private readonly context _context;

        public InvoiceRepo(context dbContext)
        {
            _context = dbContext;
        }

        public async Task<IEnumerable<Invoice>> Get_All_Invoice()
        {
            return await _context.Invoices
                .Include(i => i.order)
                .AsNoTracking()
                .OrderBy(i => i.Invoic_id)
                .ToListAsync();
        }

        public async Task<Invoice?> Get_Invoice_ById(int id)
        {
            return await _context.Invoices
                .Include(i => i.order)
                .AsNoTracking()
                .FirstOrDefaultAsync(i => i.Invoic_id == id);
        }
    }
}
