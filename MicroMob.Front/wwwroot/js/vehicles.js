const vehiclesSection = document.getElementById("vehicles");
const vehicleFormDetails = document.getElementById("vehicle-form-details");
const vehicleFormSummary = document.getElementById("vehicle-form-summary");
const vehicleForm = document.getElementById("vehicle-form");
const vehicleEditIdInput = document.getElementById("vehicle-edit-id");
const vehicleSubmitButton = document.getElementById("vehicle-submit-button");
const vehicleCancelEditButton = document.getElementById("vehicle-cancel-edit");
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
const reloadVehiclesButton = document.getElementById("btn-atualizar");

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

function resetVehicleFormMode() {
    vehicleForm.reset();
    if (vehicleEditIdInput) vehicleEditIdInput.value = "";
    if (vehicleFormSummary) vehicleFormSummary.textContent = "Cadastrar veículo";
    if (vehicleSubmitButton) vehicleSubmitButton.textContent = "Salvar veículo";
    if (vehicleCancelEditButton) vehicleCancelEditButton.hidden = true;
    clearFormErrors(vehicleForm);
    syncBatteryInput();
}

function startEditVehicle(id) {
    const vehicle = loadedVehicles.find(item => String(item.id) === String(id));
    if (!vehicle) {
        return;
    }

    clearFormErrors(vehicleForm);
    vehicleEditIdInput.value = vehicle.id;
    vehicleForm.elements.category.value = vehicle.category;
    vehicleForm.elements.model.value = vehicle.model;
    vehicleForm.elements.serialCode.value = vehicle.serialCode;
    vehicleElectricCheckbox.checked = Boolean(vehicle.isElectric);
    syncBatteryInput();
    if (vehicle.isElectric && vehicle.batteryLevel !== null && vehicle.batteryLevel !== undefined) {
        vehicleBatteryInput.value = vehicle.batteryLevel;
    }

    if (vehicleFormSummary) vehicleFormSummary.textContent = "Editar veículo";
    if (vehicleSubmitButton) vehicleSubmitButton.textContent = "Atualizar veículo";
    if (vehicleCancelEditButton) vehicleCancelEditButton.hidden = false;
    if (vehicleFormDetails) vehicleFormDetails.open = true;
    vehicleForm.scrollIntoView({ behavior: "smooth", block: "nearest" });
}

function getVehicleFilterParams() {
    const params = {};
    const search = String(vehiclesSearchQuery?.value || "").trim();
    if (search) params.search = search;
    if (vehiclesFilterCategory?.value) params.category = vehiclesFilterCategory.value;
    if (vehiclesFilterStatus?.value) params.status = vehiclesFilterStatus.value;
    if (vehiclesFilterElectric?.value) params.isElectric = vehiclesFilterElectric.value;
    return params;
}

function renderVehicles() {
    const auth = getAuth();
    const isStaff = auth?.role === "Admin" || auth?.role === "Operator";
    const currentUserId = getCurrentUserId();

    vehiclesTbody.replaceChildren();

    if (loadedVehicles.length === 0) {
        vehiclesTableWrapper.hidden = true;
        vehiclesEmpty.hidden = false;
        return;
    }

    vehiclesTableWrapper.hidden = false;
    vehiclesEmpty.hidden = true;

    for (const vehicle of loadedVehicles) {
        const row = vehicleRowTemplate.content.cloneNode(true);
        const actionsCell = row.querySelector('[data-field="actions"]');
        const editButton = row.querySelector('[data-action="edit-vehicle"]');
        const deleteButton = row.querySelector('[data-action="delete-vehicle"]');

        row.querySelector('[data-field="model"]').textContent = vehicle.model;
        row.querySelector('[data-field="serialCode"]').textContent = vehicle.serialCode;

        const categoryLabel = VEHICLE_TYPES[vehicle.category] || vehicle.category;
        const categoryIcon = VEHICLE_TYPE_ICONS[vehicle.category] || "bi-question-circle";
        renderIconIndicator(row.querySelector('[data-field="category"]'), categoryIcon, categoryLabel);

        const electricCell = row.querySelector('[data-field="electric"]');
        if (vehicle.isElectric) {
            const battery = vehicle.batteryLevel ?? 0;
            const batteryIcon = battery >= 70
                ? "bi-battery-full text-success"
                : (battery >= 30 ? "bi-battery-half text-warning" : "bi-battery text-danger");
            renderIconIndicator(electricCell, batteryIcon, `Veículo elétrico, bateria em ${battery}%`, `${battery}%`);
        } else {
            renderIconIndicator(electricCell, "bi-dash-lg text-muted", "Não elétrico");
        }

        const statusLabel = VEHICLE_STATUS[vehicle.status] || vehicle.status;
        const statusIcon = VEHICLE_STATUS_ICONS[vehicle.status] || "bi-question-circle text-muted";
        renderIconIndicator(row.querySelector('[data-field="status"]'), statusIcon, statusLabel);

        row.querySelector('[data-field="currentSpace"]').textContent = vehicle.currentSpaceCode
            || (vehicle.currentUserId && vehicle.currentUserId === currentUserId ? "Em uso por você" : "—");

        actionsCell.hidden = !isStaff;
        if (isStaff) {
            const label = `${vehicle.model} (${vehicle.serialCode})`;
            editButton.dataset.id = vehicle.id;
            deleteButton.dataset.id = vehicle.id;
            deleteButton.dataset.label = label;
            setIconButton(editButton, "bi-pencil", `Editar veículo ${label}`);
            setIconButton(deleteButton, "bi-trash", `Excluir veículo ${label}`);
        }

        vehiclesTbody.appendChild(row);
    }
}

async function loadVehicles() {
    const params = {
        ...vehiclesPaginator.getParams(),
        ...getVehicleFilterParams()
    };

    vehiclesEmpty.hidden = true;
    setLoading(vehiclesTableWrapper, true, "Buscando veículos...");
    setLoading(reloadVehiclesButton, true, "Atualizando veículos...", false);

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
    } finally {
        setLoading(vehiclesTableWrapper, false);
        setLoading(reloadVehiclesButton, false, "", false);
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

async function saveVehicle(event) {
    event.preventDefault();
    clearFormErrors(vehicleForm);

    const form = new FormData(vehicleForm);
    const editId = String(vehicleEditIdInput?.value || "").trim();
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

    let saved = false;
    setLoading(vehicleSubmitButton, true, editId ? "Atualizando veículo..." : "Salvando veículo...");

    try {
        if (editId) {
            await api.put(`/api/v1/vehicles/${editId}`, payload);
            showMessage("Veículo atualizado com sucesso.");
        } else {
            await api.post("/api/v1/vehicles", payload);
            showMessage("Veículo salvo com sucesso.");
        }

        saved = true;
    } catch (error) {
        showMessage(getErrorMessage(error), "danger");
    } finally {
        setLoading(vehicleSubmitButton, false);
    }

    if (saved) {
        resetVehicleFormMode();
        await loadVehicles();
    }
}

async function deleteVehicle(id, label, triggerButton) {
    if (!id) {
        return;
    }

    const displayLabel = label || "selecionado";

    if (!confirm(`Excluir veículo "${displayLabel}"?`)) {
        return;
    }

    setLoading(triggerButton, true, "Excluindo veículo...");

    try {
        await api.delete(`/api/v1/vehicles/${id}`);
        vehiclesPaginator.adjustAfterDelete(loadedVehicles.length);
        showMessage("Veículo excluído com sucesso.");
        await loadVehicles();
    } catch (error) {
        showMessage(getErrorMessage(error), "danger");
    } finally {
        setLoading(triggerButton, false);
    }
}

vehicleForm.addEventListener("submit", saveVehicle);
vehicleElectricCheckbox.addEventListener("change", syncBatteryInput);

const debouncedLoadVehicles = debounce(() => {
    vehiclesPaginator.reset();
    loadVehicles();
});

vehiclesSearchForm.addEventListener("submit", event => event.preventDefault());
vehiclesSearchQuery.addEventListener("input", debouncedLoadVehicles);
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
    } else if (button.dataset.action === "export-vehicles-page") {
        downloadCsv("/api/v1/vehicles/export", { ...vehiclesPaginator.getParams(), ...getVehicleFilterParams(), exportAll: false }, "veiculos-pagina.csv", getCsvToggleButton(button));
    } else if (button.dataset.action === "export-vehicles-all") {
        downloadCsv("/api/v1/vehicles/export", { ...getVehicleFilterParams(), exportAll: true }, "veiculos.csv", getCsvToggleButton(button));
    } else if (button.dataset.action === "edit-vehicle") {
        startEditVehicle(button.dataset.id);
    } else if (button.dataset.action === "cancel-edit-vehicle") {
        resetVehicleFormMode();
    } else if (button.dataset.action === "delete-vehicle") {
        deleteVehicle(button.dataset.id, button.dataset.label, button);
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
