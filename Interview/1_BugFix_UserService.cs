// PR: Fix null pointer exception when user profile is empty
// Before: UserService.cs would crash when user.Profile was null

using Microsoft.Extensions.Logging;

namespace InterviewPR.Services;

public class UserService
{
    private readonly ILogger<UserService> _logger;
    private readonly IUserRepository _userRepository;

    public UserService(ILogger<UserService> logger, IUserRepository userRepository)
    {
        _logger = logger;
        _userRepository = userRepository;
    }

    // BEFORE (buggy code):
    // public string GetUserDisplayName(int userId)
    // {
    //     var user = _userRepository.GetById(userId);
    //     return $"{user.Profile.FirstName} {user.Profile.LastName}";  // NullReferenceException if Profile is null
    // }

    // AFTER (fixed code):
    public string GetUserDisplayName(int userId)
    {
        var user = _userRepository.GetById(userId);
        
        // Handle null user
        if (user == null)
        {
            _logger.LogWarning("User with ID {UserId} not found", userId);
            return "Unknown User";
        }

        // Handle null profile
        if (user.Profile == null)
        {
            _logger.LogWarning("User {UserId} has no profile", userId);
            return user.Username ?? "Unknown User";
        }

        // Handle null name fields
        var firstName = user.Profile.FirstName ?? "";
        var lastName = user.Profile.LastName ?? "";
        
        if (string.IsNullOrWhiteSpace(firstName) && string.IsNullOrWhiteSpace(lastName))
        {
            return user.Username ?? "Unknown User";
        }

        return $"{firstName} {lastName}".Trim();
    }
}

// Supporting models
public class User
{
    public int Id { get; set; }
    public string? Username { get; set; }
    public UserProfile? Profile { get; set; }
}

public class UserProfile
{
    public string? FirstName { get; set; }
    public string? LastName { get; set; }
    public string? Email { get; set; }
}

public interface IUserRepository
{
    User? GetById(int id);
}
