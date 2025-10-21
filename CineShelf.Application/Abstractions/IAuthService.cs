using System.Threading.Tasks;
using CineShelf.Domain.Models;

namespace CineShelf.Application.Abstractions;

public interface IAuthService
{
    User? CurrentUser { get; }
    Task<User> SignUpAsync(string username, string? email, string password);
    Task<User> SignInAsync(string usernameOrEmail, string password);
    Task<User?> TryAutoLoginAsync();
    Task SignOutAsync();
}