using ApiEcommerce.Models;

namespace ApiEcommerce.Repository.IRepository
{
    public interface IProductRepository
    {
        ICollection<Product> GetProducts();

        ICollection<Product> GetProductsInPages(int pageNumber, int pageSize);

        int GetTotalProducts();

        ICollection<Product> GetProductsForCategory(int categoryId);

        ICollection<Product> SearchProducts(string productName);

        Product? GetProduct(int productId);

        bool BuyProduct(string productName, int quantity);

        bool ProductExists(int id);

        bool ProductExists(string productName);

        bool CreateProduct(Product product);

        bool UpdateProduct(Product product);
        
        bool DeleteProduct(Product product);

        bool Save();
    }
}
