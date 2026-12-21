namespace MesApi.Contracts;

public record LoginRequest(string? Account, string? Password);
public record LoginResult(string AccessToken, string refreshToken, int ExpiresIn, UserDto User);
public record UserDto(int Id, string Account, string DisplayName, string Role);