using Microsoft.EntityFrameworkCore;
using Order_Management_System.Context;
using Order_Management_System.DTO;
using Order_Management_System.Entity;
using Order_Management_System.Repo.Repo_Interfaces;

namespace Order_Management_System.Repo.Repo_classes
{
    public class ProductRepo : IproductRepo
    {
        private readonly context _context;

        public ProductRepo(context dpcontext)
        {
            _context = dpcontext;
        }

        public async Task<product> Add_new_product(product product)
        {
            await _context.Product.AddAsync(product);
            await _context.SaveChangesAsync();
            return product;
        }

        public async Task<List<Productdto>> Get_All_Product()
        {
            return await _context.Product
                .AsNoTracking()
                .OrderBy(p => p.product_id)
                .Select(p => new Productdto
                {
                    product_id = p.product_id,
                    product_name = p.product_name,
                    product_price = p.product_price,
                    Stock = p.Stock
                })
                .ToListAsync();
        }

        public async Task<Productdto?> Get_Product_By_id(int id)
        {
            return await _context.Product
                .AsNoTracking()
                .Where(p => p.product_id == id)
                .Select(p => new Productdto
                {
                    product_id = p.product_id,
                    product_name = p.product_name,
                    product_price = p.product_price,
                    Stock = p.Stock
                })
                .FirstOrDefaultAsync();
        }

        public async Task<product?> Update_product(product product)
        {
            var stored = await _context.Product.FirstOrDefaultAsync(p => p.product_id == product.product_id);
            if (stored == null)
                return null;

            stored.product_name = product.product_name;
            stored.product_price = product.product_price;
            stored.Stock = product.Stock;

            await _context.SaveChangesAsync();
            return stored;
        }

        public async Task<Dictionary<int, product>> Get_Products_ForUpdate(IEnumerable<int> ids)
        {
            var idList = ids.Distinct().ToList();
            return await _context.Product
                .Where(p => idList.Contains(p.product_id))
                .ToDictionaryAsync(p => p.product_id);
        }
    }
}
