const spacesSection = document.getElementById("spaces");
const spaceForm = document.getElementById("space-form");
const spaceStationSelect = document.getElementById("space-station-id");
const spacesSearchForm = document.getElementById("spaces-search-form");
const spacesSearchQuery = document.getElementById("spaces-search-query");
const spacesFilterStation = document.getElementById("spaces-filter-station");
const spacesFilterStatus = document.getElementById("spaces-filter-status");
const spacesFilterVehicle = document.getElementById("spaces-filter-vehicle");
const spacesTableWrapper = document.getElementById("spaces-table-wrapper");
const spacesTbody = document.getElementById("spaces-tbody");
const spacesEmpty = document.getElementById("spaces-empty");
const spaceRowTemplate = document.getElementById("space-row-template");

let loadedSpaces = [];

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

function renderSpaces() {
    const query = normalizeText(spacesSearchQuery?.value);
    const occupiedFilter = spacesFilterStatus?.value || "";
    const vehicleFilter = spacesFilterVehicle?.value || "";

    const filteredSpaces = loadedSpaces.filter(space => {
        const matchesQuery = !query
            || normalizeText(space.code).includes(query)
            || normalizeText(space.stationName).includes(query);
        const matchesOccupied = !occupiedFilter || String(space.isOccupied) === occupiedFilter;
        const matchesVehicle = !vehicleFilter || space.allowedVehicleType === vehicleFilter;

        return matchesQuery && matchesOccupied && matchesVehicle;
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
        row.querySelector('[data-field="allowedVehicleType"]').textContent = VEHICLE_TYPES[space.allowedVehicleType] || space.allowedVehicleType;
        row.querySelector('[data-field="hasChargingPoint"]').textContent = space.hasChargingPoint ? "Sim" : "Não";
        row.querySelector('[data-field="status"]').textContent = space.isOccupied
            ? `Ocupada (${VEHICLE_TYPES[space.currentVehicleType] || space.currentVehicleType})`
            : "Livre";

        const vehicleSelect = row.querySelector("[data-vehicle-select]");
        const occupyButton = row.querySelector('[data-action="occupy-space"]');
        const releaseButton = row.querySelector('[data-action="release-space"]');
        const deleteButton = row.querySelector('[data-action="delete-space"]');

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
    const params = {};
    if (spacesFilterStation?.value) {
        params.stationId = spacesFilterStation.value;
    }

    try {
        const [spacesResponse, stationsResponse] = await Promise.all([
            api.get("/api/v1/spaces", { params }),
            api.get("/api/v1/stations")
        ]);

        const spaces = Array.isArray(spacesResponse.data) ? spacesResponse.data : [];
        const stations = Array.isArray(stationsResponse.data) ? stationsResponse.data : [];
        const activeStations = stations.filter(station => station.status === "Active");
        const stationsMap = new Map(stations.map(station => [station.id, station.name]));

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

        renderSpaces();
    } catch (error) {
        loadedSpaces = [];
        renderSpaces();
        showMessage(getErrorMessage(error), "danger");
    }
}

async function createSpace(event) {
    event.preventDefault();
    const form = new FormData(spaceForm);

    const payload = {
        stationId: Number(form.get("stationId")),
        code: String(form.get("code") || "").trim(),
        allowedVehicleType: form.get("allowedVehicleType"),
        hasChargingPoint: spaceForm.elements.hasChargingPoint.checked
    };

    const requiredFields = [
        payload.stationId, payload.code, payload.allowedVehicleType
    ];

    if (requiredFields.some(field => !field)) {
        showMessage("Por favor, preencha todos os campos obrigatórios.", "danger");
        return;
    }

    if (payload.code.length < 3) {
        showMessage("O código da vaga deve conter ao menos 3 caracteres.", "danger");
        return;
    }

    try {
        await api.post("/api/v1/spaces", payload);
        spaceForm.reset();
        showMessage(`Vaga "${payload.code.toUpperCase()}" cadastrada com sucesso.`);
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

    const vehicleType = row.querySelector("[data-vehicle-select]").value;

    if (!vehicleType) {
        showMessage("Por favor, selecione o tipo de veículo.", "danger");
        return;
    }

    const label = code || "selecionada";

    try {
        await api.patch(`/api/v1/spaces/${id}/occupy`, { vehicleType });
        showMessage(`Vaga "${label}" ocupada com sucesso.`);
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
        showMessage(`Vaga "${label}" liberada com sucesso.`);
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
        showMessage(`Vaga "${label}" excluída com sucesso.`);
        await loadSpaces();
    } catch (error) {
        showMessage(getErrorMessage(error), "danger");
    }
}

spaceForm.addEventListener("submit", createSpace);

spacesSearchForm.addEventListener("submit", event => event.preventDefault());
spacesSearchQuery.addEventListener("input", renderSpaces);
spacesFilterStation.addEventListener("change", loadSpaces);
spacesFilterStatus.addEventListener("change", renderSpaces);
spacesFilterVehicle.addEventListener("change", renderSpaces);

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
        loadSpaces();
    }
});

loadSpaces();
