const dashboardMetrics = document.getElementById("dashboard-metrics");
const dashboardContent = document.getElementById("dashboard-content");
const reloadDashboardButton = document.getElementById("btn-atualizar");
const occupancyProgress = document.getElementById("dashboard-occupancy-progress");
const occupancyBar = document.getElementById("dashboard-occupancy-bar");

async function fetchCount(url, params = {}) {
    const { data } = await api.get(url, { params: { page: 1, pageSize: 1, ...params } });
    return typeof data?.totalCount === "number" ? data.totalCount : 0;
}

function formatMetric(value) {
    return typeof value === "number" ? value.toLocaleString("pt-BR") : value;
}

async function loadDashboard() {
    const auth = getAuth();
    const isAdmin = auth?.role === "Admin";
    const isCustomer = auth?.role === "Customer";
    const currentUserId = getCurrentUserId();

    setLoading(dashboardContent, true, "Carregando métricas...");
    setLoading(reloadDashboardButton, true, "Atualizando métricas...", false);

    try {
        const baseRequests = Promise.all([
            fetchCount("/api/v1/stations", { status: "Active" }),
            fetchCount("/api/v1/stations", { status: "Maintenance" }),
            fetchCount("/api/v1/stations", { status: "Active", hasAvailableSpaces: true }),
            fetchCount("/api/v1/spaces", { isOccupied: false }),
            fetchCount("/api/v1/spaces", { isOccupied: true }),
            fetchCount("/api/v1/spaces", { spaceType: "Shared" }),
            fetchCount("/api/v1/vehicles"),
            fetchCount("/api/v1/vehicles", { status: "Available" }),
            fetchCount("/api/v1/vehicles", { isElectric: true }),
            fetchCount("/api/v1/vehicles", { category: "Bicycle" }),
            fetchCount("/api/v1/vehicles", { category: "Scooter" })
        ]);

        const roleRequests = isCustomer
            ? api.get("/api/v1/vehicles", { params: { page: 1, pageSize: 5, status: "InUse" } })
            : Promise.all([
                fetchCount("/api/v1/vehicles", { status: "InUse" }),
                fetchCount("/api/v1/vehicles", { status: "Maintenance" }),
                fetchCount("/api/v1/users"),
                fetchCount("/api/v1/users", { role: "Operator" }),
                fetchCount("/api/v1/users", { role: "Customer" }),
                isAdmin ? fetchCount("/api/v1/users", { status: "Inactive" }) : Promise.resolve(null)
            ]);

        const [
            [
                stationsActive,
                stationsMaintenance,
                stationsWithAvailableSpaces,
                availableSpaces,
                occupiedSpaces,
                sharedSpaces,
                vehiclesTotal,
                vehiclesAvailable,
                vehiclesElectric,
                vehiclesBicycles,
                vehiclesScooters
            ],
            roleResult
        ] = await Promise.all([baseRequests, roleRequests]);

        const totalSpaces = availableSpaces + occupiedSpaces;
        const occupancyPercent = totalSpaces > 0 ? Math.round((occupiedSpaces / totalSpaces) * 100) : 0;

        const metrics = {
            stationsActive,
            stationsMaintenance,
            stationsWithAvailableSpaces,
            totalSpaces,
            availableSpaces,
            occupiedSpaces,
            sharedSpaces,
            occupancyRate: `${occupancyPercent}%`,
            vehiclesTotal,
            vehiclesAvailable,
            vehiclesElectric,
            vehiclesBicycles,
            vehiclesScooters
        };

        if (isCustomer) {
            const items = Array.isArray(roleResult?.data?.items) ? roleResult.data.items : [];
            const myVehicle = items.find(v => v.currentUserId === currentUserId);
            metrics.myVehicle = myVehicle ? `${myVehicle.model} (${myVehicle.serialCode})` : "Nenhum";
        } else {
            const [vehiclesInUse, vehiclesMaintenance, usersTotal, usersOperators, usersCustomers, usersInactive] = roleResult;
            metrics.vehiclesInUse = vehiclesInUse;
            metrics.vehiclesMaintenance = vehiclesMaintenance;
            metrics.usersTotal = usersTotal;
            metrics.usersOperators = usersOperators;
            metrics.usersCustomers = usersCustomers;
            if (isAdmin && usersInactive !== null) {
                metrics.usersInactive = usersInactive;
            }
        }

        if (occupancyProgress && occupancyBar) {
            occupancyProgress.setAttribute("aria-valuenow", String(occupancyPercent));
            occupancyBar.style.width = `${occupancyPercent}%`;
        }

        for (const [name, value] of Object.entries(metrics)) {
            const element = dashboardMetrics.querySelector(`[data-metric="${name}"]`);
            if (element) {
                element.textContent = formatMetric(value);
            }
        }
    } catch (error) {
        showMessage(getErrorMessage(error), "danger");
    } finally {
        setLoading(dashboardContent, false);
        setLoading(reloadDashboardButton, false, "", false);
    }
}

reloadDashboardButton.addEventListener("click", loadDashboard);

if (isAuthenticated()) {
    loadDashboard();
}
