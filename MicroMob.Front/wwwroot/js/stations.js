const stationsSection = document.getElementById("stations");
const stationForm = document.getElementById("station-form");
const stationUserSelect = document.getElementById("station-user-id");
const station24hCheckbox = document.getElementById("station-24h");
const stationOpeningInput = document.getElementById("station-opening");
const stationClosingInput = document.getElementById("station-closing");
const stationStateSelect = document.getElementById("station-state");
const stationCitySelect = document.getElementById("station-city");
const stationsSearchForm = document.getElementById("stations-search-form");
const stationsSearchQuery = document.getElementById("stations-search-query");
const stationsFilterStatus = document.getElementById("stations-filter-status");
const stationsTableWrapper = document.getElementById("stations-table-wrapper");
const stationsTbody = document.getElementById("stations-tbody");
const stationsEmpty = document.getElementById("stations-empty");
const stationRowTemplate = document.getElementById("station-row-template");

let loadedStations = [];

function syncScheduleInputs() {
    const is24Hours = station24hCheckbox.checked;
    stationOpeningInput.disabled = is24Hours;
    stationClosingInput.disabled = is24Hours;
    stationOpeningInput.required = !is24Hours;
    stationClosingInput.required = !is24Hours;

    if (is24Hours) {
        stationOpeningInput.value = "";
        stationClosingInput.value = "";
    }
}

function populateUserSelect(users) {
    const previousValue = stationUserSelect.value;
    stationUserSelect.replaceChildren();

    const placeholder = document.createElement("option");
    placeholder.value = "";
    placeholder.textContent = users.length > 0 ? "Selecione" : "Nenhum usuário ativo cadastrado";
    stationUserSelect.appendChild(placeholder);

    for (const user of users) {
        const option = document.createElement("option");
        option.value = user.id;
        option.textContent = user.fullName;
        stationUserSelect.appendChild(option);
    }

    if (previousValue && users.some(user => String(user.id) === previousValue)) {
        stationUserSelect.value = previousValue;
    }
}

function renderStations() {
    const query = normalizeText(stationsSearchQuery?.value);
    const status = stationsFilterStatus?.value || "";

    const filteredStations = loadedStations.filter(station => {
        const matchesStatus = !status || station.status === status;
        const matchesQuery = !query
            || normalizeText(station.name).includes(query)
            || normalizeText(station.operatorName).includes(query);

        return matchesStatus && matchesQuery;
    });

    stationsTbody.replaceChildren();

    if (filteredStations.length === 0) {
        stationsTableWrapper.hidden = true;
        stationsEmpty.hidden = false;
        return;
    }

    stationsTableWrapper.hidden = false;
    stationsEmpty.hidden = true;

    for (const station of filteredStations) {
        const row = stationRowTemplate.content.cloneNode(true);
        row.querySelector('[data-field="name"]').textContent = station.name;
        row.querySelector('[data-field="operator"]').textContent = station.operatorName;
        row.querySelector('[data-field="status"]').textContent = STATION_STATUS[station.status] || station.status;
        row.querySelector('[data-field="capacity"]').textContent = `${station.availableSpacesCount} / ${station.registeredSpacesCount} / ${station.totalCapacity}`;
        row.querySelector('[data-field="schedule"]').textContent = station.is24Hours
            ? "24 horas"
            : `${station.openingTime} - ${station.closingTime}`;

        const deleteButton = row.querySelector('[data-action="delete-station"]');
        deleteButton.dataset.id = station.id;
        deleteButton.dataset.name = station.name;

        stationsTbody.appendChild(row);
    }
}

async function loadStations() {
    try {
        const [stationsResponse, allUsersResponse, activeUsersResponse] = await Promise.all([
            api.get("/api/v1/stations"),
            api.get("/api/v1/users"),
            api.get("/api/v1/users", { params: { status: "Active" } })
        ]);

        const stations = Array.isArray(stationsResponse.data) ? stationsResponse.data : [];
        const allUsers = Array.isArray(allUsersResponse.data) ? allUsersResponse.data : [];
        const activeUsers = Array.isArray(activeUsersResponse.data) ? activeUsersResponse.data : [];
        const usersMap = new Map(allUsers.map(user => [user.id, user.fullName]));

        populateUserSelect(activeUsers);

        loadedStations = stations.map(station => ({
            ...station,
            operatorName: usersMap.get(station.userId) || "Desconhecido"
        }));

        renderStations();
    } catch (error) {
        loadedStations = [];
        renderStations();
        showMessage(getErrorMessage(error), "danger");
    }
}

async function createStation(event) {
    event.preventDefault();
    const form = new FormData(stationForm);
    const is24Hours = station24hCheckbox.checked;

    const payload = {
        userId: Number(form.get("userId")),
        name: String(form.get("name") || "").trim(),
        totalCapacity: Number(form.get("totalCapacity")),
        is24Hours,
        openingTime: is24Hours ? null : toApiTime(form.get("openingTime")),
        closingTime: is24Hours ? null : toApiTime(form.get("closingTime")),
        status: form.get("status"),
        referencePoint: String(form.get("referencePoint") || "").trim() || null,
        address: {
            street: String(form.get("street") || "").trim(),
            number: String(form.get("number") || "").trim(),
            neighborhood: String(form.get("neighborhood") || "").trim(),
            city: String(form.get("city") || "").trim(),
            state: String(form.get("state") || "").trim().toUpperCase(),
            zipCode: String(form.get("zipCode") || "").replace(/\D/g, ""),
            complement: String(form.get("complement") || "").trim() || null
        }
    };

    const requiredFields = [
        payload.userId, payload.name, payload.totalCapacity, payload.status,
        payload.address.street, payload.address.number, payload.address.neighborhood,
        payload.address.city, payload.address.state, payload.address.zipCode
    ];

    if (requiredFields.some(field => !field)) {
        showMessage("Por favor, preencha todos os campos obrigatórios.", "danger");
        return;
    }

    if (payload.name.length < 5) {
        showMessage("O nome da estação deve conter ao menos 5 caracteres.", "danger");
        return;
    }

    if (payload.address.zipCode.length !== 8 || /^(\d)\1{7}$/.test(payload.address.zipCode)) {
        showMessage("Por favor, informe um CEP válido.", "danger");
        return;
    }

    if (payload.totalCapacity < 1) {
        showMessage("A estação deve ter capacidade para ao menos uma vaga.", "danger");
        return;
    }

    if (!is24Hours && (!payload.openingTime || !payload.closingTime)) {
        showMessage("Informe os horários de abertura e fechamento.", "danger");
        return;
    }

    try {
        await api.post("/api/v1/stations", payload);
        stationForm.reset();
        syncScheduleInputs();
        resetCitySelect(stationCitySelect);
        showMessage(`Estação "${payload.name}" cadastrada com sucesso.`);
        await loadStations();
    } catch (error) {
        showMessage(getErrorMessage(error), "danger");
    }
}

async function deleteStation(id, name) {
    if (!id) {
        return;
    }

    const displayName = name || "selecionada";

    if (!confirm(`Excluir estação "${displayName}"?`)) {
        return;
    }

    try {
        await api.delete(`/api/v1/stations/${id}`);
        showMessage(`Estação "${displayName}" excluída com sucesso.`);
        await loadStations();
    } catch (error) {
        showMessage(getErrorMessage(error), "danger");
    }
}

stationForm.addEventListener("submit", createStation);
station24hCheckbox.addEventListener("change", syncScheduleInputs);

stationsSearchForm.addEventListener("submit", event => event.preventDefault());
stationsSearchQuery.addEventListener("input", renderStations);
stationsFilterStatus.addEventListener("change", renderStations);

stationsSection.addEventListener("click", (event) => {
    const button = event.target.closest("[data-action]");
    if (!button) {
        return;
    }

    if (button.dataset.action === "reload-stations") {
        loadStations();
    } else if (button.dataset.action === "delete-station") {
        deleteStation(button.dataset.id, button.dataset.name);
    } else if (button.dataset.action === "clear-station-search") {
        stationsSearchForm.reset();
        renderStations();
    }
});

if (isAuthenticated()) {
    syncScheduleInputs();
    initLocationSelects(stationStateSelect, stationCitySelect);
    loadStations();
}
