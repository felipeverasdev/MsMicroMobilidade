const vehiclesSection = document.getElementById("vehicles");
const vehicleForm = document.getElementById("vehicle-form");
const vehicleElectricCheckbox = document.getElementById("vehicle-electric");
const vehicleBatteryGroup = document.getElementById("vehicle-battery-group");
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

const vehiclesPaginator = createPaginator({
    wrapper: document.getElementById("vehicles-pagination-wrapper"),
    list: document.getElementById("vehicles-pagination"),
    infoElements: document.querySelectorAll(".vehicles-pagination-info"),
    pageSizeSelect: document.getElementById("vehicles-page-size"),
    onChange: () => loadVehicles()
});

function syncBatteryInput() {
    const isElectric = vehicleElectricCheckbox.checked;
    vehicleBatteryGroup.hidden = !isElectric;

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
    const params = {
        ...vehiclesPaginator.getParams()
    };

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
        loadedVehicles = Array.isArray(data?.items) ? data.items : [];
        vehiclesPaginator.update(data);
        renderVehicles();
    } catch (error) {
        loadedVehicles = [];
        vehiclesPaginator.clear();
        renderVehicles();
        showMessage(getErrorMessage(error), "danger");
    }
}

function validateVehiclePayload(payload) {
    const errors = {};
    const addError = (field, message) => {
        errors[field] = message;
    };

    if (!Object.hasOwn(VEHICLE_TYPES, payload.category)) {
        addError("category", "Selecione uma categoria válida.");
    }

    if (!payload.model) {
        addError("model", "O modelo é obrigatório.");
    }

    if (!payload.serialCode) {
        addError("serialCode", "O número de série / chassi é obrigatório.");
    }

    if (payload.isElectric) {
        if (payload.batteryLevel === null || Number.isNaN(payload.batteryLevel) || payload.batteryLevel < 0 || payload.batteryLevel > 100) {
            addError("batteryLevel", "Informe uma carga de bateria entre 0 e 100.");
        }
    }

    for (const [field, message] of Object.entries(errors)) {
        showFieldError(field, message, vehicleForm);
    }

    return Object.keys(errors).length === 0;
}

async function createVehicle(event) {
    event.preventDefault();
    clearFormErrors(vehicleForm);

    const form = new FormData(vehicleForm);
    const isElectric = vehicleElectricCheckbox.checked;
    const rawBattery = String(form.get("batteryLevel") || "").trim();

    const payload = {
        category: String(form.get("category") || ""),
        model: String(form.get("model") || "").trim(),
        serialCode: String(form.get("serialCode") || "").trim(),
        isElectric,
        batteryLevel: isElectric && rawBattery !== "" ? Number(rawBattery) : null
    };

    if (!validateVehiclePayload(payload)) {
        showMessage("Corrija os campos destacados antes de salvar.", "danger");
        return;
    }

    try {
        await api.post("/api/v1/vehicles", payload);
        vehicleForm.reset();
        syncBatteryInput();
        showMessage("Veículo salvo com sucesso.");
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
        vehiclesPaginator.adjustAfterDelete(loadedVehicles.length);
        showMessage("Veículo excluído com sucesso.");
        await loadVehicles();
    } catch (error) {
        showMessage(getErrorMessage(error), "danger");
    }
}

vehicleForm.addEventListener("submit", createVehicle);
vehicleElectricCheckbox.addEventListener("change", syncBatteryInput);

vehiclesSearchForm.addEventListener("submit", event => event.preventDefault());
vehiclesSearchQuery.addEventListener("input", renderVehicles);
vehiclesFilterCategory.addEventListener("change", () => {
    vehiclesPaginator.reset();
    loadVehicles();
});
vehiclesFilterStatus.addEventListener("change", () => {
    vehiclesPaginator.reset();
    loadVehicles();
});
vehiclesFilterElectric.addEventListener("change", () => {
    vehiclesPaginator.reset();
    loadVehicles();
});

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
        vehiclesPaginator.reset();
        loadVehicles();
    }
});

if (isAuthenticated()) {
    syncBatteryInput();
    loadVehicles();
}
