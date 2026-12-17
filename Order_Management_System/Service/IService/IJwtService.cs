using Order_Management_System.Entity;

namespace Order_Management_System.Service.IService
{
    public interface IJwtService
    {
        Task<string> GenerateToken(Application_user user);
    }
}
