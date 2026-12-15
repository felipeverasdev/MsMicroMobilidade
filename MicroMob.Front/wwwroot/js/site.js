const api = axios.create({
    baseURL: document.body.dataset.apiBaseUrl || window.location.origin,
    headers: {
        "Content-Type": "application/json"
    }
});

const AUTH_STORAGE_KEY = "microMobAuth";
const IBGE_STATES_URL = "https://servicodados.ibge.gov.br/api/v1/localidades/estados?orderBy=nome";

const VEHICLE_TYPES = {
    Bicycle: "Bicicleta",
    Scooter: "Patinete"
};

const SPACE_TYPES = {
    Normal: "Normal",
    Shared: "Compartilhada"
};

const VEHICLE_STATUS = {
    Available: "Disponível",
    Reserved: "Reservado",
    InUse: "Em uso",
    Maintenance: "Em manutenção"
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

function getAuth() {
    const raw = sessionStorage.getItem(AUTH_STORAGE_KEY);
    if (!raw) {
        return null;
    }

    try {
        return JSON.parse(raw);
    } catch {
        sessionStorage.removeItem(AUTH_STORAGE_KEY);
        return null;
    }
}

function setAuth(auth) {
    sessionStorage.setItem(AUTH_STORAGE_KEY, JSON.stringify(auth));
    api.defaults.headers.common["Authorization"] = `Bearer ${auth.accessToken}`;
    updateAuthNav();
}

function clearAuth() {
    sessionStorage.removeItem(AUTH_STORAGE_KEY);
    delete api.defaults.headers.common["Authorization"];
    updateAuthNav();
}

function updateAuthNav() {
    const loginItem = document.getElementById("nav-login-item");
    const userItem = document.getElementById("nav-user-item");
    const userName = document.getElementById("nav-user-name");

    if (!loginItem || !userItem || !userName) {
        return;
    }

    const auth = getAuth();

    if (auth?.accessToken) {
        loginItem.hidden = true;
        userItem.hidden = false;
        userName.textContent = `${auth.fullName} (${USER_ROLES[auth.role] || auth.role})`;
    } else {
        loginItem.hidden = false;
        userItem.hidden = true;
        userName.textContent = "";
    }
}

const initialAuth = getAuth();
if (initialAuth?.accessToken) {
    api.defaults.headers.common["Authorization"] = `Bearer ${initialAuth.accessToken}`;
}

function showMessage(text, type = "success") {
    const output = document.getElementById("feedback");
    output.textContent = text;
    output.className = `alert alert-${type}`;
}

function getErrorMessage(error) {
    const status = error?.response?.status;
    const detail = error?.response?.data?.detail;

    if (detail) {
        return detail;
    }

    if (status === 401) {
        return "Faça login para realizar esta operação.";
    }

    if (status === 403) {
        return "Você não tem permissão para realizar esta operação.";
    }

    return error?.response?.data?.title
        || error?.message
        || "Erro ao comunicar com a API.";
}

function toApiTime(value) {
    if (!value) {
        return null;
    }

    return value.length === 5 ? `${value}:00` : value;
}

function normalizeText(value) {
    return String(value || "")
        .normalize("NFD")
        .replace(/[\u0300-\u036f]/g, "")
        .toLowerCase()
        .trim();
}

function showFieldError(field, message) {
    const input = document.querySelector(`[name="${field}"]`);
    const error = document.querySelector(`[data-error-for="${field}"]`);

    if (input) {
        input.classList.add("is-invalid");
        input.setAttribute("aria-invalid", "true");
    }

    if (error) {
        error.textContent = message;
    }
}

function resetCitySelect(citySelect) {
    if (!citySelect) {
        return;
    }

    citySelect.replaceChildren();
    const option = document.createElement("option");
    option.value = "";
    option.textContent = "Selecione uma UF primeiro";
    citySelect.appendChild(option);
    citySelect.disabled = true;
}

async function initLocationSelects(stateSelect, citySelect) {
    if (!stateSelect || !citySelect) {
        return;
    }

    resetCitySelect(citySelect);

    try {
        const { data: states } = await axios.get(IBGE_STATES_URL);
        stateSelect.replaceChildren();

        const placeholder = document.createElement("option");
        placeholder.value = "";
        placeholder.textContent = "Selecione";
        stateSelect.appendChild(placeholder);

        for (const state of states) {
            const option = document.createElement("option");
            option.value = state.sigla;
            option.textContent = `${state.sigla} - ${state.nome}`;
            stateSelect.appendChild(option);
        }
    } catch {
        showMessage("Não foi possível carregar a lista de estados do IBGE.", "warning");
    }

    stateSelect.addEventListener("change", async () => {
        const uf = stateSelect.value;

        if (!uf) {
            resetCitySelect(citySelect);
            return;
        }

        citySelect.replaceChildren();
        const loadingOption = document.createElement("option");
        loadingOption.value = "";
        loadingOption.textContent = "Carregando cidades...";
        citySelect.appendChild(loadingOption);
        citySelect.disabled = true;

        try {
            const { data: cities } = await axios.get(`https://servicodados.ibge.gov.br/api/v1/localidades/estados/${uf}/municipios?orderBy=nome`);
            citySelect.replaceChildren();

            const placeholder = document.createElement("option");
            placeholder.value = "";
            placeholder.textContent = "Selecione";
            citySelect.appendChild(placeholder);

            for (const city of cities) {
                const option = document.createElement("option");
                option.value = city.nome;
                option.textContent = city.nome;
                citySelect.appendChild(option);
            }

            citySelect.disabled = false;
        } catch {
            resetCitySelect(citySelect);
            showMessage("Não foi possível carregar as cidades do estado selecionado.", "warning");
        }
    });
}

document.addEventListener("click", (event) => {
    const trigger = event.target.closest('[data-action="logout"]');
    if (!trigger) {
        return;
    }

    clearAuth();
    showMessage("Sessão encerrada com sucesso.");
});

updateAuthNav();
