const usersSection = document.getElementById("users");
const userForm = document.getElementById("user-form");
const usersSearchForm = document.getElementById("users-search-form");
const usersSearchQuery = document.getElementById("users-search-query");
const usersFilterRole = document.getElementById("users-filter-role");
const usersFilterStatus = document.getElementById("users-filter-status");
const usersTableWrapper = document.getElementById("users-table-wrapper");
const usersTbody = document.getElementById("users-tbody");
const usersEmpty = document.getElementById("users-empty");
const userRowTemplate = document.getElementById("user-row-template");
const userStateSelect = document.getElementById("user-state");
const userCitySelect = document.getElementById("user-city");

let loadedUsers = [];

function renderUsers() {
    if (!usersTbody || !userRowTemplate) return;

    const query = normalizeText(usersSearchQuery?.value);
    const filteredUsers = loadedUsers.filter(user => {
        if (!query) return true;
        return normalizeText(user.fullName).includes(query)
            || normalizeText(user.email).includes(query);
    });

    usersTbody.replaceChildren();

    if (filteredUsers.length === 0) {
        usersTableWrapper.hidden = true;
        usersEmpty.hidden = false;
        return;
    }

    usersTableWrapper.hidden = false;
    usersEmpty.hidden = true;

    for (const user of filteredUsers) {
        const row = userRowTemplate.content.cloneNode(true);
        row.querySelector('[data-field="fullName"]').textContent = user.fullName;
        row.querySelector('[data-field="email"]').textContent = user.email;
        row.querySelector('[data-field="role"]').textContent = USER_ROLES[user.role] || user.role;

        const deleteButton = row.querySelector('[data-action="delete-user"]');
        deleteButton.dataset.id = user.id;
        deleteButton.dataset.name = user.fullName;

        usersTbody.appendChild(row);
    }
}

async function loadUsers() {
    if (!usersTbody || !userRowTemplate) return;

    const params = {};
    if (usersFilterRole?.value) {
        params.role = usersFilterRole.value;
    }
    if (usersFilterStatus?.value) {
        params.status = usersFilterStatus.value;
    }

    try {
        const { data } = await api.get("/api/v1/users", { params });
        loadedUsers = Array.isArray(data) ? data : [];
        renderUsers();
    } catch (error) {
        loadedUsers = [];
        renderUsers();
        showMessage(getErrorMessage(error), "danger");
    }
}

function clearUserFieldErrors() {
    if (!userForm) return;

    userForm.querySelectorAll(".is-invalid").forEach(input => {
        input.classList.remove("is-invalid");
        input.removeAttribute("aria-invalid");
    });

    userForm.querySelectorAll("[data-error-for]").forEach(error => {
        error.textContent = "";
    });
}

function validateFields(payload) {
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

    if (!Object.hasOwn(USER_ROLES, payload.role)) {
        addError("role", "Selecione uma função válida.");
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
        showFieldError(field, message);
    }

    return Object.keys(errors).length === 0;
}

async function createUser(event) {
    event.preventDefault();
    clearUserFieldErrors();

    const form = new FormData(userForm);
    const value = field => String(form.get(field) || "").trim();

    const payload = {
        fullName: value("fullName"),
        email: value("email").toLowerCase(),
        cpf: value("cpf").replace(/\D/g, ""),
        role: value("role"),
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

    if (!validateFields(payload)) {
        showMessage("Corrija os campos destacados antes de salvar.", "danger");
        return;
    }

    try {
        const { data: createdUser } = await api.post("/api/v1/users", payload);

        if (createdUser?.id) {
            const userId = String(createdUser.id);
            api.defaults.headers.common["X-User-Id"] = userId;
            sessionStorage.setItem("microMobUserId", userId);
        }

        userForm.reset();
        resetCitySelect(userCitySelect);
        showMessage(`Usuário "${payload.fullName}" cadastrado com sucesso.`);
        await loadUsers();
    } catch (error) {
        showMessage(getErrorMessage(error), "danger");
    }
}

async function deleteUser(id, name) {
    if (!id) {
        return;
    }

    const displayName = name || "selecionado";

    if (!confirm(`Excluir usuário "${displayName}"?`)) {
        return;
    }

    try {
        await api.delete(`/api/v1/users/${id}`);

        if (String(api.defaults.headers.common["X-User-Id"]) === String(id)) {
            delete api.defaults.headers.common["X-User-Id"];
            sessionStorage.removeItem("microMobUserId");
        }

        showMessage(`Usuário "${displayName}" excluído com sucesso.`);
        await loadUsers();
    } catch (error) {
        showMessage(getErrorMessage(error), "danger");
    }
}

function isValidCpf(cpf) {
    cpf = cpf.replace(/\D/g, "");

    if (cpf.length !== 11)
        return false;

    if (/^(\d)\1{10}$/.test(cpf))
        return false;

    return true;
}

if (userForm) {
    userForm.addEventListener("submit", createUser);
}

if (usersSearchForm) {
    usersSearchForm.addEventListener("submit", event => event.preventDefault());
    usersSearchQuery.addEventListener("input", renderUsers);
    usersFilterRole.addEventListener("change", loadUsers);
    usersFilterStatus.addEventListener("change", loadUsers);
}

if (usersSection) {
    usersSection.addEventListener("click", event => {
        const button = event.target.closest("[data-action]");
        if (!button) return;

        if (button.dataset.action === "reload-users") {
            loadUsers();
        } else if (button.dataset.action === "delete-user") {
            deleteUser(button.dataset.id, button.dataset.name);
        } else if (button.dataset.action === "clear-user-search") {
            usersSearchForm.reset();
            loadUsers();
        }
    });
}

initLocationSelects(userStateSelect, userCitySelect);
loadUsers();
