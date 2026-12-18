const api = axios.create({
    baseURL: document.body.dataset.apiBaseUrl || window.location.origin,
    headers: {
        "Content-Type": "application/json"
    }
});

const AUTH_STORAGE_KEY = "microMobAuth";
const IBGE_STATES_URL = "https://servicodados.ibge.gov.br/api/v1/localidades/estados?orderBy=nome";
const PUBLIC_PAGES = new Set(["/Guest", "/Login", "/Register", "/Faq", "/Help", "/Error", "/Privacy"]);
const GUEST_ONLY_PAGES = new Set(["/Guest", "/Login", "/Register"]);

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

const VEHICLE_TYPE_ICONS = {
    Bicycle: "bi-bicycle",
    Scooter: "bi-scooter"
};

const SPACE_TYPE_ICONS = {
    Normal: "bi-p-square",
    Shared: "bi-grid"
};

const STATION_STATUS_ICONS = {
    Active: "bi-check-circle-fill text-success",
    Maintenance: "bi-wrench-adjustable-circle-fill text-warning",
    Inactive: "bi-x-circle-fill text-secondary"
};

const VEHICLE_STATUS_ICONS = {
    Available: "bi-check-circle-fill text-success",
    Reserved: "bi-bookmark-fill text-info",
    InUse: "bi-play-circle-fill text-primary",
    Maintenance: "bi-wrench-adjustable-circle-fill text-warning"
};

const USER_ROLE_ICONS = {
    Admin: "bi-shield-lock-fill text-danger",
    Operator: "bi-person-badge-fill text-primary",
    Customer: "bi-person-fill text-secondary"
};

function createIconNode(iconClass) {
    const icon = document.createElement("i");
    icon.className = `bi ${iconClass}`;
    icon.setAttribute("aria-hidden", "true");
    return icon;
}

function renderIconIndicator(container, iconClasses, label, visibleSuffix = "") {
    container.replaceChildren();
    const wrapper = document.createElement("span");
    wrapper.className = "icon-indicator";
    wrapper.title = label;

    const classes = Array.isArray(iconClasses) ? iconClasses : [iconClasses];
    for (const iconClass of classes) {
        wrapper.appendChild(createIconNode(iconClass));
    }

    if (visibleSuffix) {
        const suffix = document.createElement("span");
        suffix.className = "small";
        suffix.setAttribute("aria-hidden", "true");
        suffix.textContent = visibleSuffix;
        wrapper.appendChild(suffix);
    }

    const srOnly = document.createElement("span");
    srOnly.className = "visually-hidden";
    srOnly.textContent = label;
    wrapper.appendChild(srOnly);

    container.appendChild(wrapper);
}

function setIconButton(button, iconClass, label) {
    button.setAttribute("aria-label", label);
    button.title = label;
    button.replaceChildren(createIconNode(iconClass));
}

function debounce(fn, delay = 1000) {
    let timerId;
    return (...args) => {
        clearTimeout(timerId);
        timerId = setTimeout(() => fn(...args), delay);
    };
}

async function downloadCsv(url, params, filename, triggerButton = null) {
    setLoading(triggerButton, true, "Exportando CSV...");

    try {
        const response = await api.get(url, { params, responseType: "blob" });
        const blobUrl = URL.createObjectURL(response.data);
        const link = document.createElement("a");
        link.href = blobUrl;
        link.download = filename;
        document.body.appendChild(link);
        link.click();
        link.remove();
        URL.revokeObjectURL(blobUrl);
        showMessage("Exportação concluída.");
    } catch (error) {
        if (error?.response?.data instanceof Blob) {
            try {
                const parsed = JSON.parse(await error.response.data.text());
                if (parsed?.detail) {
                    showMessage(parsed.detail, "danger");
                    return;
                }
            } catch {
            }
        }
        showMessage(getErrorMessage(error), "danger");
    } finally {
        setLoading(triggerButton, false);
    }
}

function decodeJwtPayload(token) {
    try {
        const payloadPart = token.split(".")[1];
        if (!payloadPart) {
            return null;
        }

        const base64 = payloadPart.replace(/-/g, "+").replace(/_/g, "/");
        return JSON.parse(atob(base64));
    } catch {
        return null;
    }
}

function isTokenExpired(token) {
    const payload = decodeJwtPayload(token);
    if (!payload) {
        return true;
    }

    if (!payload.exp) {
        return false;
    }

    return payload.exp * 1000 <= Date.now();
}

function getCurrentUserId() {
    const auth = getAuth();
    if (!auth) {
        return null;
    }

    if (Number.isInteger(auth.userId) && auth.userId > 0) {
        return auth.userId;
    }

    const payload = decodeJwtPayload(auth.accessToken);
    const sub = Number(payload?.sub);
    return Number.isInteger(sub) && sub > 0 ? sub : null;
}

function getAuth() {
    const raw = sessionStorage.getItem(AUTH_STORAGE_KEY);
    if (!raw) {
        return null;
    }

    try {
        const auth = JSON.parse(raw);
        if (!auth?.accessToken || isTokenExpired(auth.accessToken)) {
            sessionStorage.removeItem(AUTH_STORAGE_KEY);
            return null;
        }

        return auth;
    } catch {
        sessionStorage.removeItem(AUTH_STORAGE_KEY);
        return null;
    }
}

function isAuthenticated() {
    return Boolean(getAuth()?.accessToken);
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
    const auth = getAuth();
    const authenticated = Boolean(auth?.accessToken);
    const isAdmin = authenticated && auth.role === "Admin";
    const isStaff = authenticated && (auth.role === "Admin" || auth.role === "Operator");
    const isCustomer = authenticated && auth.role === "Customer";

    document.querySelectorAll("[data-auth-only]").forEach(element => {
        element.hidden = !authenticated;
    });

    document.querySelectorAll("[data-guest-only]").forEach(element => {
        element.hidden = authenticated;
    });

    document.querySelectorAll("[data-admin-only]").forEach(element => {
        element.hidden = !isAdmin;
    });

    document.querySelectorAll("[data-staff-only]").forEach(element => {
        element.hidden = !isStaff;
    });

    document.querySelectorAll("[data-customer-only]").forEach(element => {
        element.hidden = !isCustomer;
    });

    const userName = document.getElementById("nav-user-name");
    if (userName) {
        userName.textContent = authenticated ? `${auth.fullName} (${USER_ROLES[auth.role] || auth.role})` : "";
    }
}

function enforceAuthRoute() {
    const currentPage = document.body.dataset.currentPage || "";
    const authenticated = isAuthenticated();

    if (!authenticated && !PUBLIC_PAGES.has(currentPage)) {
        window.location.replace("/Guest");
        return false;
    }

    if (authenticated && GUEST_ONLY_PAGES.has(currentPage)) {
        window.location.replace("/");
        return false;
    }

    return true;
}

const initialAuth = getAuth();
if (initialAuth?.accessToken) {
    api.defaults.headers.common["Authorization"] = `Bearer ${initialAuth.accessToken}`;
}

api.interceptors.response.use(
    response => response,
    error => {
        const status = error?.response?.status;
        const url = String(error?.config?.url || "");

        if (status === 401 && !url.includes("/api/v1/auth/login")) {
            clearAuth();
            window.location.replace("/Guest");
        }

        return Promise.reject(error);
    }
);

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

    return error?.response?.data?.title || error?.message || "Erro ao comunicar com a API.";
}

function toApiTime(value) {
    if (!value) {
        return null;
    }

    return value.length === 5 ? `${value}:00` : value;
}

function normalizeText(value) {
    return String(value || "").normalize("NFD").replace(/[\u0300-\u036f]/g, "").toLowerCase().trim();
}

function showFieldError(field, message, form) {
    const root = form || document;
    const input = root.querySelector(`[name="${field}"]`);
    const error = root.querySelector(`[data-error-for="${field}"]`);

    if (input) {
        input.classList.add("is-invalid");
        input.setAttribute("aria-invalid", "true");
    }

    if (error) {
        error.textContent = message;
    }
}

function clearFormErrors(form) {
    if (!form) {
        return;
    }

    form.querySelectorAll(".is-invalid").forEach(input => {
        input.classList.remove("is-invalid");
        input.removeAttribute("aria-invalid");
    });

    form.querySelectorAll("[data-error-for]").forEach(error => {
        error.textContent = "";
    });
}

function isValidCpf(cpf) {
    cpf = cpf.replace(/\D/g, "");

    if (cpf.length !== 11) {
        return false;
    }

    if (/^(\d)\1{10}$/.test(cpf)) {
        return false;
    }

    return true;
}

function buildUserPayload(formElement, defaultRole = "") {
    const form = new FormData(formElement);
    const value = field => String(form.get(field) || "").trim();

    return {
        fullName: value("fullName"),
        email: value("email").toLowerCase(),
        cpf: value("cpf").replace(/\D/g, ""),
        role: value("role") || defaultRole,
        password: String(form.get("password") || ""),
        address: {
            street: value("street"),
            number: value("number"),
            neighborhood: value("neighborhood"),
            city: value("city"),
            state: value("state").toUpperCase(),
            zipCode: value("zipCode").replace(/\D/g, ""),
            complement: value("complement") || null
        }
    };
}

function validateUserPayload(payload, form) {
    const errors = {};
    const addError = (field, message) => {
        errors[field] = message;
    };

    if (!payload.fullName) {
        addError("fullName", "O nome é obrigatório.");
    } else if (payload.fullName.length < 3) {
        addError("fullName", "O nome deve ter pelo menos 3 caracteres.");
    } else if (!/^[\p{L}\p{M}][\p{L}\p{M}\s'-]*$/u.test(payload.fullName)) {
        addError("fullName", "Informe um nome válido, sem números ou símbolos.");
    }

    if (!payload.email) {
        addError("email", "O e-mail é obrigatório.");
    } else if (!/^[^\s@]+@[^\s@]+\.[^\s@]+$/.test(payload.email)) {
        addError("email", "Por favor, informe um e-mail válido.");
    }

    if (!payload.cpf) {
        addError("cpf", "O CPF é obrigatório.");
    } else if (!isValidCpf(payload.cpf)) {
        addError("cpf", "Por favor, informe um CPF válido.");
    }

    if (payload.role !== "Customer" && payload.role !== "Operator") {
        addError("role", "Selecione uma função válida.");
    }

    if (!payload.password) {
        addError("password", "A senha é obrigatória.");
    } else if (payload.password.length < 6) {
        addError("password", "A senha deve conter pelo menos 6 caracteres.");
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
        showFieldError(field, message, form);
    }

    return Object.keys(errors).length === 0;
}

function resetCitySelect(citySelect) {
    if (!citySelect) {
        return;
    }

    citySelect.replaceChildren();
    const option = document.createElement("option");
    option.value = "";
    option.textContent = "Selecione um estado primeiro";
    citySelect.appendChild(option);
    citySelect.disabled = true;
}

async function initLocationSelects(stateSelect, citySelect) {
    if (!stateSelect || !citySelect) {
        return;
    }

    resetCitySelect(citySelect);
    stateSelect.disabled = true;
    stateSelect.setAttribute("aria-busy", "true");
    announceStatus("Carregando estados...");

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
        showMessage("Não foi possível carregar a lista de estados.", "warning");
    } finally {
        stateSelect.disabled = false;
        stateSelect.removeAttribute("aria-busy");
        announceStatus("");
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
        citySelect.setAttribute("aria-busy", "true");
        announceStatus("Carregando cidades...");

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
        } finally {
            citySelect.removeAttribute("aria-busy");
            announceStatus("");
        }
    });
}

document.addEventListener("click", (event) => {
    const trigger = event.target.closest('[data-action="logout"]');
    if (!trigger) {
        return;
    }

    clearAuth();
    window.location.replace("/Guest");
});

function initPopovers() {
    if (typeof bootstrap === "undefined" || !bootstrap.Popover) {
        return;
    }

    document.querySelectorAll('[data-bs-toggle="popover"]').forEach(element => {
        new bootstrap.Popover(element);
    });
}

const loadingStateMap = new WeakMap();

function announceStatus(message, customAnnouncer = undefined) {
    const target = customAnnouncer === undefined
        ? document.getElementById("loading-announcer")
        : customAnnouncer;

    if (!target) {
        return;
    }

    target.textContent = "";
    if (message) {
        requestAnimationFrame(() => {
            target.textContent = message;
        });
    }
}

function getCsvToggleButton(button) {
    return button?.closest(".btn-group")?.querySelector(".dropdown-toggle") || button;
}

function setLoading(element, isLoading, message = "Carregando...", announcer = undefined) {
    if (!element) return;

    const isButton = element.tagName === "BUTTON" || element.tagName === "INPUT";

    if (isLoading) {
        if (isButton) {
            if (!loadingStateMap.has(element)) {
                const hasVisibleText = Boolean(element.textContent.trim());
                loadingStateMap.set(element, {
                    nodes: Array.from(element.childNodes),
                    ariaLabel: element.getAttribute("aria-label"),
                    title: element.getAttribute("title"),
                    iconOnly: !hasVisibleText
                });
            }

            const state = loadingStateMap.get(element);
            element.disabled = true;
            element.setAttribute("aria-busy", "true");
            element.setAttribute("aria-label", message);
            element.title = message;

            const spinner = document.createElement("span");
            spinner.className = state.iconOnly ? "spinner-border spinner-border-sm" : "spinner-border spinner-border-sm me-1";
            spinner.setAttribute("aria-hidden", "true");

            const textNode = document.createElement("span");
            if (state.iconOnly) {
                textNode.className = "visually-hidden";
            }
            textNode.textContent = message;

            element.replaceChildren(spinner, textNode);
        } else {
            let state = loadingStateMap.get(element);
            if (!state) {
                const indicator = document.createElement("div");
                indicator.className = "loading-status d-flex align-items-center gap-2 text-muted small py-2";
                indicator.setAttribute("role", "status");

                const spinner = document.createElement("span");
                spinner.className = "spinner-border spinner-border-sm";
                spinner.setAttribute("aria-hidden", "true");

                const textNode = document.createElement("span");
                indicator.append(spinner, textNode);

                element.insertAdjacentElement("beforebegin", indicator);
                state = { indicator, textNode };
                loadingStateMap.set(element, state);
            }

            state.textNode.textContent = message;
            element.classList.add("is-loading");
            element.setAttribute("aria-busy", "true");
        }

        if (announcer !== false) {
            announceStatus(message, announcer);
        }
    } else {
        const state = loadingStateMap.get(element);

        if (isButton) {
            element.disabled = false;
            element.removeAttribute("aria-busy");

            if (state) {
                element.replaceChildren(...state.nodes);
                if (state.ariaLabel !== null) {
                    element.setAttribute("aria-label", state.ariaLabel);
                } else {
                    element.removeAttribute("aria-label");
                }
                if (state.title !== null) {
                    element.title = state.title;
                } else {
                    element.removeAttribute("title");
                }
                loadingStateMap.delete(element);
            }
        } else {
            element.classList.remove("is-loading");
            element.removeAttribute("aria-busy");

            if (state) {
                state.indicator.remove();
                loadingStateMap.delete(element);
            }
        }

        if (announcer !== false) {
            announceStatus("", announcer);
        }
    }
}

updateAuthNav();
enforceAuthRoute();
initPopovers();
