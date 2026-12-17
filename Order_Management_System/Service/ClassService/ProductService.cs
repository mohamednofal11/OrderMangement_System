using Order_Management_System.DTO;
using Order_Management_System.Entity;
using Order_Management_System.Exceptions;
using Order_Management_System.Repo.Repo_Interfaces;
using Order_Management_System.Services.Service_Interfaces;

namespace Order_Management_System.Services.Service_classes
{
    public class ProductService : IProductService
    {
        private readonly IproductRepo _productRepo;

        public ProductService(IproductRepo productRepo)
        {
            _productRepo = productRepo;
        }

        public async Task<Productdto> Add_new_product(Product_Without_id product)
        {
            ArgumentNullException.ThrowIfNull(product);
            Validate(product);

            var saved = await _productRepo.Add_new_product(new product
            {
                product_name = product.product_name.Trim(),
                product_price = product.product_price,
                Stock = product.Stock
            });

            return ToDto(saved);
        }

        public Task<List<Productdto>> Get_All_Product()
        {
            return _productRepo.Get_All_Product();
        }

        public async Task<Productdto> Get_Product_By_id(int id)
        {
            if (id <= 0)
                throw new BadRequestException("Invalid product id.");

            var item = await _productRepo.Get_Product_By_id(id);
            return item ?? throw new NotFoundException($"Product {id} was not found.");
        }

        public async Task<Productdto> Update_product(int id, Product_Without_id product)
        {
            ArgumentNullException.ThrowIfNull(product);
            if (id <= 0)
                throw new BadRequestException("Invalid product id.");
            Validate(product);

            var updated = await _productRepo.Update_product(new product
            {
                product_id = id,
                product_name = product.product_name.Trim(),
                product_price = product.product_price,
                Stock = product.Stock
            });

            return updated == null
                ? throw new NotFoundException($"Product {id} was not found.")
                : ToDto(updated);
        }

        private static void Validate(Product_Without_id product)
        {
            if (string.IsNullOrWhiteSpace(product.product_name))
                throw new BadRequestException("Product name is required.");
            if (product.product_price <= 0m)
                throw new BadRequestException("Product price must be greater than zero.");
            if (decimal.Round(product.product_price, 2) != product.product_price)
                throw new BadRequestException("Product price can have at most 2 decimal places.");
            if (product.Stock < 0)
                throw new BadRequestException("Stock cannot be negative.");
        }

        private static Productdto ToDto(product p) => new()
        {
            product_id = p.product_id,
            product_name = p.product_name,
            product_price = p.product_price,
            Stock = p.Stock
        };
    }
}
