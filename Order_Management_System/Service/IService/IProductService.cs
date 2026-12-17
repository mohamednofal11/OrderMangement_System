using Order_Management_System.DTO;

namespace Order_Management_System.Services.Service_Interfaces
{
    public interface IProductService
    {
        Task<Productdto> Add_new_product(Product_Without_id product);
        Task<List<Productdto>> Get_All_Product();
        Task<Productdto> Get_Product_By_id(int id);
        Task<Productdto> Update_product(int id, Product_Without_id product);
    }
}
