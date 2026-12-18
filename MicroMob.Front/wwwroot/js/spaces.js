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
const customerActiveVehicleBanner = document.getElementById("customer-active-vehicle-banner");
const reloadSpacesButton = document.getElementById("btn-atualizar");
const saveSpaceButton = document.getElementById("btn-salvar");

let loadedSpaces = [];
let unparkedVehicles = [];
let myActiveVehicle = null;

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

function updateCustomerVehicleBanner() {
    if (!customerActiveVehicleBanner) {
        return;
    }

    const isCustomer = getAuth()?.role === "Customer";
    if (!isCustomer || !myActiveVehicle) {
        customerActiveVehicleBanner.hidden = true;
        customerActiveVehicleBanner.textContent = "";
        return;
    }

    customerActiveVehicleBanner.hidden = false;
    customerActiveVehicleBanner.textContent = `Você está com o veículo ${myActiveVehicle.model} (${myActiveVehicle.serialCode}) em uso. Selecione uma vaga livre compatível para devolvê-lo.`;
}

function getSpaceFilterParams() {
    const params = {};
    const search = String(spacesSearchQuery?.value || "").trim();
    if (search) params.search = search;
    if (spacesFilterStation?.value) params.stationId = spacesFilterStation.value;
    if (spacesFilterType?.value) params.spaceType = spacesFilterType.value;
    if (spacesFilterStatus?.value) params.isOccupied = spacesFilterStatus.value;
    return params;
}

function renderSpaces() {
    const auth = getAuth();
    const isAdmin = auth?.role === "Admin";
    const isOperator = auth?.role === "Operator";
    const isCustomer = auth?.role === "Customer";
    const currentUserId = getCurrentUserId();

    updateCustomerVehicleBanner();

    spacesTbody.replaceChildren();

    if (loadedSpaces.length === 0) {
        spacesTableWrapper.hidden = true;
        spacesEmpty.hidden = false;
        return;
    }

    spacesTableWrapper.hidden = false;
    spacesEmpty.hidden = true;

    for (const space of loadedSpaces) {
        const row = spaceRowTemplate.content.cloneNode(true);
        row.querySelector('[data-field="stationName"]').textContent = space.stationName;
        row.querySelector('[data-field="code"]').textContent = space.code;

        const spaceTypeLabel = SPACE_TYPES[space.spaceType] || space.spaceType;
        const spaceTypeIcon = SPACE_TYPE_ICONS[space.spaceType] || "bi-p-square";
        renderIconIndicator(row.querySelector('[data-field="spaceType"]'), spaceTypeIcon, spaceTypeLabel);

        const allowedCell = row.querySelector('[data-field="allowedVehicleType"]');
        if (space.spaceType === "Shared") {
            renderIconIndicator(allowedCell, ["bi-bicycle", "bi-scooter"], "Bicicleta e Patinete");
        } else {
            const allowedLabel = VEHICLE_TYPES[space.allowedVehicleType] || space.allowedVehicleType;
            const allowedIcon = VEHICLE_TYPE_ICONS[space.allowedVehicleType] || "bi-question-circle";
            renderIconIndicator(allowedCell, allowedIcon, allowedLabel);
        }

        const chargingCell = row.querySelector('[data-field="hasChargingPoint"]');
        renderIconIndicator(
            chargingCell,
            space.hasChargingPoint ? "bi-lightning-charge-fill text-warning" : "bi-dash-lg text-muted",
            space.hasChargingPoint ? "Possui ponto de recarga elétrica" : "Sem ponto de recarga elétrica"
        );

        const statusCell = row.querySelector('[data-field="status"]');
        if (space.isOccupied && space.parkedVehicle) {
            const vehicleInfo = `${space.parkedVehicle.model} (${space.parkedVehicle.serialCode})`;
            renderIconIndicator(statusCell, "bi-lock-fill text-danger", `Ocupada por ${vehicleInfo}`, vehicleInfo);
        } else if (space.isOccupied) {
            renderIconIndicator(statusCell, "bi-lock-fill text-danger", "Ocupada");
        } else {
            renderIconIndicator(statusCell, "bi-check-circle-fill text-success", "Livre");
        }

        const vehicleSelect = row.querySelector("[data-vehicle-select]");
        const occupyButton = row.querySelector('[data-action="occupy-space"]');
        const releaseButton = row.querySelector('[data-action="release-space"]');
        const deleteButton = row.querySelector('[data-action="delete-space"]');
        const actionsContainer = deleteButton.parentElement;

        occupyButton.dataset.id = space.id;
        occupyButton.dataset.code = space.code;
        releaseButton.dataset.id = space.id;
        releaseButton.dataset.code = space.code;
        deleteButton.dataset.id = space.id;
        deleteButton.dataset.code = space.code;

        if (isCustomer) {
            vehicleSelect.remove();
            deleteButton.remove();

            const stationActive = space.stationStatus === "Active";
            const canPickup = space.isOccupied && stationActive && !myActiveVehicle && space.parkedVehicle?.status === "Available";
            const canReturn = !space.isOccupied && stationActive && Boolean(myActiveVehicle);

            setIconButton(occupyButton, "bi-box-arrow-in-down", `Devolver veículo na vaga ${space.code}`);
            setIconButton(releaseButton, "bi-box-arrow-up", `Retirar veículo da vaga ${space.code}`);
            occupyButton.hidden = !canReturn;
            releaseButton.hidden = !canPickup;

            if (!canReturn && !canPickup) {
                occupyButton.remove();
                releaseButton.remove();
                actionsContainer.textContent = "—";
            }
        } else {
            const canManage = isAdmin || (isOperator && space.stationUserId === currentUserId);

            if (!canManage) {
                vehicleSelect.remove();
                occupyButton.remove();
                releaseButton.remove();
                deleteButton.remove();
                actionsContainer.textContent = "—";
            } else {
                populateVehicleSelect(vehicleSelect);
                setIconButton(occupyButton, "bi-box-arrow-in-down", `Ocupar vaga ${space.code}`);
                setIconButton(releaseButton, "bi-box-arrow-up", `Liberar vaga ${space.code}`);
                setIconButton(deleteButton, "bi-trash", `Excluir vaga ${space.code}`);
                vehicleSelect.hidden = space.isOccupied;
                occupyButton.hidden = space.isOccupied;
                releaseButton.hidden = !space.isOccupied;
            }
        }

        spacesTbody.appendChild(row);
    }
}

async function loadSpaces() {
    const auth = getAuth();
    const isOperator = auth?.role === "Operator";
    const isCustomer = auth?.role === "Customer";
    const currentUserId = getCurrentUserId();

    const params = {
        ...spacesPaginator.getParams(),
        ...getSpaceFilterParams()
    };

    spacesEmpty.hidden = true;
    setLoading(spacesTableWrapper, true, "Buscando vagas...");
    setLoading(reloadSpacesButton, true, "Atualizando vagas...", false);

    try {
        const [spacesResponse, stations, vehicles] = await Promise.all([
            api.get("/api/v1/spaces", { params }),
            fetchAllItems("/api/v1/stations"),
            fetchAllItems("/api/v1/vehicles")
        ]);

        const pageData = spacesResponse.data;
        const spaces = Array.isArray(pageData?.items) ? pageData.items : [];
        const activeStations = stations.filter(station => station.status === "Active" && (!isOperator || station.userId === currentUserId));
        const stationsMap = new Map(stations.map(station => [station.id, station]));

        myActiveVehicle = isCustomer ? vehicles.find(vehicle => vehicle.currentUserId === currentUserId) || null : null;

        unparkedVehicles = vehicles.filter(vehicle =>
            !vehicle.currentSpaceId && (auth?.role === "Admin" || (!vehicle.currentUserId && vehicle.status !== "InUse"))
        );

        populateStationSelect(spaceStationSelect, activeStations, activeStations.length > 0 ? "Selecione" : "Nenhuma estação ativa disponível");
        populateStationSelect(spacesFilterStation, stations, "Todas");

        loadedSpaces = spaces.map(space => {
            const station = stationsMap.get(space.stationId);
            return {
                ...space,
                stationName: station?.name || "Desconhecida",
                stationUserId: station?.userId || 0,
                stationStatus: station?.status || ""
            };
        });

        spacesPaginator.update(pageData);
        renderSpaces();
    } catch (error) {
        loadedSpaces = [];
        unparkedVehicles = [];
        myActiveVehicle = null;
        spacesPaginator.clear();
        renderSpaces();
        showMessage(getErrorMessage(error), "danger");
    } finally {
        setLoading(spacesTableWrapper, false);
        setLoading(reloadSpacesButton, false, "", false);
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

    setLoading(saveSpaceButton, true, "Salvando vaga...");

    try {
        await api.post("/api/v1/spaces", payload);
        spaceForm.reset();
        syncAllowedVehicleSelect();
        showMessage("Vaga salva com sucesso.");
        await loadSpaces();
    } catch (error) {
        showMessage(getErrorMessage(error), "danger");
    } finally {
        setLoading(saveSpaceButton, false);
    }
}

async function occupySpace(id, code, row, triggerButton) {
    if (!id || !Number.isInteger(Number(id)) || !row) {
        showMessage("Vaga selecionada inválida.", "danger");
        return;
    }

    const isCustomer = getAuth()?.role === "Customer";
    const vehicleId = isCustomer ? myActiveVehicle?.id : Number(row.querySelector("[data-vehicle-select]")?.value);

    if (!vehicleId) {
        showMessage(isCustomer ? "Você não possui veículo em uso para devolver." : "Por favor, selecione um veículo.", "danger");
        return;
    }

    setLoading(triggerButton, true, isCustomer ? "Devolvendo veículo..." : "Ocupando vaga...");

    try {
        await api.patch(`/api/v1/spaces/${id}/occupy`, { vehicleId });
        showMessage(isCustomer ? "Veículo devolvido com sucesso." : "Vaga ocupada com sucesso.");
        await loadSpaces();
    } catch (error) {
        showMessage(getErrorMessage(error), "danger");
    } finally {
        setLoading(triggerButton, false);
    }
}

async function releaseSpace(id, code, triggerButton) {
    if (!id || !Number.isInteger(Number(id))) {
        showMessage("Vaga selecionada inválida.", "danger");
        return;
    }

    const isCustomer = getAuth()?.role === "Customer";
    const label = code || "selecionada";
    const confirmationText = isCustomer
        ? `Retirar o veículo da vaga "${label}"?`
        : `Liberar vaga "${label}"?`;

    if (!confirm(confirmationText)) {
        return;
    }

    setLoading(triggerButton, true, isCustomer ? "Retirando veículo..." : "Liberando vaga...");

    try {
        await api.patch(`/api/v1/spaces/${id}/release`);
        showMessage(isCustomer ? "Veículo retirado com sucesso." : "Vaga liberada com sucesso.");
        await loadSpaces();
    } catch (error) {
        showMessage(getErrorMessage(error), "danger");
    } finally {
        setLoading(triggerButton, false);
    }
}

async function deleteSpace(id, code, triggerButton) {
    if (!id || !Number.isInteger(Number(id))) {
        showMessage("Vaga selecionada inválida.", "danger");
        return;
    }

    const label = code || "selecionada";

    if (!confirm(`Excluir vaga "${label}"?`)) {
        return;
    }

    setLoading(triggerButton, true, "Excluindo vaga...");

    try {
        await api.delete(`/api/v1/spaces/${id}`);
        spacesPaginator.adjustAfterDelete(loadedSpaces.length);
        showMessage("Vaga excluída com sucesso.");
        await loadSpaces();
    } catch (error) {
        showMessage(getErrorMessage(error), "danger");
    } finally {
        setLoading(triggerButton, false);
    }
}

spaceForm.addEventListener("submit", createSpace);
spaceTypeSelect.addEventListener("change", syncAllowedVehicleSelect);

const debouncedLoadSpaces = debounce(() => {
    spacesPaginator.reset();
    loadSpaces();
});

spacesSearchForm.addEventListener("submit", event => event.preventDefault());
spacesSearchQuery.addEventListener("input", debouncedLoadSpaces);
spacesFilterStation.addEventListener("change", () => {
    spacesPaginator.reset();
    loadSpaces();
});
spacesFilterType.addEventListener("change", () => {
    spacesPaginator.reset();
    loadSpaces();
});
spacesFilterStatus.addEventListener("change", () => {
    spacesPaginator.reset();
    loadSpaces();
});

spacesSection.addEventListener("click", (event) => {
    const button = event.target.closest("[data-action]");
    if (!button) {
        return;
    }

    const { action, id, code } = button.dataset;

    if (action === "reload-spaces") {
        loadSpaces();
    } else if (action === "export-spaces-page") {
        downloadCsv("/api/v1/spaces/export", { ...spacesPaginator.getParams(), ...getSpaceFilterParams(), exportAll: false }, "vagas-pagina.csv", getCsvToggleButton(button));
    } else if (action === "export-spaces-all") {
        downloadCsv("/api/v1/spaces/export", { ...getSpaceFilterParams(), exportAll: true }, "vagas.csv", getCsvToggleButton(button));
    } else if (action === "occupy-space") {
        occupySpace(id, code, button.closest("tr"), button);
    } else if (action === "release-space") {
        releaseSpace(id, code, button);
    } else if (action === "delete-space") {
        deleteSpace(id, code, button);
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
