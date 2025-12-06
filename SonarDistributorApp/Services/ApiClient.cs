using System.IO;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using SonarDistributorApp.Models;

namespace SonarDistributorApp.Services;

public class ApiClient
{
    private readonly HttpClient _httpClient;
    private readonly Config _config;
    private string? _accessToken;
    
    public event EventHandler? Unauthorized;

    public ApiClient(Config config)
    {
        _config = config;
        _httpClient = new HttpClient
        {
            BaseAddress = new Uri(_config.BaseUrl)
        };
        _httpClient.DefaultRequestHeaders.Add("X-Device-Name", _config.DeviceName);
    }

    public void SetAccessToken(string? token)
    {
        _accessToken = token;
        if (token != null)
        {
            _httpClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        }
        else
        {
            _httpClient.DefaultRequestHeaders.Authorization = null;
        }
    }

    public string? GetAccessToken() => _accessToken;

    public string GetImageUrl(int imageId)
    {
        return $"{_config.BaseUrl}/api/blob/{imageId}";
    }

    public async Task<byte[]?> GetBlobAsync(int fileId, CancellationToken cancellationToken = default)
    {
        var startTime = DateTime.UtcNow;
        try
        {
            var endpoint = $"/api/blob/{fileId}";
            LogService.LogRequest("GET", endpoint);
            var response = await _httpClient.GetAsync(endpoint, cancellationToken);
            var duration = DateTime.UtcNow - startTime;
            
            if (response.IsSuccessStatusCode)
            {
                var bytes = await response.Content.ReadAsByteArrayAsync(cancellationToken);
                LogService.LogResponse("GET", endpoint, (int)response.StatusCode, $"[Blob data: {bytes.Length} bytes]", duration);
                return bytes;
            }
            else
            {
                var content = await response.Content.ReadAsStringAsync(cancellationToken);
                LogService.LogResponse("GET", endpoint, (int)response.StatusCode, content, duration);
                return null;
            }
        }
        catch (HttpRequestException ex)
        {
            LogService.LogError($"GET /api/blob/{fileId} - Network error", ex);
            return null;
        }
    }

    public async Task<ApiResponse<T>> GetAsync<T>(string endpoint, CancellationToken cancellationToken = default)
    {
        var startTime = DateTime.UtcNow;
        try
        {
            LogService.LogRequest("GET", endpoint);
            var response = await _httpClient.GetAsync(endpoint, cancellationToken);
            var duration = DateTime.UtcNow - startTime;
            var content = await response.Content.ReadAsStringAsync();
            LogService.LogResponse("GET", endpoint, (int)response.StatusCode, content, duration);
            return await HandleResponse<T>(response, content);
        }
        catch (HttpRequestException ex)
        {
            LogService.LogError($"GET {endpoint} - Network error", ex);
            return new ApiResponse<T>
            {
                Success = false,
                Message = "Network error",
                Errors = new List<string> { ex.Message }
            };
        }
    }

    public async Task<ApiResponse<T>> PostAsync<T>(string endpoint, object? data = null, CancellationToken cancellationToken = default)
    {
        var startTime = DateTime.UtcNow;
        try
        {
            string? requestBody = null;
            HttpContent? content = null;
            if (data != null)
            {
                var json = JsonSerializer.Serialize(data, new JsonSerializerOptions
                {
                    DefaultIgnoreCondition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull
                });
                requestBody = json;
                content = new StringContent(json, Encoding.UTF8, "application/json");
            }

            LogService.LogRequest("POST", endpoint, requestBody);
            var response = await _httpClient.PostAsync(endpoint, content, cancellationToken);
            var duration = DateTime.UtcNow - startTime;
            var responseBody = await response.Content.ReadAsStringAsync();
            LogService.LogResponse("POST", endpoint, (int)response.StatusCode, responseBody, duration);
            return await HandleResponse<T>(response, responseBody);
        }
        catch (HttpRequestException ex)
        {
            LogService.LogError($"POST {endpoint} - Network error", ex);
            return new ApiResponse<T>
            {
                Success = false,
                Message = "Network error",
                Errors = new List<string> { ex.Message }
            };
        }
    }

    public async Task<ApiResponse<T>> PutAsync<T>(string endpoint, object? data = null, CancellationToken cancellationToken = default)
    {
        var startTime = DateTime.UtcNow;
        try
        {
            string? requestBody = null;
            HttpContent? content = null;
            if (data != null)
            {
                var json = JsonSerializer.Serialize(data, new JsonSerializerOptions
                {
                    DefaultIgnoreCondition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull
                });
                requestBody = json;
                content = new StringContent(json, Encoding.UTF8, "application/json");
            }

            LogService.LogRequest("PUT", endpoint, requestBody);
            var response = await _httpClient.PutAsync(endpoint, content, cancellationToken);
            var duration = DateTime.UtcNow - startTime;
            var responseBody = await response.Content.ReadAsStringAsync();
            LogService.LogResponse("PUT", endpoint, (int)response.StatusCode, responseBody, duration);
            return await HandleResponse<T>(response, responseBody);
        }
        catch (HttpRequestException ex)
        {
            LogService.LogError($"PUT {endpoint} - Network error", ex);
            return new ApiResponse<T>
            {
                Success = false,
                Message = "Network error",
                Errors = new List<string> { ex.Message }
            };
        }
    }

    public async Task<ApiResponse<T>> DeleteAsync<T>(string endpoint, CancellationToken cancellationToken = default)
    {
        var startTime = DateTime.UtcNow;
        try
        {
            LogService.LogRequest("DELETE", endpoint);
            var response = await _httpClient.DeleteAsync(endpoint, cancellationToken);
            var duration = DateTime.UtcNow - startTime;
            var responseBody = await response.Content.ReadAsStringAsync();
            LogService.LogResponse("DELETE", endpoint, (int)response.StatusCode, responseBody, duration);
            return await HandleResponse<T>(response, responseBody);
        }
        catch (HttpRequestException ex)
        {
            LogService.LogError($"DELETE {endpoint} - Network error", ex);
            return new ApiResponse<T>
            {
                Success = false,
                Message = "Network error",
                Errors = new List<string> { ex.Message }
            };
        }
    }

    public async Task<ApiResponse<T>> PostMultipartAsync<T>(string endpoint, MultipartFormDataContent content, CancellationToken cancellationToken = default)
    {
        var startTime = DateTime.UtcNow;
        try
        {
            LogService.LogRequest("POST", endpoint, "[Multipart Form Data]");
            var response = await _httpClient.PostAsync(endpoint, content, cancellationToken);
            var duration = DateTime.UtcNow - startTime;
            var responseBody = await response.Content.ReadAsStringAsync();
            LogService.LogResponse("POST", endpoint, (int)response.StatusCode, responseBody, duration);
            return await HandleResponse<T>(response, responseBody);
        }
        catch (HttpRequestException ex)
        {
            LogService.LogError($"POST {endpoint} - Network error", ex);
            return new ApiResponse<T>
            {
                Success = false,
                Message = "Network error",
                Errors = new List<string> { ex.Message }
            };
        }
    }

    public async Task<ApiResponse<T>> PutMultipartAsync<T>(string endpoint, MultipartFormDataContent content, CancellationToken cancellationToken = default)
    {
        var startTime = DateTime.UtcNow;
        try
        {
            LogService.LogRequest("PUT", endpoint, "[Multipart Form Data]");
            var response = await _httpClient.PutAsync(endpoint, content, cancellationToken);
            var duration = DateTime.UtcNow - startTime;
            var responseBody = await response.Content.ReadAsStringAsync();
            LogService.LogResponse("PUT", endpoint, (int)response.StatusCode, responseBody, duration);
            return await HandleResponse<T>(response, responseBody);
        }
        catch (HttpRequestException ex)
        {
            LogService.LogError($"PUT {endpoint} - Network error", ex);
            return new ApiResponse<T>
            {
                Success = false,
                Message = "Network error",
                Errors = new List<string> { ex.Message }
            };
        }
    }

    private async Task<ApiResponse<T>> HandleResponse<T>(HttpResponseMessage response, string? content = null)
    {
        // Check for 401 Unauthorized - trigger logout
        if (response.StatusCode == System.Net.HttpStatusCode.Unauthorized)
        {
            LogService.LogError("401 Unauthorized - triggering logout", null);
            Unauthorized?.Invoke(this, EventArgs.Empty);
        }
        
        if (content == null)
        {
            content = await response.Content.ReadAsStringAsync();
        }
        
        var options = new JsonSerializerOptions
        {
            PropertyNameCaseInsensitive = true
        };

        ApiResponse<T>? apiResponse;
        try
        {
            apiResponse = JsonSerializer.Deserialize<ApiResponse<T>>(content, options);
            
            // Handle "empty list" case
            if (apiResponse != null && apiResponse.Data != null)
            {
                var dataJson = JsonSerializer.Serialize(apiResponse.Data);
                if (dataJson == "\"empty list\"")
                {
                    // Return default/empty collection
                    if (typeof(T).IsAssignableTo(typeof(System.Collections.IEnumerable)))
                    {
                        apiResponse.Data = (T?)Activator.CreateInstance(typeof(T));
                    }
                    else
                    {
                        apiResponse.Data = default;
                    }
                }
            }
        }
        catch (Exception ex)
        {
            // If deserialization fails, try to parse as basic response
            try
            {
                var basicResponse = JsonSerializer.Deserialize<ApiResponse<object>>(content, options);
                if (basicResponse != null)
                {
                    apiResponse = new ApiResponse<T>
                    {
                        Success = basicResponse.Success,
                        Message = basicResponse.Message,
                        Details = basicResponse.Details,
                        Errors = basicResponse.Errors
                    };
                }
                else
                {
                    apiResponse = new ApiResponse<T>
                    {
                        Success = false,
                        Message = $"Ошибка обработки ответа сервера",
                        Errors = new List<string> { "Не удалось обработать ответ от сервера" }
                    };
                }
            }
            catch
            {
                // If all parsing fails, create a basic error response
                apiResponse = new ApiResponse<T>
                {
                    Success = false,
                    Message = $"Ошибка обработки ответа сервера",
                    Errors = new List<string> { "Не удалось обработать ответ от сервера" }
                };
            }
        }

        if (apiResponse == null)
        {
            apiResponse = new ApiResponse<T>
            {
                Success = response.IsSuccessStatusCode,
                Message = response.ReasonPhrase ?? "Неизвестная ошибка",
                Errors = new List<string> { "Не удалось обработать ответ от сервера" }
            };
        }

        return apiResponse;
    }

    public void Dispose()
    {
        _httpClient?.Dispose();
    }
}

