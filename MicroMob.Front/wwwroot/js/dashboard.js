const dashboardMetrics = document.getElementById("dashboard-metrics");
const reloadDashboardButton = document.querySelector('[data-action="reload-dashboard"]');

async function loadDashboard() {
    try {
        const responses = await Promise.all([
            api.get("/api/v1/users"),
            api.get("/api/v1/stations"),
            api.get("/api/v1/spaces")
        ]);
        const [users, stations, spaces] = responses.map(response => response.data);

        if (![users, stations, spaces].every(Array.isArray)) {
            throw new Error("A API retornou dados inválidos para atualizar o dashboard.");
        }

        const activeStations = stations.filter(station => station.status === "Active");
        const occupiedSpaces = spaces.filter(space => space.isOccupied).length;
        const availableSpaces = activeStations.reduce((total, station) => total + station.availableSpacesCount, 0);

        const metrics = {
            users: users.length,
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
