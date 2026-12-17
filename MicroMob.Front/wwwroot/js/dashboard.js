const dashboardMetrics = document.getElementById("dashboard-metrics");
const reloadDashboardButton = document.querySelector('[data-action="reload-dashboard"]');

async function loadDashboard() {
    const auth = getAuth();
    const isCustomer = auth?.role === "Customer";
    const currentUserId = getCurrentUserId();

    try {
        const [stations, spaces, thirdResult] = await Promise.all([
            fetchAllItems("/api/v1/stations"),
            fetchAllItems("/api/v1/spaces"),
            isCustomer
                ? fetchAllItems("/api/v1/vehicles")
                : api.get("/api/v1/users", { params: { page: 1, pageSize: 1 } })
        ]);

        if (!Array.isArray(stations) || !Array.isArray(spaces)) {
            throw new Error("A API retornou dados inválidos para atualizar o dashboard.");
        }

        const activeStations = stations.filter(station => station.status === "Active");
        const occupiedSpaces = spaces.filter(space => space.isOccupied).length;
        const availableSpaces = activeStations.reduce((total, station) => total + station.availableSpacesCount, 0);

        const metrics = {
            stations: activeStations.length,
            occupiedSpaces,
            availableSpaces
        };

        if (isCustomer) {
            const vehicles = Array.isArray(thirdResult) ? thirdResult : [];
            const myVehicle = vehicles.find(v => v.currentUserId === currentUserId);
            metrics.myVehicle = myVehicle
                ? `${myVehicle.model} (${myVehicle.serialCode})`
                : "Nenhum";
        } else {
            metrics.users = typeof thirdResult?.data?.totalCount === "number"
                ? thirdResult.data.totalCount
                : 0;
        }

        for (const [name, value] of Object.entries(metrics)) {
            const element = dashboardMetrics.querySelector(`[data-metric="${name}"]`);
            if (element) {
                element.textContent = value;
            }
        }
    } catch (error) {
        showMessage(getErrorMessage(error), "danger");
    }
}

reloadDashboardButton.addEventListener("click", loadDashboard);

if (isAuthenticated()) {
    loadDashboard();
}
