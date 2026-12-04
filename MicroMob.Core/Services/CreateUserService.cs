using MicroMob.Core.Interfaces;
using MicroMob.Core.Models;
using MicroMob.Core.Models.Exceptions;
using MicroMob.Core.Models.Mappings;
using Microsoft.Extensions.Logging;

namespace MicroMob.Core.Services;

public class CreateUserService
{
    private readonly IUserRepository _repository;
    private readonly ILogger<CreateUserService> _logger;

    public CreateUserService(IUserRepository repository, ILogger<CreateUserService> logger)
    {
        _repository = repository;
        _logger = logger;
    }

    public async Task<UserResponse> ExecuteAsync(CreateUserRequest request)
    {
        try
        {
            if (request is null)
                throw new UserException("Os dados do usuário são obrigatórios.", nameof(request));

            _logger.LogDebug("Attempting to create user with role {UserRole}", request.Role);

            var user = request.ToDomain();

            if (await _repository.ExistsByEmailAsync(user.Email))
                throw new ConflictException("Já existe um usuário cadastrado com o e-mail informado.", nameof(request.Email));

            if (await _repository.ExistsByCpfAsync(user.Cpf))
                throw new ConflictException("Já existe um usuário cadastrado com o CPF informado.", nameof(request.Cpf));

            await _repository.AddAsync(user);

            _logger.LogInformation("User created successfully with ID {UserId}", user.Id);
            return user.ToResponse();
        }
        catch (ConflictException ex)
        {
            _logger.LogWarning("Conflict while creating user on field {Field}: {Message}", ex.ParamName, ex.Message);
            throw;
        }
        catch (UserException ex)
        {
            _logger.LogWarning("Business rule violation while creating user on field {Field}: {Message}", ex.ParamName, ex.Message);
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
