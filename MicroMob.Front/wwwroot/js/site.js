const api = axios.create({
    baseURL: document.body.dataset.apiBaseUrl || window.location.origin,
    headers: {
        "Content-Type": "application/json"
    }
});

const currentUserId = sessionStorage.getItem("microMobUserId");
if (currentUserId) {
    api.defaults.headers.common["X-User-Id"] = currentUserId;
}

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
        || error?.message
        || "Erro ao comunicar com a API.";
}

function toApiTime(value) {
    if (!value) {
        return null;
    }

    return value.length === 5 ? `${value}:00` : value;
}

function showFieldError(field, message) {
    const input = document.querySelector(`[name="${field}"]`);
    const errorId = field === "zipCode" ? "zip-error" : `${field}-error`;
    const error = document.querySelector(`[data-error-for="${field}"]`) || document.getElementById(errorId);

    if (input) {
        input.classList.add("is-invalid");
        input.setAttribute("aria-invalid", "true");
    }

    if (error) {
        error.textContent = message;
    }
}
