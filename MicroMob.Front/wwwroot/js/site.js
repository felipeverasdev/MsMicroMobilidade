const api = axios.create({
    baseURL: "https://localhost:7295",
    headers: {
        "Content-Type": "application/json"
    }
});

const VEHICLE_TYPES = {
    Bicycle: "Bicicleta",
    Scooter: "Patinete",
    Shared: "Misto",
    Electric: "Elétrico"
};

const STATION_STATUS = {
    Active: "Ativa",
    Maintenance: "Em manutenção",
    Inactive: "Desativada"
};

const USER_ROLES = {
    Customer: "Cliente",
    Operator: "Operador",
    Admin: "Administrador"
};

const USER_STATUS = {
    Active: "Ativo",
    Inactive: "Inativo"
};

function showMessage(text, type = "success") {
    const output = document.getElementById("feedback");
    output.textContent = text;
    output.className = `alert alert-${type}`;
}

function getErrorMessage(error) {
    return error?.response?.data?.detail
        || error?.response?.data?.title
        || "Erro ao comunicar com a API.";
}

function toApiTime(value) {
    if (!value) {
        return null;
    }

    return value.length === 5 ? `${value}:00` : value;
}

const activeUserInput = document.getElementById("active-user-id");

if (activeUserInput) {
    activeUserInput.addEventListener("input", () => {
        const value = activeUserInput.value.trim();

        if (value) {
            api.defaults.headers.common["X-User-Id"] = value;
        } else {
            delete api.defaults.headers.common["X-User-Id"];
        }
    });
}
