const vehiclesSection = document.getElementById("vehicles");
const vehicleForm = document.getElementById("vehicle-form");
const vehicleElectricCheckbox = document.getElementById("vehicle-electric");
const vehicleBatteryInput = document.getElementById("vehicle-battery");
const vehiclesSearchForm = document.getElementById("vehicles-search-form");
const vehiclesSearchQuery = document.getElementById("vehicles-search-query");
const vehiclesFilterCategory = document.getElementById("vehicles-filter-category");
const vehiclesFilterStatus = document.getElementById("vehicles-filter-status");
const vehiclesFilterElectric = document.getElementById("vehicles-filter-electric");
const vehiclesTableWrapper = document.getElementById("vehicles-table-wrapper");
const vehiclesTbody = document.getElementById("vehicles-tbody");
const vehiclesEmpty = document.getElementById("vehicles-empty");
const vehicleRowTemplate = document.getElementById("vehicle-row-template");

let loadedVehicles = [];

function syncBatteryInput() {
    const isElectric = vehicleElectricCheckbox.checked;
    vehicleBatteryInput.disabled = !isElectric;
    vehicleBatteryInput.required = isElectric;

    if (!isElectric) {
        vehicleBatteryInput.value = "";
    }
}

function renderVehicles() {
    const query = normalizeText(vehiclesSearchQuery?.value);

    const filteredVehicles = loadedVehicles.filter(vehicle => {
        if (!query) return true;
        return normalizeText(vehicle.model).includes(query)
            || normalizeText(vehicle.serialCode).includes(query);
    });

    vehiclesTbody.replaceChildren();

    if (filteredVehicles.length === 0) {
        vehiclesTableWrapper.hidden = true;
        vehiclesEmpty.hidden = false;
        return;
    }

    vehiclesTableWrapper.hidden = false;
    vehiclesEmpty.hidden = true;

    for (const vehicle of filteredVehicles) {
        const row = vehicleRowTemplate.content.cloneNode(true);
        row.querySelector('[data-field="model"]').textContent = vehicle.model;
        row.querySelector('[data-field="serialCode"]').textContent = vehicle.serialCode;
        row.querySelector('[data-field="category"]').textContent = VEHICLE_TYPES[vehicle.category] || vehicle.category;
        row.querySelector('[data-field="electric"]').textContent = vehicle.isElectric
            ? `Sim (${vehicle.batteryLevel}%)`
            : "Não";
        row.querySelector('[data-field="status"]').textContent = VEHICLE_STATUS[vehicle.status] || vehicle.status;
        row.querySelector('[data-field="currentSpace"]').textContent = vehicle.currentSpaceCode || "—";

        const deleteButton = row.querySelector('[data-action="delete-vehicle"]');
        deleteButton.dataset.id = vehicle.id;
        deleteButton.dataset.label = `${vehicle.model} (${vehicle.serialCode})`;

        vehiclesTbody.appendChild(row);
    }
}

async function loadVehicles() {
    const params = {};
    if (vehiclesFilterCategory?.value) {
        params.category = vehiclesFilterCategory.value;
    }
    if (vehiclesFilterStatus?.value) {
        params.status = vehiclesFilterStatus.value;
    }
    if (vehiclesFilterElectric?.value) {
        params.isElectric = vehiclesFilterElectric.value;
    }

    try {
        const { data } = await api.get("/api/v1/vehicles", { params });
        loadedVehicles = Array.isArray(data) ? data : [];
        renderVehicles();
    } catch (error) {
        loadedVehicles = [];
        renderVehicles();
        showMessage(getErrorMessage(error), "danger");
    }
}

async function createVehicle(event) {
    event.preventDefault();
    const form = new FormData(vehicleForm);
    const isElectric = vehicleElectricCheckbox.checked;
    const rawBattery = String(form.get("batteryLevel") || "").trim();

    const payload = {
        category: form.get("category"),
        model: String(form.get("model") || "").trim(),
        serialCode: String(form.get("serialCode") || "").trim(),
        isElectric,
        batteryLevel: isElectric && rawBattery !== "" ? Number(rawBattery) : null
    };

    try {
        await api.post("/api/v1/vehicles", payload);
        vehicleForm.reset();
        syncBatteryInput();
        showMessage(`Veículo "${payload.model}" cadastrado com sucesso.`);
        await loadVehicles();
    } catch (error) {
        showMessage(getErrorMessage(error), "danger");
    }
}

async function deleteVehicle(id, label) {
    if (!id) {
        return;
    }

    const displayLabel = label || "selecionado";

    if (!confirm(`Excluir veículo "${displayLabel}"?`)) {
        return;
    }

    try {
        await api.delete(`/api/v1/vehicles/${id}`);
        showMessage(`Veículo "${displayLabel}" excluído com sucesso.`);
        await loadVehicles();
    } catch (error) {
        showMessage(getErrorMessage(error), "danger");
    }
}

vehicleForm.addEventListener("submit", createVehicle);
vehicleElectricCheckbox.addEventListener("change", syncBatteryInput);

vehiclesSearchForm.addEventListener("submit", event => event.preventDefault());
vehiclesSearchQuery.addEventListener("input", renderVehicles);
vehiclesFilterCategory.addEventListener("change", loadVehicles);
vehiclesFilterStatus.addEventListener("change", loadVehicles);
vehiclesFilterElectric.addEventListener("change", loadVehicles);

vehiclesSection.addEventListener("click", (event) => {
    const button = event.target.closest("[data-action]");
    if (!button) {
        return;
    }

    if (button.dataset.action === "reload-vehicles") {
        loadVehicles();
    } else if (button.dataset.action === "delete-vehicle") {
        deleteVehicle(button.dataset.id, button.dataset.label);
    } else if (button.dataset.action === "clear-vehicle-search") {
        vehiclesSearchForm.reset();
        loadVehicles();
    }
});

if (isAuthenticated()) {
    syncBatteryInput();
    loadVehicles();
}
