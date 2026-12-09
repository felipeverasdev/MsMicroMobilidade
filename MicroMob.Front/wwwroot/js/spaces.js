const spacesSection = document.getElementById("spaces");
const spaceForm = document.getElementById("space-form");
const spacesTbody = document.getElementById("spaces-tbody");
const spaceRowTemplate = document.getElementById("space-row-template");

async function loadSpaces() {
    try {
        const { data } = await api.get("/api/v1/spaces");
        spacesTbody.replaceChildren();

        if (!data || data.length === 0) {
            spacesTbody.innerHTML = `<tr><td class="text-center text-warning">Nenhuma vaga encontrada.</td></tr>`;
            return;
        }

        for (const space of data) {
            const row = spaceRowTemplate.content.cloneNode(true);
            row.querySelector('[data-field="id"]').textContent = space.id;
            row.querySelector('[data-field="stationId"]').textContent = space.stationId;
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
            releaseButton.dataset.id = space.id;
            deleteButton.dataset.id = space.id;

            vehicleSelect.hidden = space.isOccupied;
            occupyButton.hidden = space.isOccupied;
            releaseButton.hidden = !space.isOccupied;

            spacesTbody.appendChild(row);
        }
    } catch (error) {
        showMessage(getErrorMessage(error), "danger");
    }
}

async function createSpace(event) {
    event.preventDefault();
    const form = new FormData(spaceForm);

    const payload = {
        stationId: Number(form.get("stationId")),
        code: form.get("code")?.trim(),
        allowedVehicleType: form.get("allowedVehicleType"),
        hasChargingPoint: spaceForm.elements.hasChargingPoint.checked
    };

    const requiredFields = [
        payload.stationId, payload.code, payload.allowedVehicleType
    ];

    if (requiredFields.some(field => !field || !String(field))) {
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
        showMessage("Vaga cadastrada com sucesso.");
        await loadSpaces();
        await loadStations();
    } catch (error) {
        showMessage(getErrorMessage(error), "danger");
    }
}

async function occupySpace(id, row) {
    const vehicleType = row.querySelector("[data-vehicle-select]").value;

    if (!vehicleType) {
        showMessage("Por favor, selecione o tipo de veículo.", "danger");
        return;
    }

    try {
        await api.patch(`/api/v1/spaces/${id}/occupy`, { vehicleType });
        showMessage(`Vaga #${id} ocupada.`);
        await loadSpaces();
        await loadStations();
    } catch (error) {
        showMessage(getErrorMessage(error), "danger");
    }
}

async function releaseSpace(id) {
    if (!confirm(`Liberar vaga #${id}?`)) {
        return;
    }

    if (!id || isNaN(id)) {
        showMessage("ID da vaga inválido.", "danger");
        return;
    }

    try {
        await api.patch(`/api/v1/spaces/${id}/release`);
        showMessage(`Vaga #${id} liberada.`);
        await loadSpaces();
        await loadStations();
    } catch (error) {
        showMessage(getErrorMessage(error), "danger");
    }
}

async function deleteSpace(id) {
    if (!confirm(`Excluir vaga #${id}?`)) {
        return;
    }

    if (!id || isNaN(id)) {
        showMessage("ID da vaga inválido.", "danger");
        return;
    }

    try {
        await api.delete(`/api/v1/spaces/${id}`);
        showMessage(`Vaga #${id} excluída com sucesso.`);
        await loadSpaces();
        await loadStations();
    } catch (error) {
        showMessage(getErrorMessage(error), "danger");
    }
}

spaceForm.addEventListener("submit", createSpace);

spacesSection.addEventListener("click", (event) => {
    const button = event.target.closest("[data-action]");
    if (!button) {
        return;
    }

    const { action, id } = button.dataset;

    if (action === "reload-spaces") {
        loadSpaces();
    }

    if (action === "occupy-space") {
        occupySpace(id, button.closest("tr"));
    }

    if (action === "release-space") {
        releaseSpace(id);
    }

    if (action === "delete-space") {
        deleteSpace(id);
    }
});

loadSpaces();
