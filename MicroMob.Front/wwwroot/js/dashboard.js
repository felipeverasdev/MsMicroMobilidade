const dashboardMetrics = document.getElementById("dashboard-metrics");
const reloadDashboardButton = document.querySelector('[data-action="reload-dashboard"]');

async function loadDashboard() {
    try {
        const [usersResponse, stations, spaces] = await Promise.all([
            api.get("/api/v1/users", { params: { page: 1, pageSize: 1 } }),
            fetchAllItems("/api/v1/stations"),
            fetchAllItems("/api/v1/spaces")
        ]);

        const totalUsers = typeof usersResponse.data?.totalCount === "number"
            ? usersResponse.data.totalCount
            : 0;

        if (!Array.isArray(stations) || !Array.isArray(spaces)) {
            throw new Error("A API retornou dados inválidos para atualizar o dashboard.");
        }

        const activeStations = stations.filter(station => station.status === "Active");
        const occupiedSpaces = spaces.filter(space => space.isOccupied).length;
        const availableSpaces = activeStations.reduce((total, station) => total + station.availableSpacesCount, 0);

        const metrics = {
            users: totalUsers,
            stations: activeStations.length,
            occupiedSpaces,
            availableSpaces
        };

        for (const [name, value] of Object.entries(metrics)) {
            dashboardMetrics.querySelector(`[data-metric="${name}"]`).textContent = value;
        }
    } catch (error) {
        showMessage(getErrorMessage(error), "danger");
    }
}

reloadDashboardButton.addEventListener("click", loadDashboard);

if (isAuthenticated()) {
    loadDashboard();
}
