const stationsSection = document.getElementById("stations");
const stationForm = document.getElementById("station-form");
const stationsTbody = document.getElementById("stations-tbody");
const stationRowTemplate = document.getElementById("station-row-template");

async function loadStations() {
    try {
        const { data } = await api.get("/api/v1/stations");
        stationsTbody.replaceChildren();

        for (const station of data) {
            const row = stationRowTemplate.content.cloneNode(true);
            row.querySelector('[data-field="id"]').textContent = station.id;
            row.querySelector('[data-field="name"]').textContent = station.name;
            row.querySelector('[data-field="userId"]').textContent = station.userId;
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
        name: form.get("name"),
        totalCapacity: Number(form.get("totalCapacity")),
        is24Hours,
        openingTime: is24Hours ? null : toApiTime(form.get("openingTime")),
        closingTime: is24Hours ? null : toApiTime(form.get("closingTime")),
        status: form.get("status"),
        referencePoint: form.get("referencePoint") || null,
        address: {
            street: form.get("street"),
            number: form.get("number"),
            neighborhood: form.get("neighborhood"),
            city: form.get("city"),
            state: form.get("state"),
            zipCode: form.get("zipCode"),
            complement: form.get("complement") || null
        }
    };

    try {
        await api.post("/api/v1/stations", payload);
        stationForm.reset();
        showMessage("Estação cadastrada com sucesso.");
        await loadStations();
        await loadUsers();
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
