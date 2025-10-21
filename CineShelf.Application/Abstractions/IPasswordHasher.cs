namespace CineShelf.Application.Abstractions;

public interface IPasswordHasher
{
    (byte[] Hash, byte[] Salt, string Algorithm) Hash(string password);
    bool Verify(string password, byte[] hash, byte[] salt);
}