const stationsSection = document.getElementById("stations");
const stationForm = document.getElementById("station-form");
const stationUserSelect = document.getElementById("station-user-id");
const station24hCheckbox = document.getElementById("station-24h");
const stationOpeningGroup = document.getElementById("station-opening-group");
const stationClosingGroup = document.getElementById("station-closing-group");
const stationOpeningInput = document.getElementById("station-opening");
const stationClosingInput = document.getElementById("station-closing");
const stationStateSelect = document.getElementById("station-state");
const stationCitySelect = document.getElementById("station-city");
const stationsSearchForm = document.getElementById("stations-search-form");
const stationsSearchQuery = document.getElementById("stations-search-query");
const stationsFilterStatus = document.getElementById("stations-filter-status");
const stationsFilterOccupancy = document.getElementById("stations-filter-occupancy");
const stationsTableWrapper = document.getElementById("stations-table-wrapper");
const stationsTbody = document.getElementById("stations-tbody");
const stationsEmpty = document.getElementById("stations-empty");
const stationRowTemplate = document.getElementById("station-row-template");
const reloadStationsButton = document.getElementById("btn-atualizar");
const saveStationButton = document.getElementById("btn-salvar");

let loadedStations = [];

const stationsPaginator = createPaginator({
    wrapper: document.getElementById("stations-pagination-wrapper"),
    list: document.getElementById("stations-pagination"),
    infoElements: document.querySelectorAll(".stations-pagination-info"),
    pageSizeSelect: document.getElementById("stations-page-size"),
    onChange: () => loadStations()
});

function syncScheduleInputs() {
    const is24Hours = station24hCheckbox.checked;
    stationOpeningGroup.hidden = is24Hours;
    stationClosingGroup.hidden = is24Hours;

    if (is24Hours) {
        stationOpeningInput.value = "";
        stationClosingInput.value = "";
    }
}

function populateUserSelect(users) {
    if (!stationUserSelect) {
        return;
    }

    const previousValue = stationUserSelect.value;
    stationUserSelect.replaceChildren();

    const placeholder = document.createElement("option");
    placeholder.value = "";
    placeholder.textContent = users.length > 0 ? "Selecione" : "Nenhum operador ativo cadastrado";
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

function getStationFilterParams() {
    const params = {};
    const search = String(stationsSearchQuery?.value || "").trim();
    if (search) params.search = search;
    if (stationsFilterStatus?.value) params.status = stationsFilterStatus.value;

    const occupancy = stationsFilterOccupancy?.value;
    if (occupancy === "available") params.hasAvailableSpaces = true;
    else if (occupancy === "occupied") params.hasOccupiedSpaces = true;
    else if (occupancy === "full") params.hasAvailableSpaces = false;

    return params;
}

function renderStations() {
    const auth = getAuth();
    const isAdmin = auth?.role === "Admin";
    const isOperator = auth?.role === "Operator";
    const isStaff = isAdmin || isOperator;
    const currentUserId = getCurrentUserId();

    stationsTbody.replaceChildren();

    if (loadedStations.length === 0) {
        stationsTableWrapper.hidden = true;
        stationsEmpty.hidden = false;
        return;
    }

    stationsTableWrapper.hidden = false;
    stationsEmpty.hidden = true;

    for (const station of loadedStations) {
        const row = stationRowTemplate.content.cloneNode(true);
        const operatorCell = row.querySelector('[data-field="operator"]');
        const actionsCell = row.querySelector('[data-field="actions"]');
        const deleteButton = row.querySelector('[data-action="delete-station"]');
        const canManage = isAdmin || (isOperator && station.userId === currentUserId);

        row.querySelector('[data-field="name"]').textContent = station.name;
        operatorCell.textContent = station.operatorName || "Desconhecido";
        operatorCell.hidden = !isStaff;

        const statusLabel = STATION_STATUS[station.status] || station.status;
        const statusIcon = STATION_STATUS_ICONS[station.status] || "bi-question-circle text-muted";
        renderIconIndicator(row.querySelector('[data-field="status"]'), statusIcon, statusLabel);

        row.querySelector('[data-field="capacity"]').textContent = `${station.availableSpacesCount} / ${station.registeredSpacesCount} / ${station.totalCapacity}`;

        const scheduleCell = row.querySelector('[data-field="schedule"]');
        if (station.is24Hours) {
            renderIconIndicator(scheduleCell, "bi-clock-history text-primary", "Aberta 24 horas", "24h");
        } else {
            const scheduleText = `${station.openingTime} - ${station.closingTime}`;
            renderIconIndicator(scheduleCell, "bi-clock text-secondary", `Horário: ${scheduleText}`, scheduleText);
        }

        actionsCell.hidden = !isStaff;
        if (canManage) {
            deleteButton.dataset.id = station.id;
            deleteButton.dataset.name = station.name;
            setIconButton(deleteButton, "bi-trash", `Excluir estação ${station.name}`);
        } else {
            deleteButton.remove();
            actionsCell.textContent = "—";
        }

        stationsTbody.appendChild(row);
    }
}

async function loadStations() {
    const auth = getAuth();
    const isAdmin = auth?.role === "Admin";

    stationsEmpty.hidden = true;
    setLoading(stationsTableWrapper, true, "Buscando estações...");
    setLoading(reloadStationsButton, true, "Atualizando estações...", false);

    try {
        const requests = [
            api.get("/api/v1/stations", { params: { ...stationsPaginator.getParams(), ...getStationFilterParams() } })
        ];

        if (isAdmin) {
            requests.push(fetchAllItems("/api/v1/users", { role: "Operator", status: "Active" }));
        }

        const [stationsResponse, activeOperators] = await Promise.all(requests);

        const pageData = stationsResponse.data;
        const stations = Array.isArray(pageData?.items) ? pageData.items : [];

        if (isAdmin && Array.isArray(activeOperators)) {
            populateUserSelect(activeOperators);
        }

        loadedStations = stations.map(station => ({
            ...station,
            operatorName: station.operatorName || ""
        }));

        stationsPaginator.update(pageData);
        renderStations();
    } catch (error) {
        loadedStations = [];
        stationsPaginator.clear();
        renderStations();
        showMessage(getErrorMessage(error), "danger");
    } finally {
        setLoading(stationsTableWrapper, false);
        setLoading(reloadStationsButton, false, "", false);
    }
}

function validateStationPayload(payload) {
    const errors = {};
    const addError = (field, message) => {
        errors[field] = message;
    };

    if (!payload.userId) {
        addError("userId", "Selecione o(a) operador(a) responsável.");
    }

    if (!payload.name) {
        addError("name", "O nome da estação é obrigatório.");
    } else if (payload.name.length < 5) {
        addError("name", "O nome da estação deve conter ao menos 5 caracteres.");
    }

    if (!payload.totalCapacity || payload.totalCapacity < 1) {
        addError("totalCapacity", "Informe uma capacidade total de ao menos 1 vaga.");
    }

    if (!payload.is24Hours) {
        if (!payload.openingTime) {
            addError("openingTime", "Informe o horário de abertura.");
        }

        if (!payload.closingTime) {
            addError("closingTime", "Informe o horário de fechamento.");
        }

        if (payload.openingTime && payload.closingTime && payload.openingTime === payload.closingTime) {
            addError("closingTime", "Os horários de abertura e fechamento não podem ser iguais.");
        }
    }

    const addressLabels = {
        street: "logradouro",
        number: "número",
        neighborhood: "bairro",
        city: "cidade",
        state: "estado",
        zipCode: "CEP"
    };

    for (const [field, value] of Object.entries(payload.address)) {
        if (field !== "complement" && !value) {
            addError(field, `O campo ${addressLabels[field]} é obrigatório.`);
        }
    }

    if (payload.address.state && !/^[A-Z]{2}$/.test(payload.address.state)) {
        addError("state", "Selecione um estado válido.");
    }

    if (payload.address.zipCode && (!/^\d{8}$/.test(payload.address.zipCode) || /^(\d)\1{7}$/.test(payload.address.zipCode))) {
        addError("zipCode", "Por favor, informe um CEP válido.");
    }

    for (const [field, message] of Object.entries(errors)) {
        showFieldError(field, message, stationForm);
    }

    return Object.keys(errors).length === 0;
}

async function createStation(event) {
    event.preventDefault();
    clearFormErrors(stationForm);

    const form = new FormData(stationForm);
    const is24Hours = station24hCheckbox.checked;
    const isAdmin = getAuth()?.role === "Admin";
    const ownerUserId = isAdmin ? Number(form.get("userId")) : getCurrentUserId();

    const payload = {
        userId: ownerUserId,
        name: String(form.get("name") || "").trim(),
        totalCapacity: Number(form.get("totalCapacity")),
        is24Hours,
        openingTime: is24Hours ? null : toApiTime(form.get("openingTime")),
        closingTime: is24Hours ? null : toApiTime(form.get("closingTime")),
        status: "Active",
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

    if (!validateStationPayload(payload)) {
        showMessage("Corrija os campos destacados antes de salvar.", "danger");
        return;
    }

    setLoading(saveStationButton, true, "Salvando estação...");

    try {
        await api.post("/api/v1/stations", payload);
        stationForm.reset();
        syncScheduleInputs();
        resetCitySelect(stationCitySelect);
        showMessage("Estação salva com sucesso.");
        await loadStations();
    } catch (error) {
        showMessage(getErrorMessage(error), "danger");
    } finally {
        setLoading(saveStationButton, false);
    }
}

async function deleteStation(id, name, triggerButton) {
    if (!id) {
        return;
    }

    const displayName = name || "selecionada";

    if (!confirm(`Excluir estação "${displayName}"?`)) {
        return;
    }

    setLoading(triggerButton, true, "Excluindo estação...");

    try {
        await api.delete(`/api/v1/stations/${id}`);
        stationsPaginator.adjustAfterDelete(loadedStations.length);
        showMessage("Estação excluída com sucesso.");
        await loadStations();
    } catch (error) {
        showMessage(getErrorMessage(error), "danger");
    } finally {
        setLoading(triggerButton, false);
    }
}

stationForm.addEventListener("submit", createStation);
station24hCheckbox.addEventListener("change", syncScheduleInputs);

const debouncedLoadStations = debounce(() => {
    stationsPaginator.reset();
    loadStations();
});

stationsSearchForm.addEventListener("submit", event => event.preventDefault());
stationsSearchQuery.addEventListener("input", debouncedLoadStations);
stationsFilterStatus.addEventListener("change", () => {
    stationsPaginator.reset();
    loadStations();
});
stationsFilterOccupancy.addEventListener("change", () => {
    stationsPaginator.reset();
    loadStations();
});

stationsSection.addEventListener("click", (event) => {
    const button = event.target.closest("[data-action]");
    if (!button) {
        return;
    }

    if (button.dataset.action === "reload-stations") {
        loadStations();
    } else if (button.dataset.action === "export-stations-page") {
        downloadCsv("/api/v1/stations/export", { ...stationsPaginator.getParams(), ...getStationFilterParams(), exportAll: false }, "estacoes-pagina.csv", getCsvToggleButton(button));
    } else if (button.dataset.action === "export-stations-all") {
        downloadCsv("/api/v1/stations/export", { ...getStationFilterParams(), exportAll: true }, "estacoes.csv", getCsvToggleButton(button));
    } else if (button.dataset.action === "delete-station") {
        deleteStation(button.dataset.id, button.dataset.name, button);
    } else if (button.dataset.action === "clear-station-search") {
        stationsSearchForm.reset();
        stationsPaginator.reset();
        loadStations();
    }
});

if (isAuthenticated()) {
    syncScheduleInputs();
    initLocationSelects(stationStateSelect, stationCitySelect);
    loadStations();
}
