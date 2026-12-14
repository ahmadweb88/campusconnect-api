using CampusConnect.API.Data;
using CampusConnect.API.Models;
using Microsoft.EntityFrameworkCore;

namespace CampusConnect.API.Services;

public interface IUserService
{
    Task<AuthResponse> RegisterAsync(RegisterRequest request);
    Task<AuthResponse> LoginAsync(LoginRequest request);
    Task<List<UserDto>> GetAllUsersAsync();
}

public class UserService : IUserService
{
    private readonly AppDbContext _db;
    private readonly IJwtService _jwt;

    public UserService(AppDbContext db, IJwtService jwt)
    {
        _db = db;
        _jwt = jwt;
    }

    public async Task<AuthResponse> RegisterAsync(RegisterRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.Email) || string.IsNullOrWhiteSpace(request.Password))
        {
            return new AuthResponse { Success = false, Message = "Email and Password are required." };
        }

        if (request.Password.Length < 6)
        {
            return new AuthResponse { Success = false, Message = "Password must be at least 6 characters." };
        }

        var email = request.Email.Trim().ToLower();

        if (await _db.Users.AnyAsync(u => u.Email == email))
        {
            return new AuthResponse { Success = false, Message = "Email is already registered." };
        }

        // BCrypt password hashing
        var passwordHash = BCrypt.Net.BCrypt.HashPassword(request.Password);

        var user = new User
        {
            FullName = request.FullName.Trim(),
            Email = email,
            PasswordHash = passwordHash,
            StudentId = request.StudentId?.Trim() ?? "",
            Program = request.Program?.Trim() ?? "",
            Semester = request.Semester?.Trim() ?? "",
            CreatedAt = DateTime.UtcNow
        };

        _db.Users.Add(user);
        await _db.SaveChangesAsync();

        var token = _jwt.GenerateToken(user);

        return new AuthResponse
        {
            Success = true,
            Message = "Registration successful.",
            Token = token,
            User = MapToDto(user)
        };
    }

    public async Task<AuthResponse> LoginAsync(LoginRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.Email) || string.IsNullOrWhiteSpace(request.Password))
        {
            return new AuthResponse { Success = false, Message = "Email and Password are required." };
        }

        var email = request.Email.Trim().ToLower();
        var user = await _db.Users.FirstOrDefaultAsync(u => u.Email == email);

        if (user == null || !BCrypt.Net.BCrypt.Verify(request.Password, user.PasswordHash))
        {
            return new AuthResponse { Success = false, Message = "Invalid email or password." };
        }

        var token = _jwt.GenerateToken(user);

        return new AuthResponse
        {
            Success = true,
            Message = "Login successful.",
            Token = token,
            User = MapToDto(user)
        };
    }

    public async Task<List<UserDto>> GetAllUsersAsync()
    {
        return await _db.Users
            .OrderBy(u => u.Id)
            .Select(u => MapToDto(u))
            .ToListAsync();
    }

    private static UserDto MapToDto(User user) => new()
    {
        Id = user.Id,
        FullName = user.FullName,
        Email = user.Email,
        StudentId = user.StudentId,
        Program = user.Program,
        Semester = user.Semester,
        Role = user.Role,
        ProfileImageUrl = user.ProfileImageUrl
    };
}
