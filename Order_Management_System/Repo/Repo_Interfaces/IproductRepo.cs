using Order_Management_System.DTO;
using Order_Management_System.Entity;

namespace Order_Management_System.Repo.Repo_Interfaces
{
    public interface IproductRepo
    {
        Task<List<Productdto>> Get_All_Product();

        /// <summary>Returns null when the product does not exist.</summary>
        Task<Productdto?> Get_Product_By_id(int id);

        /// <summary>Inserts and saves the product; returns it with its generated id.</summary>
        Task<product> Add_new_product(product product);

        /// <summary>Applies name, price and stock to the stored product and saves. Returns null when it does not exist.</summary>
        Task<product?> Update_product(product product);

        /// <summary>
        /// Loads the products as TRACKED entities (so the caller can change Stock and save together with an order).
        /// Missing ids are simply absent from the result.
        /// </summary>
        Task<Dictionary<int, product>> Get_Products_ForUpdate(IEnumerable<int> ids);
    }
}
