using System.Diagnostics;
using Bogus;
using MicroMob.Core.Domain.Entities;
using MicroMob.Core.Domain.Enums;
using MicroMob.Core.Domain.ValueObjects;
using MicroMob.Infra.Data;
using MicroMob.Infra.Security;
using Microsoft.EntityFrameworkCore;

var options = SeederOptions.Parse(args);
var dbPath = ResolveDatabasePath(options.DatabasePath);

if (!File.Exists(dbPath))
{
    Console.Error.WriteLine($"Banco de dados não encontrado em: {dbPath}");
    return 1;
}

Console.WriteLine($"Banco alvo: {dbPath}");
Console.WriteLine($"Configuração: {options.Operators} operadores, {options.Customers} clientes, {options.Stations} estações, {options.SpacesPerStation} vagas/estação, {options.Vehicles} veículos");

var stopwatch = Stopwatch.StartNew();

var dbOptions = new DbContextOptionsBuilder<AppDbContext>().UseSqlite($"Data Source={dbPath}").Options;
await using var context = new AppDbContext(dbOptions);
await context.Database.MigrateAsync();

var passwordHasher = new BCryptPasswordHasher();
var sharedPasswordHash = passwordHasher.Hash(options.Password);

var faker = new Faker("pt_BR");
var random = new Random(42);
var validStates = new[] { "AC", "AL", "AP", "AM", "BA", "CE", "DF", "ES", "GO", "MA", "MT", "MS", "MG", "PA", "PB", "PR", "PE", "PI", "RJ", "RN", "RS", "RO", "RR", "SC", "SP", "SE", "TO" };
var neighborhoods = new[] { "Centro", "Bela Vista", "Pinheiros", "Moema", "Vila Mariana", "Savassi", "Batel", "Água Verde", "Copacabana", "Botafogo", "Boa Viagem", "Moinhos de Vento", "Meireles", "Jardins", "Santana" };
var bicycleModels = new[] { "Caloi Urbam", "Sense Move", "Oggi Hacker", "Soul SL", "Tembici E-Bike", "Caloi E-Vibe" };
var scooterModels = new[] { "Xiaomi M365", "Ninebot Max G30", "Segway E2 Pro", "Foston S09 Pro", "Inokim Light 2", "Dualtron Mini" };

await context.Database.ExecuteSqlRawAsync("PRAGMA synchronous = OFF;");
await context.Database.ExecuteSqlRawAsync("PRAGMA temp_store = MEMORY;");

if (options.ClearExisting)
{
    Console.WriteLine("Limpando dados anteriores (preservando o usuário root)...");
    await context.Database.ExecuteSqlRawAsync("DELETE FROM Spaces;");
    await context.Database.ExecuteSqlRawAsync("DELETE FROM Vehicles;");
    await context.Database.ExecuteSqlRawAsync("DELETE FROM Stations;");
    await context.Database.ExecuteSqlRawAsync("DELETE FROM Users WHERE Role <> 3;");
}

var existingEmails = new HashSet<string>(await context.Users.IgnoreQueryFilters().Select(u => u.Email.Value).ToListAsync(), StringComparer.OrdinalIgnoreCase);
var existingCpfs = new HashSet<string>(await context.Users.IgnoreQueryFilters().Select(u => u.Cpf.Value).ToListAsync());
var existingStationNames = new HashSet<string>(await context.Stations.IgnoreQueryFilters().Select(s => s.Name).ToListAsync(), StringComparer.OrdinalIgnoreCase);
var existingSpaceCodes = new HashSet<string>(await context.Spaces.IgnoreQueryFilters().Select(s => s.Code).ToListAsync(), StringComparer.OrdinalIgnoreCase);
var existingSerialCodes = new HashSet<string>(await context.Vehicles.IgnoreQueryFilters().Select(v => v.SerialCode).ToListAsync(), StringComparer.OrdinalIgnoreCase);

var runTag = DateTime.UtcNow.ToString("yyMMddHHmmss");
const int batchSize = 2500;

Address BuildAddress()
{
    var street = Truncate(faker.Address.StreetName(), 150);
    var number = random.Next(1, 9999).ToString();
    var neighborhood = neighborhoods[random.Next(neighborhoods.Length)];
    var city = Truncate(faker.Address.City(), 100);
    var state = validStates[random.Next(validStates.Length)];
    var zip = $"{random.Next(10010, 99989)}{random.Next(100, 999)}";
    var complement = random.Next(4) == 0 ? $"Apto {random.Next(1, 300)}" : null;
    return Address.Create(street, number, neighborhood, city, state, zip, complement);
}

string NextCleanFullName()
{
    return Truncate($"{faker.Name.FirstName()} {faker.Name.LastName()}", User.MaxFullNameLength);
}

string NextUniqueCpf()
{
    Span<int> digits = stackalloc int[11];
    while (true)
    {
        var allEqual = true;
        for (var i = 0; i < 9; i++)
        {
            digits[i] = faker.Random.Int(0, 9);
            if (i > 0 && digits[i] != digits[0])
                allEqual = false;
        }

        if (allEqual)
            continue;

        var sum1 = 0;
        for (var i = 0; i < 9; i++)
            sum1 += digits[i] * (10 - i);
        var rem1 = sum1 % 11;
        digits[9] = rem1 < 2 ? 0 : 11 - rem1;

        var sum2 = 0;
        for (var i = 0; i < 10; i++)
            sum2 += digits[i] * (11 - i);
        var rem2 = sum2 % 11;
        digits[10] = rem2 < 2 ? 0 : 11 - rem2;

        var cpf = string.Create(11, digits.ToArray(), (span, d) => { for (var i = 0; i < 11; i++) span[i] = (char)('0' + d[i]); });
        if (existingCpfs.Add(cpf))
            return cpf;
    }
}

string NextUniqueEmail(string prefix, int index)
{
    var candidate = $"{prefix}.{runTag}.{index}@micromob-seed.test";
    while (!existingEmails.Add(candidate))
        candidate = $"{prefix}.{runTag}.{index}.{random.Next(1000, 9999)}@micromob-seed.test";
    return candidate;
}

context.ChangeTracker.AutoDetectChangesEnabled = false;
await using var transaction = await context.Database.BeginTransactionAsync();

var operatorIds = new List<long>(options.Operators);
if (options.Operators > 0)
{
    Console.WriteLine($"Gerando {options.Operators:N0} operadores...");
    var operatorBatch = new List<User>(Math.Min(batchSize, options.Operators));
    for (var i = 1; i <= options.Operators; i++)
    {
        var user = new User(NextCleanFullName(), Email.Create(NextUniqueEmail("operador", i)), Cpf.Create(NextUniqueCpf()), BuildAddress(), UserRole.Operator, sharedPasswordHash);
        operatorBatch.Add(user);

        if (operatorBatch.Count >= batchSize || i == options.Operators)
        {
            await context.Users.AddRangeAsync(operatorBatch);
            await context.SaveChangesAsync();
            operatorIds.AddRange(operatorBatch.Select(u => u.Id));
            operatorBatch.Clear();
            context.ChangeTracker.Clear();
        }
    }
}

if (operatorIds.Count == 0)
    operatorIds = await context.Users.AsNoTracking().Where(u => u.Role == UserRole.Operator).Select(u => u.Id).ToListAsync();

if (options.Customers > 0)
{
    Console.WriteLine($"Gerando {options.Customers:N0} clientes...");
    var customerBatch = new List<User>(Math.Min(batchSize, options.Customers));
    for (var i = 1; i <= options.Customers; i++)
    {
        var user = new User(NextCleanFullName(), Email.Create(NextUniqueEmail("cliente", i)), Cpf.Create(NextUniqueCpf()), BuildAddress(), UserRole.Customer, sharedPasswordHash);
        customerBatch.Add(user);

        if (customerBatch.Count >= batchSize || i == options.Customers)
        {
            await context.Users.AddRangeAsync(customerBatch);
            await context.SaveChangesAsync();
            customerBatch.Clear();
            context.ChangeTracker.Clear();
            Console.WriteLine($"  Clientes inseridos: {i:N0}/{options.Customers:N0}");
        }
    }
}

var createdStations = new List<(long Id, StationStatus Status)>(options.Stations);
if (options.Stations > 0 && operatorIds.Count > 0)
{
    Console.WriteLine($"Gerando {options.Stations:N0} estações...");
    var stationBatch = new List<Station>(Math.Min(batchSize, options.Stations));
    for (var i = 1; i <= options.Stations; i++)
    {
        var ownerId = operatorIds[(i - 1) % operatorIds.Count];
        var address = BuildAddress();
        var baseName = $"Estação {address.Neighborhood} {i:D4}";
        var stationName = existingStationNames.Add(baseName) ? baseName : $"Estação {address.Neighborhood} {runTag}-{i:D4}";
        existingStationNames.Add(stationName);

        var capacity = Math.Max(options.SpacesPerStation, random.Next(options.SpacesPerStation, options.SpacesPerStation + 15));
        var is24h = random.Next(10) < 7;
        TimeOnly? opening = is24h ? null : new TimeOnly(random.Next(5, 8), 0);
        TimeOnly? closing = is24h ? null : new TimeOnly(random.Next(20, 23), 0);
        var status = random.Next(10) < 9 ? StationStatus.Active : StationStatus.Maintenance;
        var reference = random.Next(3) == 0 ? $"Próximo ao metrô {address.Neighborhood}" : null;

        stationBatch.Add(new Station(ownerId, stationName, address, capacity, is24h, opening, closing, status, reference));

        if (stationBatch.Count >= batchSize || i == options.Stations)
        {
            await context.Stations.AddRangeAsync(stationBatch);
            await context.SaveChangesAsync();
            createdStations.AddRange(stationBatch.Select(s => (s.Id, s.Status)));
            stationBatch.Clear();
            context.ChangeTracker.Clear();
        }
    }
}

var createdActiveSpacesCount = 0;
if (createdStations.Count > 0 && options.SpacesPerStation > 0)
{
    var totalSpacesTarget = createdStations.Count * options.SpacesPerStation;
    Console.WriteLine($"Gerando {totalSpacesTarget:N0} vagas...");
    var spaceBatch = new List<Space>(Math.Min(batchSize, totalSpacesTarget));
    var spaceSeq = 0;

    foreach (var station in createdStations)
    {
        for (var j = 1; j <= options.SpacesPerStation; j++)
        {
            spaceSeq++;
            var code = $"E{station.Id:D3}-V{j:D3}";
            while (!existingSpaceCodes.Add(code))
                code = $"S{station.Id:D3}-{spaceSeq:D5}";

            var isShared = random.Next(10) < 4;
            var spaceType = isShared ? SpaceType.Shared : SpaceType.Normal;
            VehicleType? allowed = isShared ? null : (random.Next(2) == 0 ? VehicleType.Bicycle : VehicleType.Scooter);
            var hasCharging = random.Next(10) < 6;

            spaceBatch.Add(new Space(station.Id, code, spaceType, allowed, hasCharging));
            if (station.Status == StationStatus.Active)
                createdActiveSpacesCount++;

            if (spaceBatch.Count >= batchSize)
            {
                await context.Spaces.AddRangeAsync(spaceBatch);
                await context.SaveChangesAsync();
                spaceBatch.Clear();
                context.ChangeTracker.Clear();
            }
        }
    }

    if (spaceBatch.Count > 0)
    {
        await context.Spaces.AddRangeAsync(spaceBatch);
        await context.SaveChangesAsync();
        spaceBatch.Clear();
        context.ChangeTracker.Clear();
    }
}

if (options.Vehicles > 0)
{
    Console.WriteLine($"Gerando {options.Vehicles:N0} veículos...");
    var vehicleBatch = new List<Vehicle>(Math.Min(batchSize, options.Vehicles));
    for (var i = 1; i <= options.Vehicles; i++)
    {
        var category = random.Next(2) == 0 ? VehicleType.Bicycle : VehicleType.Scooter;
        var model = category == VehicleType.Bicycle ? bicycleModels[random.Next(bicycleModels.Length)] : scooterModels[random.Next(scooterModels.Length)];
        var prefix = category == VehicleType.Bicycle ? "BIC" : "SCT";
        var serial = $"{prefix}-{runTag[6..]}-{i:D5}";
        while (!existingSerialCodes.Add(serial))
            serial = $"{prefix}-{random.Next(100000, 999999)}-{i:D5}";

        var isElectric = category == VehicleType.Scooter ? random.Next(10) < 8 : random.Next(10) < 4;
        int? battery = isElectric ? random.Next(25, 101) : null;
        var vehicle = new Vehicle(category, model, serial, isElectric, battery);

        if (random.Next(20) == 0)
            vehicle.ChangeStatus(VehicleStatus.Maintenance);

        vehicleBatch.Add(vehicle);

        if (vehicleBatch.Count >= batchSize || i == options.Vehicles)
        {
            await context.Vehicles.AddRangeAsync(vehicleBatch);
            await context.SaveChangesAsync();
            vehicleBatch.Clear();
            context.ChangeTracker.Clear();
        }
    }
}

var targetParks = (int)(createdActiveSpacesCount * 0.6);
if (targetParks > 0 && options.Vehicles > 0)
{
    Console.WriteLine("Estacionando veículos compatíveis nas vagas...");
    var freeSpaces = await context.Spaces.Include(s => s.Station)
        .Where(s => !s.IsOccupied && s.Station != null && s.Station.Status == StationStatus.Active)
        .OrderByDescending(s => s.Id).Take(targetParks).ToListAsync();

    var availableVehicles = await context.Vehicles.Include(v => v.CurrentSpace)
        .Where(v => v.Status == VehicleStatus.Available && v.CurrentSpace == null && v.CurrentUserId == null)
        .OrderByDescending(v => v.Id).Take(options.Vehicles).ToListAsync();

    var vehiclePool = new LinkedList<Vehicle>(availableVehicles);
    var parkedCount = 0;

    foreach (var space in freeSpaces)
    {
        var node = vehiclePool.First;
        while (node is not null)
        {
            var v = node.Value;
            var matchesType = space.SpaceType == SpaceType.Shared || space.AllowedVehicleType == v.Category;
            var matchesCharge = !v.IsElectric || space.HasChargingPoint;

            if (matchesType && matchesCharge)
            {
                space.Occupy(v);
                vehiclePool.Remove(node);
                parkedCount++;
                break;
            }

            node = node.Next;
        }
    }

    context.ChangeTracker.AutoDetectChangesEnabled = true;
    await context.SaveChangesAsync();
    Console.WriteLine($"  Veículos estacionados: {parkedCount:N0}");
}

await transaction.CommitAsync();
await context.Database.ExecuteSqlRawAsync("PRAGMA synchronous = NORMAL;");

stopwatch.Stop();
Console.WriteLine($"Carga concluída em {stopwatch.Elapsed.TotalSeconds:F2}s.");
Console.WriteLine($"Senha padrão dos usuários gerados: {options.Password}");
return 0;

static string Truncate(string value, int maxLength)
{
    var trimmed = value.Trim();
    return trimmed.Length <= maxLength ? trimmed : trimmed[..maxLength];
}

static string ResolveDatabasePath(string? customPath)
{
    if (!string.IsNullOrWhiteSpace(customPath))
        return Path.GetFullPath(customPath);

    var candidates = new[]
    {
        Path.GetFullPath(Path.Combine(Directory.GetCurrentDirectory(), "MicroMob.API", "micromob.db")),
        Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", "..", "MicroMob.API", "micromob.db"))
    };

    return candidates.FirstOrDefault(File.Exists) ?? candidates[0];
}

sealed record SeederOptions(int Customers, int Operators, int Stations, int SpacesPerStation, int Vehicles, string Password, string? DatabasePath, bool ClearExisting)
{
    public static SeederOptions Parse(string[] args)
    {
        var customers = 80000;
        var operators = 50;
        var stations = 120;
        var spacesPerStation = 20;
        var vehicles = 3000;
        var password = "Teste@123";
        string? dbPath = null;
        var clearExisting = false;

        for (var i = 0; i < args.Length; i++)
        {
            switch (args[i])
            {
                case "--customers" when i + 1 < args.Length && int.TryParse(args[++i], out var c):
                    customers = Math.Max(0, c);
                    break;
                case "--operators" when i + 1 < args.Length && int.TryParse(args[++i], out var o):
                    operators = Math.Max(0, o);
                    break;
                case "--stations" when i + 1 < args.Length && int.TryParse(args[++i], out var s):
                    stations = Math.Max(0, s);
                    break;
                case "--spaces-per-station" when i + 1 < args.Length && int.TryParse(args[++i], out var sp):
                    spacesPerStation = Math.Max(0, sp);
                    break;
                case "--vehicles" when i + 1 < args.Length && int.TryParse(args[++i], out var v):
                    vehicles = Math.Max(0, v);
                    break;
                case "--password" when i + 1 < args.Length:
                    password = args[++i];
                    break;
                case "--db" when i + 1 < args.Length:
                    dbPath = args[++i];
                    break;
                case "--clear":
                    clearExisting = true;
                    break;
            }
        }

        return new SeederOptions(customers, operators, stations, spacesPerStation, vehicles, password, dbPath, clearExisting);
    }
}
