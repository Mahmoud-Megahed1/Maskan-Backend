using Maskan.API.Entities; 
namespace Maskan.API.Services
{
    public interface ITokenService
    {
        Task<string> CreateTokenAsync(ApplicationUser user);
    }
}
