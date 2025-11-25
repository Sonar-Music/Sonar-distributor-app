using SonarDistributorApp.Models;
using SonarDistributorApp.Models.DTOs;

namespace SonarDistributorApp.Services;

public class UserService
{
    private readonly ApiClient _apiClient;

    public UserService(ApiClient apiClient)
    {
        _apiClient = apiClient;
    }

    /// <summary>
    /// Получить информацию о пользователе по ID
    /// </summary>
    public async Task<ApiResponse<NonSensetiveUserDTO>> GetUserAsync(int userId)
    {
        return await _apiClient.GetAsync<NonSensetiveUserDTO>($"/api/User/{userId}");
    }

    /// <summary>
    /// Поиск пользователя по нику (PublicIdentifier или Login)
    /// Использует GET /api/User/{userId}, но нужно найти userId по нику
    /// Для этого можно использовать поиск через список всех пользователей (если есть доступ)
    /// или создать отдельный endpoint для поиска
    /// </summary>
    public async Task<ApiResponse<NonSensetiveUserDTO?>> SearchUserByNicknameAsync(string nickname)
    {
        // TODO: Если есть endpoint для поиска по нику, использовать его
        // Пока используем поиск через список пользователей (требует IamAGod)
        // В будущем можно добавить отдельный endpoint GET /api/User/search?nickname={nickname}
        
        try
        {
            // Попробуем получить список всех пользователей (требует IamAGod)
            var allUsersResponse = await _apiClient.GetAsync<IEnumerable<UserAdminDTO>>("/api/User");
            
            if (allUsersResponse.Success && allUsersResponse.Data != null)
            {
                var user = allUsersResponse.Data
                    .FirstOrDefault(u => 
                        u.PublicIdentifier?.Equals(nickname, StringComparison.OrdinalIgnoreCase) == true ||
                        u.Login?.Equals(nickname, StringComparison.OrdinalIgnoreCase) == true ||
                        u.UserName?.Equals(nickname, StringComparison.OrdinalIgnoreCase) == true);
                
                if (user != null)
                {
                    // Получаем полную информацию о пользователе
                    var userResponse = await GetUserAsync(user.Id);
                    if (userResponse.Success && userResponse.Data != null)
                    {
                        return new ApiResponse<NonSensetiveUserDTO?>
                        {
                            Success = true,
                            Data = userResponse.Data,
                            Message = "Пользователь найден"
                        };
                    }
                }
            }
            
            return new ApiResponse<NonSensetiveUserDTO?>
            {
                Success = false,
                Data = null,
                Message = "Пользователь не найден"
            };
        }
        catch (Exception ex)
        {
            LogService.LogError($"Ошибка при поиске пользователя по нику '{nickname}': {ex.Message}", ex);
            return new ApiResponse<NonSensetiveUserDTO?>
            {
                Success = false,
                Data = null,
                Message = $"Ошибка поиска: {ex.Message}",
                Errors = new List<string> { ex.Message }
            };
        }
    }
}

