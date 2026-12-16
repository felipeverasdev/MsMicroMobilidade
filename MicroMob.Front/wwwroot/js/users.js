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

    const auth = getAuth();
    const isAdmin = auth?.role === "Admin";
    const currentEmail = normalizeText(auth?.email);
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
        const isSelf = Boolean(currentEmail) && normalizeText(user.email) === currentEmail;
        const canDelete = (isAdmin && !isSelf) || (!isAdmin && isSelf);

        row.querySelector('[data-field="fullName"]').textContent = user.fullName;
        row.querySelector('[data-field="email"]').textContent = user.email;
        row.querySelector('[data-field="role"]').textContent = USER_ROLES[user.role] || user.role;

        const deleteButton = row.querySelector('[data-action="delete-user"]');
        if (canDelete) {
            deleteButton.dataset.id = user.id;
            deleteButton.dataset.self = String(isSelf);
            deleteButton.textContent = isSelf ? "Excluir minha conta" : "Excluir";
        } else {
            const cell = deleteButton.parentElement;
            deleteButton.remove();
            cell.textContent = "—";
        }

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

async function createUser(event) {
    event.preventDefault();
    clearFormErrors(userForm);

    const payload = buildUserPayload(userForm);

    if (!validateUserPayload(payload, userForm)) {
        showMessage("Corrija os campos destacados antes de salvar.", "danger");
        return;
    }

    try {
        await api.post("/api/v1/users", payload);

        userForm.reset();
        resetCitySelect(userCitySelect);
        showMessage("Usuário salvo com sucesso.");
        await loadUsers();
    } catch (error) {
        showMessage(getErrorMessage(error), "danger");
    }
}

async function deleteUser(id, isSelf) {
    if (!id) {
        return;
    }

    const confirmationMessage = isSelf
        ? "Tem certeza que deseja excluir a sua própria conta?"
        : "Tem certeza que deseja excluir este usuário?";

    if (!confirm(confirmationMessage)) {
        return;
    }

    try {
        await api.delete(`/api/v1/users/${id}`);

        if (isSelf) {
            clearAuth();
            window.location.replace("/Guest");
            return;
        }

        showMessage("Usuário excluído com sucesso.");
        await loadUsers();
    } catch (error) {
        showMessage(getErrorMessage(error), "danger");
    }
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
            deleteUser(button.dataset.id, button.dataset.self === "true");
        } else if (button.dataset.action === "clear-user-search") {
            usersSearchForm.reset();
            loadUsers();
        }
    });
}

if (isAuthenticated()) {
    initLocationSelects(userStateSelect, userCitySelect);
    loadUsers();
}
