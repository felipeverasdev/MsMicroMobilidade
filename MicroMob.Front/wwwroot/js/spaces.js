const spacesSection = document.getElementById("spaces");
const spaceForm = document.getElementById("space-form");
const spaceStationSelect = document.getElementById("space-station-id");
const spaceTypeSelect = document.getElementById("space-type");
const spaceVehicleTypeGroup = document.getElementById("space-vehicle-type-group");
const spaceVehicleTypeSelect = document.getElementById("space-vehicle-type");
const spacesSearchForm = document.getElementById("spaces-search-form");
const spacesSearchQuery = document.getElementById("spaces-search-query");
const spacesFilterStation = document.getElementById("spaces-filter-station");
const spacesFilterType = document.getElementById("spaces-filter-type");
const spacesFilterStatus = document.getElementById("spaces-filter-status");
const spacesTableWrapper = document.getElementById("spaces-table-wrapper");
const spacesTbody = document.getElementById("spaces-tbody");
const spacesEmpty = document.getElementById("spaces-empty");
const spaceRowTemplate = document.getElementById("space-row-template");

let loadedSpaces = [];
let unparkedVehicles = [];

const spacesPaginator = createPaginator({
    wrapper: document.getElementById("spaces-pagination-wrapper"),
    list: document.getElementById("spaces-pagination"),
    infoElements: document.querySelectorAll(".spaces-pagination-info"),
    pageSizeSelect: document.getElementById("spaces-page-size"),
    onChange: () => loadSpaces()
});

function syncAllowedVehicleSelect() {
    const isShared = spaceTypeSelect.value === "Shared";
    spaceVehicleTypeGroup.hidden = isShared;

    if (isShared) {
        spaceVehicleTypeSelect.value = "";
    }
}

function populateStationSelect(select, stations, emptyText) {
    const previousValue = select.value;
    select.replaceChildren();

    const placeholder = document.createElement("option");
    placeholder.value = "";
    placeholder.textContent = emptyText;
    select.appendChild(placeholder);

    for (const station of stations) {
        const option = document.createElement("option");
        option.value = station.id;
        option.textContent = station.name;
        select.appendChild(option);
    }

    if (previousValue && stations.some(station => String(station.id) === previousValue)) {
        select.value = previousValue;
    }
}

function populateVehicleSelect(select) {
    select.replaceChildren();

    if (unparkedVehicles.length === 0) {
        const emptyOption = document.createElement("option");
        emptyOption.value = "";
        emptyOption.textContent = "Sem veículos livres";
        select.appendChild(emptyOption);
        select.disabled = true;
        return;
    }

    select.disabled = false;

    const placeholder = document.createElement("option");
    placeholder.value = "";
    placeholder.textContent = "Selecione um veículo";
    select.appendChild(placeholder);

    for (const vehicle of unparkedVehicles) {
        const option = document.createElement("option");
        option.value = vehicle.id;
        const electricLabel = vehicle.isElectric ? " - Elétrico" : "";
        option.textContent = `${vehicle.model} (${vehicle.serialCode})${electricLabel}`;
        select.appendChild(option);
    }
}

function renderSpaces() {
    const query = normalizeText(spacesSearchQuery?.value);
    const spaceTypeFilter = spacesFilterType?.value || "";
    const occupiedFilter = spacesFilterStatus?.value || "";

    const filteredSpaces = loadedSpaces.filter(space => {
        const matchesQuery = !query
            || normalizeText(space.code).includes(query)
            || normalizeText(space.stationName).includes(query);
        const matchesType = !spaceTypeFilter || space.spaceType === spaceTypeFilter;
        const matchesOccupied = !occupiedFilter || String(space.isOccupied) === occupiedFilter;

        return matchesQuery && matchesType && matchesOccupied;
    });

    spacesTbody.replaceChildren();

    if (filteredSpaces.length === 0) {
        spacesTableWrapper.hidden = true;
        spacesEmpty.hidden = false;
        return;
    }

    spacesTableWrapper.hidden = false;
    spacesEmpty.hidden = true;

    for (const space of filteredSpaces) {
        const row = spaceRowTemplate.content.cloneNode(true);
        row.querySelector('[data-field="stationName"]').textContent = space.stationName;
        row.querySelector('[data-field="code"]').textContent = space.code;
        row.querySelector('[data-field="spaceType"]').textContent = SPACE_TYPES[space.spaceType] || space.spaceType;
        row.querySelector('[data-field="allowedVehicleType"]').textContent = space.spaceType === "Shared"
            ? "Todos"
            : (VEHICLE_TYPES[space.allowedVehicleType] || space.allowedVehicleType);
        row.querySelector('[data-field="hasChargingPoint"]').textContent = space.hasChargingPoint ? "Sim" : "Não";
        row.querySelector('[data-field="status"]').textContent = space.isOccupied && space.parkedVehicle
            ? `Ocupada (${space.parkedVehicle.model} - ${space.parkedVehicle.serialCode})`
            : (space.isOccupied ? "Ocupada" : "Livre");

        const vehicleSelect = row.querySelector("[data-vehicle-select]");
        const occupyButton = row.querySelector('[data-action="occupy-space"]');
        const releaseButton = row.querySelector('[data-action="release-space"]');
        const deleteButton = row.querySelector('[data-action="delete-space"]');

        populateVehicleSelect(vehicleSelect);

        occupyButton.dataset.id = space.id;
        occupyButton.dataset.code = space.code;
        releaseButton.dataset.id = space.id;
        releaseButton.dataset.code = space.code;
        deleteButton.dataset.id = space.id;
        deleteButton.dataset.code = space.code;

        vehicleSelect.hidden = space.isOccupied;
        occupyButton.hidden = space.isOccupied;
        releaseButton.hidden = !space.isOccupied;

        spacesTbody.appendChild(row);
    }
}

async function loadSpaces() {
    const params = {
        ...spacesPaginator.getParams()
    };

    if (spacesFilterStation?.value) {
        params.stationId = spacesFilterStation.value;
    }

    try {
        const [spacesResponse, stations, vehicles] = await Promise.all([
            api.get("/api/v1/spaces", { params }),
            fetchAllItems("/api/v1/stations"),
            fetchAllItems("/api/v1/vehicles")
        ]);

        const pageData = spacesResponse.data;
        const spaces = Array.isArray(pageData?.items) ? pageData.items : [];
        const activeStations = stations.filter(station => station.status === "Active");
        const stationsMap = new Map(stations.map(station => [station.id, station.name]));

        unparkedVehicles = vehicles.filter(vehicle => !vehicle.currentSpaceId);

        populateStationSelect(
            spaceStationSelect,
            activeStations,
            activeStations.length > 0 ? "Selecione" : "Nenhuma estação ativa cadastrada"
        );
        populateStationSelect(spacesFilterStation, stations, "Todas");

        loadedSpaces = spaces.map(space => ({
            ...space,
            stationName: stationsMap.get(space.stationId) || "Desconhecida"
        }));

        spacesPaginator.update(pageData);
        renderSpaces();
    } catch (error) {
        loadedSpaces = [];
        unparkedVehicles = [];
        spacesPaginator.clear();
        renderSpaces();
        showMessage(getErrorMessage(error), "danger");
    }
}

function validateSpacePayload(payload) {
    const errors = {};
    const addError = (field, message) => {
        errors[field] = message;
    };

    if (!payload.stationId) {
        addError("stationId", "Selecione uma estação.");
    }

    if (!payload.code) {
        addError("code", "O código identificador é obrigatório.");
    } else if (payload.code.length < 3) {
        addError("code", "O código identificador deve conter ao menos 3 caracteres.");
    }

    if (!Object.hasOwn(SPACE_TYPES, payload.spaceType)) {
        addError("spaceType", "Selecione um tipo de vaga válido.");
    }

    if (payload.spaceType === "Normal" && !Object.hasOwn(VEHICLE_TYPES, payload.allowedVehicleType || "")) {
        addError("allowedVehicleType", "Selecione o veículo permitido.");
    }

    for (const [field, message] of Object.entries(errors)) {
        showFieldError(field, message, spaceForm);
    }

    return Object.keys(errors).length === 0;
}

async function createSpace(event) {
    event.preventDefault();
    clearFormErrors(spaceForm);

    const form = new FormData(spaceForm);
    const spaceType = String(form.get("spaceType") || "");
    const allowedVehicleType = spaceType === "Shared" ? null : String(form.get("allowedVehicleType") || "");

    const payload = {
        stationId: Number(form.get("stationId")),
        code: String(form.get("code") || "").trim(),
        spaceType,
        allowedVehicleType,
        hasChargingPoint: spaceForm.elements.hasChargingPoint.checked
    };

    if (!validateSpacePayload(payload)) {
        showMessage("Corrija os campos destacados antes de salvar.", "danger");
        return;
    }

    try {
        await api.post("/api/v1/spaces", payload);
        spaceForm.reset();
        syncAllowedVehicleSelect();
        showMessage("Vaga salva com sucesso.");
        await loadSpaces();
    } catch (error) {
        showMessage(getErrorMessage(error), "danger");
    }
}

async function occupySpace(id, code, row) {
    if (!id || !Number.isInteger(Number(id)) || !row) {
        showMessage("Vaga selecionada inválida.", "danger");
        return;
    }

    const vehicleId = Number(row.querySelector("[data-vehicle-select]").value);

    if (!vehicleId) {
        showMessage("Por favor, selecione um veículo.", "danger");
        return;
    }

    try {
        await api.patch(`/api/v1/spaces/${id}/occupy`, { vehicleId });
        showMessage("Vaga ocupada com sucesso.");
        await loadSpaces();
    } catch (error) {
        showMessage(getErrorMessage(error), "danger");
    }
}

async function releaseSpace(id, code) {
    if (!id || !Number.isInteger(Number(id))) {
        showMessage("Vaga selecionada inválida.", "danger");
        return;
    }

    const label = code || "selecionada";

    if (!confirm(`Liberar vaga "${label}"?`)) {
        return;
    }

    try {
        await api.patch(`/api/v1/spaces/${id}/release`);
        showMessage("Vaga liberada com sucesso.");
        await loadSpaces();
    } catch (error) {
        showMessage(getErrorMessage(error), "danger");
    }
}

async function deleteSpace(id, code) {
    if (!id || !Number.isInteger(Number(id))) {
        showMessage("Vaga selecionada inválida.", "danger");
        return;
    }

    const label = code || "selecionada";

    if (!confirm(`Excluir vaga "${label}"?`)) {
        return;
    }

    try {
        await api.delete(`/api/v1/spaces/${id}`);
        spacesPaginator.adjustAfterDelete(loadedSpaces.length);
        showMessage("Vaga excluída com sucesso.");
        await loadSpaces();
    } catch (error) {
        showMessage(getErrorMessage(error), "danger");
    }
}

spaceForm.addEventListener("submit", createSpace);
spaceTypeSelect.addEventListener("change", syncAllowedVehicleSelect);

spacesSearchForm.addEventListener("submit", event => event.preventDefault());
spacesSearchQuery.addEventListener("input", renderSpaces);
spacesFilterStation.addEventListener("change", () => {
    spacesPaginator.reset();
    loadSpaces();
});
spacesFilterType.addEventListener("change", renderSpaces);
spacesFilterStatus.addEventListener("change", renderSpaces);

spacesSection.addEventListener("click", (event) => {
    const button = event.target.closest("[data-action]");
    if (!button) {
        return;
    }

    const { action, id, code } = button.dataset;

    if (action === "reload-spaces") {
        loadSpaces();
    } else if (action === "occupy-space") {
        occupySpace(id, code, button.closest("tr"));
    } else if (action === "release-space") {
        releaseSpace(id, code);
    } else if (action === "delete-space") {
        deleteSpace(id, code);
    } else if (action === "clear-space-search") {
        spacesSearchForm.reset();
        spacesPaginator.reset();
        loadSpaces();
    }
});

if (isAuthenticated()) {
    syncAllowedVehicleSelect();
    loadSpaces();
}
