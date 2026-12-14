const stationsSection = document.getElementById("stations");
const stationForm = document.getElementById("station-form");
const stationsTbody = document.getElementById("stations-tbody");
const stationRowTemplate = document.getElementById("station-row-template");

async function loadStations() {
    try {
        const { data } = await api.get("/api/v1/stations");
        stationsTbody.replaceChildren();

        if (!data || data.length === 0) {
            stationsTbody.innerHTML = `<tr><td class="text-center text-warning">Nenhuma estação encontrada.</td></tr>`;
            return;
        }

        for (const station of data) {
            const operator = await api.get(`/api/v1/users/${station.userId}`).then(response => response.data.fullName).catch(() => "Desconhecido");
            const row = stationRowTemplate.content.cloneNode(true);
            row.querySelector('[data-field="name"]').textContent = station.name;
            row.querySelector('[data-field="operator"]').textContent = operator;
            row.querySelector('[data-field="status"]').textContent = STATION_STATUS[station.status] || station.status;
            row.querySelector('[data-field="capacity"]').textContent = `${station.availableSpacesCount} / ${station.registeredSpacesCount} / ${station.totalCapacity}`;
            row.querySelector('[data-field="schedule"]').textContent = station.is24Hours
                ? "24 horas"
                : `${station.openingTime} - ${station.closingTime}`;
            row.querySelector('[data-action="delete-station"]').dataset.id = station.id;
            stationsTbody.appendChild(row);
        }
    } catch (error) {
        showMessage(getErrorMessage(error), "danger");
    }
}

async function createStation(event) {
    event.preventDefault();
    const form = new FormData(stationForm);
    const is24Hours = stationForm.elements.is24Hours.checked;

    const payload = {
        userId: Number(form.get("userId")),
        name: form.get("name")?.trim(),
        totalCapacity: Number(form.get("totalCapacity")),
        is24Hours,
        openingTime: is24Hours ? null : toApiTime(form.get("openingTime")),
        closingTime: is24Hours ? null : toApiTime(form.get("closingTime")),
        status: form.get("status"),
        referencePoint: form.get("referencePoint") || null,
        address: {
            street: form.get("street")?.trim(),
            number: form.get("number")?.trim(),
            neighborhood: form.get("neighborhood")?.trim(),
            city: form.get("city")?.trim(),
            state: form.get("state")?.trim().toUpperCase(),
            zipCode: form.get("zipCode")?.replace(/\D/g, ''),
            complement: form.get("complement") || null
        }
    };

    const requiredFields = [
        payload.userId, payload.name, payload.totalCapacity, payload.status, payload.address.street, payload.address.number, payload.address.neighborhood, payload.address.city, payload.address.state, payload.address.zipCode
    ];

    if (requiredFields.some(field => !field || !String(field))) {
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

    try {
        await api.post("/api/v1/stations", payload);
        stationForm.reset();
        showMessage("Estação cadastrada com sucesso.");
        await loadStations();
    } catch (error) {
        showMessage(getErrorMessage(error), "danger");
    }
}

async function deleteStation(id) {
    if (!confirm(`Excluir estação #${id}?`)) {
        return;
    }

    try {
        await api.delete(`/api/v1/stations/${id}`);
        showMessage(`Estação #${id} excluída.`);
        await loadStations();
    } catch (error) {
        showMessage(getErrorMessage(error), "danger");
    }
}

stationForm.addEventListener("submit", createStation);

stationsSection.addEventListener("click", (event) => {
    const button = event.target.closest("[data-action]");
    if (!button) {
        return;
    }

    if (button.dataset.action === "reload-stations") {
        loadStations();
    }

    if (button.dataset.action === "delete-station") {
        deleteStation(button.dataset.id);
    }
});

loadStations();
