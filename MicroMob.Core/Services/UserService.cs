using System.Text;
using MicroMob.Core.Domain.Entities;
using MicroMob.Core.Domain.Enums;
using MicroMob.Core.Domain.ValueObjects;
using MicroMob.Core.Interfaces;
using MicroMob.Core.Models;
using MicroMob.Core.Models.Exceptions;
using MicroMob.Core.Models.Mappings;
using Microsoft.Extensions.Logging;

namespace MicroMob.Core.Services;

public class UserService
{
    private readonly IUserRepository _userRepository;
    private readonly IVehicleRepository _vehicleRepository;
    private readonly IPasswordHasher _passwordHasher;
    private readonly ILogger<UserService> _logger;

    public UserService(IUserRepository userRepository, IVehicleRepository vehicleRepository, IPasswordHasher passwordHasher,
        ILogger<UserService> logger)
    {
        _userRepository = userRepository;
        _vehicleRepository = vehicleRepository;
        _passwordHasher = passwordHasher;
        _logger = logger;
    }

    public async Task<UserResponse> CreateAsync(CreateUserRequest request, UserRole? requesterRole = null)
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
                throw new UserException($"A senha deve conter pelo menos {User.MinPasswordLength} caracteres.", "password");

            _logger.LogDebug("Attempting to create user with role {UserRole}", effectiveRole);

            var passwordHash = _passwordHasher.Hash(request.Password);
            var effectiveRequest = request with { Role = effectiveRole };
            var user = effectiveRequest.ToDomain(passwordHash);

            if (await _userRepository.ExistsByEmailAsync(user.Email))
                throw new ConflictException("Já existe um usuário cadastrado com o e-mail informado.", nameof(request.Email));

            if (await _userRepository.ExistsByCpfAsync(user.Cpf))
                throw new ConflictException("Já existe um usuário cadastrado com o CPF informado.", nameof(request.Cpf));

            await _userRepository.AddAsync(user);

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

    public async Task<PaginationResponse<UserSummaryResponse>> GetAllAsync(PaginationRequest? pagination = null, UserRole? role = null,
        UserStatus? status = null, string? search = null, UserRole requesterRole = UserRole.Admin, CancellationToken ct = default)
    {
        try
        {
            if (status.HasValue && requesterRole != UserRole.Admin)
                throw new ForbiddenException("Apenas o administrador pode filtrar usuários por status.");

            if (role.HasValue && !Enum.IsDefined(role.Value))
                throw new UserException("A função informada no filtro é inválida.", nameof(role));

            if (status.HasValue && !Enum.IsDefined(status.Value))
                throw new UserException("O status informado no filtro é inválido.", nameof(status));

            var effectivePagination = pagination ?? new PaginationRequest();

            _logger.LogDebug("Fetching users with filters Role={UserRole}, Status={UserStatus}, Page={Page}, PageSize={PageSize}", role, status, effectivePagination.Page, effectivePagination.PageSize);

            var (users, totalCount) = await _userRepository.GetAllAsync(effectivePagination, role, status, search, ct);
            var mapped = users.Select(user => user.ToSummaryResponse()).ToList();

            return new PaginationResponse<UserSummaryResponse>(mapped, effectivePagination.Page, effectivePagination.PageSize, totalCount);
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (ForbiddenException)
        {
            _logger.LogWarning("Unauthorized attempt to filter users by status by role {RequesterRole}", requesterRole);
            throw;
        }
        catch (UserException ex)
        {
            _logger.LogWarning("Invalid filter while fetching users on field {Field}", ex.ParamName);
            throw;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "An unexpected error occurred while fetching users");
            throw;
        }
    }

    public async Task<byte[]> ExportCsvAsync(PaginationRequest? pagination = null, bool exportAll = false, UserRole? role = null,
        UserStatus? status = null, string? search = null, UserRole requesterRole = UserRole.Admin, CancellationToken ct = default)
    {
        try
        {
            if (status.HasValue && requesterRole != UserRole.Admin)
                throw new ForbiddenException("Apenas o administrador pode filtrar usuários por status.");

            if (role.HasValue && !Enum.IsDefined(role.Value))
                throw new UserException("A função informada no filtro é inválida.", nameof(role));

            if (status.HasValue && !Enum.IsDefined(status.Value))
                throw new UserException("O status informado no filtro é inválido.", nameof(status));

            _logger.LogDebug("Exporting users CSV with ExportAll={ExportAll}, Role={UserRole}, Status={UserStatus}", exportAll, role, status);

            var users = exportAll
                ? await _userRepository.GetAllForExportAsync(role, status, search, ct)
                : (await _userRepository.GetAllAsync(pagination ?? new PaginationRequest(), role, status, search, ct)).Items;

            var builder = new StringBuilder();
            builder.AppendLine(CsvHelper.BuildLine("Nome", "E-mail", "CPF", "Função", "Status", "Cidade", "UF"));

            foreach (var user in users)
                builder.AppendLine(CsvHelper.BuildLine(user.FullName, user.Email.Value, user.Cpf.Masked, user.Role, user.Status, user.Address.City, user.Address.State));

            return CsvHelper.ToUtf8Bytes(builder);
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (ForbiddenException)
        {
            _logger.LogWarning("Unauthorized attempt to export users CSV filtered by status by role {RequesterRole}", requesterRole);
            throw;
        }
        catch (UserException ex)
        {
            _logger.LogWarning("Invalid filter while exporting users CSV on field {Field}", ex.ParamName);
            throw;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "An unexpected error occurred while exporting users CSV");
            throw;
        }
    }

    public async Task<UserResponse> GetByIdAsync(long id, CancellationToken ct = default)
    {
        try
        {
            _logger.LogDebug("Attempting to fetch user with ID {UserId}", id);
            var user = await _userRepository.GetByIdAsync(id, ct);

            if (user is null)
                throw new NotFoundException($"Não foi possível encontrar o usuário com o ID '{id}'.", nameof(id));

            return user.ToResponse();
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (NotFoundException)
        {
            _logger.LogWarning("User with ID {UserId} not found", id);
            throw;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "An unexpected error occurred while fetching user with ID {UserId}", id);
            throw;
        }
    }

    public async Task<UserResponse> GetByEmailAsync(string email, CancellationToken ct = default)
    {
        try
        {
            _logger.LogDebug("Attempting to fetch user with email {UserEmail}", email);
            var emailVO = Email.Create(email);

            var user = await _userRepository.GetByEmailAsync(emailVO, ct);
            if (user is null)
                throw new NotFoundException($"Não foi possível encontrar o usuário com o email '{email}'.", nameof(email));

            return user.ToResponse();
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (NotFoundException)
        {
            _logger.LogWarning("User with email {UserEmail} not found", email);
            throw;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "An unexpected error occurred while fetching user with email {UserEmail}", email);
            throw;
        }
    }

    public async Task<UserResponse> UpdateAsync(long id, UpdateUserRequest request, long requesterId = 0, UserRole requesterRole = UserRole.Admin)
    {
        try
        {
            if (request is null)
                throw new UserException("Os dados para atualização do usuário são obrigatórios.", nameof(request));

            if (requesterRole != UserRole.Admin && requesterId != id)
                throw new ForbiddenException("Você só tem permissão para editar a própria conta.");

            _logger.LogDebug("Attempting to update user with ID {UserId}", id);
            var user = await _userRepository.GetByIdAsync(id);

            if (user is null)
                throw new NotFoundException($"Não foi possível encontrar o usuário com o ID '{id}'.", nameof(id));

            if (requesterRole != UserRole.Admin && request.Role != user.Role)
                throw new ForbiddenException("Apenas o administrador pode alterar o perfil de um usuário.");

            if (request.Address is null)
                throw new UserException("O endereço do usuário é obrigatório.", nameof(request.Address));

            if (request.Role == UserRole.Admin && user.Role != UserRole.Admin)
                throw new UserException("Não é permitido promover um usuário para o perfil de administrador.", "role");

            var newEmail = Email.Create(request.Email);
            var newAddress = request.Address.ToDomain();

            if (newEmail != user.Email && await _userRepository.ExistsByEmailExcludingIdAsync(newEmail, id))
                throw new ConflictException("Já existe outro usuário cadastrado com o e-mail informado.", nameof(request.Email));

            user.UpdateDetails(request.FullName, newEmail, newAddress, request.Role);

            await _userRepository.UpdateAsync(user);

            _logger.LogInformation("User with ID {UserId} updated successfully", id);
            return user.ToResponse();
        }
        catch (ForbiddenException)
        {
            _logger.LogWarning("User {RequesterId} attempted to update user {TargetUserId} without permission", requesterId, id);
            throw;
        }
        catch (NotFoundException)
        {
            _logger.LogWarning("User with ID {UserId} not found", id);
            throw;
        }
        catch (ConflictException ex)
        {
            _logger.LogWarning("Conflict while updating user {UserId} on field {Field}", id, ex.ParamName);
            throw;
        }
        catch (UserException ex)
        {
            _logger.LogWarning("Business rule violation while updating user {UserId} on field {Field}", id, ex.ParamName);
            throw;
        }
        catch (ArgumentException ex)
        {
            _logger.LogWarning("Invalid address while updating user {UserId} on field {Field}", id, ex.ParamName);
            throw;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "An unexpected error occurred while updating user with ID {UserId}", id);
            throw;
        }
    }

    public async Task<UserResponse> ChangeStatusAsync(long id, UpdateUserStatusRequest request, UserRole requesterRole = UserRole.Admin)
    {
        try
        {
            if (request is null)
                throw new UserException("Os dados de status do usuário são obrigatórios.", nameof(request));

            if (requesterRole != UserRole.Admin)
                throw new ForbiddenException("Apenas o administrador pode alterar o status de usuários.");

            _logger.LogDebug("Attempting to change status for user with ID {UserId} to {NewStatus}", id, request.Status);
            var user = await _userRepository.GetByIdAsync(id);

            if (user is null)
                throw new NotFoundException($"Não foi possível encontrar o usuário com o ID '{id}'.", nameof(id));

            var previousStatus = user.Status;
            user.ChangeStatus(request.Status);

            if (user.Status != previousStatus)
            {
                await _userRepository.UpdateAsync(user);
                _logger.LogInformation("User {UserId} status changed from {PreviousStatus} to {NewStatus}", id, previousStatus, user.Status);
            }
            else
            {
                _logger.LogDebug("User {UserId} already has status {Status}; skipping persistence update", id, user.Status);
            }

            return user.ToResponse();
        }
        catch (ForbiddenException)
        {
            _logger.LogWarning("Unauthorized attempt to change status of user {UserId} by role {RequesterRole}", id, requesterRole);
            throw;
        }
        catch (NotFoundException)
        {
            _logger.LogWarning("User with ID {UserId} not found", id);
            throw;
        }
        catch (UserException ex)
        {
            _logger.LogWarning("Business rule violation while changing status for user {UserId} on field {Field}", id, ex.ParamName);
            throw;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "An unexpected error occurred while changing status for user with ID {UserId}", id);
            throw;
        }
    }

    public async Task DeleteAsync(long id, long requesterId, UserRole requesterRole)
    {
        try
        {
            if (requesterRole != UserRole.Admin && requesterId != id)
                throw new ForbiddenException("Você só tem permissão para excluir a própria conta.");

            _logger.LogDebug("Attempting to delete user with ID {UserId}", id);
            var user = await _userRepository.GetByIdWithStationsAsync(id);

            if (user is null)
                throw new NotFoundException($"Não foi possível encontrar o usuário com o ID '{id}'.", nameof(id));

            if (user.Role == UserRole.Admin)
                throw new UserException("Não é possível excluir a conta do administrador principal.");

            if (await _vehicleRepository.ExistsByCurrentUserIdAsync(id))
                throw new UserException("Não é possível excluir um usuário que ainda possui um veículo em uso.");

            user.Deactivate();

            await _userRepository.UpdateAsync(user);

            _logger.LogInformation("User with ID {UserId} deleted successfully", id);
        }
        catch (ForbiddenException)
        {
            _logger.LogWarning("User {RequesterId} attempted to delete user {TargetUserId} without permission", requesterId, id);
            throw;
        }
        catch (NotFoundException)
        {
            _logger.LogWarning("User with ID {UserId} not found", id);
            throw;
        }
        catch (UserException ex)
        {
            _logger.LogWarning("Business rule violation while deleting user {UserId} on field {Field}", id, ex.ParamName);
            throw;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "An unexpected error occurred while deleting user with ID {UserId}", id);
            throw;
        }
    }
}
