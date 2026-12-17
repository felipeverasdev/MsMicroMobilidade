using MicroMob.Core.Domain.Enums;
using MicroMob.Core.Domain.ValueObjects;
using MicroMob.Core.Interfaces;
using MicroMob.Core.Models;
using MicroMob.Core.Models.Exceptions;
using Microsoft.Extensions.Logging;

namespace MicroMob.Core.Services;

public class AuthService
{
    private readonly IUserRepository _userRepository;
    private readonly IPasswordHasher _passwordHasher;
    private readonly ITokenGenerator _tokenGenerator;
    private readonly ILogger<AuthService> _logger;

    public AuthService(
        IUserRepository userRepository,
        IPasswordHasher passwordHasher,
        ITokenGenerator tokenGenerator,
        ILogger<AuthService> logger)
    {
        _userRepository = userRepository;
        _passwordHasher = passwordHasher;
        _tokenGenerator = tokenGenerator;
        _logger = logger;
    }

    public async Task<LoginResponse> LoginAsync(LoginRequest request)
    {
        if (request is null || string.IsNullOrWhiteSpace(request.Email) || string.IsNullOrWhiteSpace(request.Password))
            throw new UnauthorizedException("E-mail ou senha inválidos.");

        Email email;
        try
        {
            email = Email.Create(request.Email);
        }
        catch (UserException)
        {
            throw new UnauthorizedException("E-mail ou senha inválidos.");
        }

        var user = await _userRepository.GetByEmailAsync(email);

        if (user is null || string.IsNullOrWhiteSpace(user.PasswordHash) || !_passwordHasher.Verify(request.Password, user.PasswordHash))
        {
            _logger.LogWarning("Failed login attempt");
            throw new UnauthorizedException("E-mail ou senha incorretos.");
        }

        if (!user.IsActive || user.Status != UserStatus.Active)
        {
            _logger.LogWarning("Login blocked for inactive user {UserId}", user.Id);
            throw new ForbiddenException("Usuário inativo. Não é possível realizar login.");
        }

        var token = _tokenGenerator.GenerateToken(user);

        _logger.LogInformation("User {UserId} authenticated successfully", user.Id);
        return new LoginResponse(token, user.FullName, user.Email.Value, user.Role, user.Id);
    }
}
