using MicroMob.Core.Domain.Entities;
using MicroMob.Core.Domain.Enums;
using MicroMob.Core.Interfaces;
using MicroMob.Core.Models;
using MicroMob.Core.Models.Exceptions;
using MicroMob.Core.Models.Mappings;
using Microsoft.Extensions.Logging;

namespace MicroMob.Core.Services;

public class CreateUserService
{
    private readonly IUserRepository _repository;
    private readonly IPasswordHasher _passwordHasher;
    private readonly ILogger<CreateUserService> _logger;

    public CreateUserService(
        IUserRepository repository,
        IPasswordHasher passwordHasher,
        ILogger<CreateUserService> logger)
    {
        _repository = repository;
        _passwordHasher = passwordHasher;
        _logger = logger;
    }

    public async Task<UserResponse> ExecuteAsync(CreateUserRequest request, UserRole? requesterRole = null)
    {
        try
        {
            if (request is null)
                throw new UserException("Os dados do usuário são obrigatórios.", nameof(request));

            if (requesterRole is not null && requesterRole != UserRole.Admin)
                throw new ForbiddenException("Apenas o administrador pode cadastrar novos usuários.");

            var effectiveRole = requesterRole is null ? UserRole.Customer : request.Role;

            if (effectiveRole == UserRole.Admin)
                throw new UserException("Não é permitido cadastrar novos usuários com o perfil de administrador.", "role");

            if (string.IsNullOrWhiteSpace(request.Password) || request.Password.Length < User.MinPasswordLength)
                throw new UserException(
                    $"A senha deve conter pelo menos {User.MinPasswordLength} caracteres.",
                    "password");

            _logger.LogDebug("Attempting to create user with role {UserRole}", effectiveRole);

            var passwordHash = _passwordHasher.Hash(request.Password);
            var effectiveRequest = request with { Role = effectiveRole };
            var user = effectiveRequest.ToDomain(passwordHash);

            if (await _repository.ExistsByEmailAsync(user.Email))
                throw new ConflictException("Já existe um usuário cadastrado com o e-mail informado.", nameof(request.Email));

            if (await _repository.ExistsByCpfAsync(user.Cpf))
                throw new ConflictException("Já existe um usuário cadastrado com o CPF informado.", nameof(request.Cpf));

            await _repository.AddAsync(user);

            _logger.LogInformation("User created successfully with ID {UserId}", user.Id);
            return user.ToResponse();
        }
        catch (ForbiddenException)
        {
            _logger.LogWarning("Unauthorized attempt to create user by role {RequesterRole}", requesterRole);
            throw;
        }
        catch (ConflictException ex)
        {
            _logger.LogWarning("Conflict while creating user on field {Field}", ex.ParamName);
            throw;
        }
        catch (UserException ex)
        {
            _logger.LogWarning("Business rule violation while creating user on field {Field}", ex.ParamName);
            throw;
        }
        catch (ArgumentException ex)
        {
            _logger.LogWarning("Invalid address while creating user on field {Field}", ex.ParamName);
            throw;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "An unexpected error occurred while creating the user");
            throw;
        }
    }
}
