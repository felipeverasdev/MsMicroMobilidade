const usersPageTitle = document.getElementById("users-page-title");
const usersPageSubtitle = document.getElementById("users-page-subtitle");
const usersHeading = document.getElementById("users-heading");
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
const reloadUsersButton = document.getElementById("btn-atualizar");
const saveUserButton = document.getElementById("btn-salvar");

let loadedUsers = [];

const usersPaginator = createPaginator({
    wrapper: document.getElementById("users-pagination-wrapper"),
    list: document.getElementById("users-pagination"),
    infoElements: document.querySelectorAll(".users-pagination-info"),
    pageSizeSelect: document.getElementById("users-page-size"),
    onChange: () => loadUsers()
});

function getUserFilterParams() {
    const params = {};
    const search = String(usersSearchQuery?.value || "").trim();
    if (search) params.search = search;
    if (usersFilterRole?.value) params.role = usersFilterRole.value;
    if (getAuth()?.role === "Admin" && usersFilterStatus?.value) params.status = usersFilterStatus.value;
    return params;
}

function renderUsers() {
    if (!usersTbody || !userRowTemplate) return;

    const auth = getAuth();
    const isAdmin = auth?.role === "Admin";
    const currentEmail = normalizeText(auth?.email);

    usersTbody.replaceChildren();

    if (loadedUsers.length === 0) {
        usersTableWrapper.hidden = true;
        usersEmpty.hidden = false;
        return;
    }

    usersTableWrapper.hidden = false;
    usersEmpty.hidden = true;

    for (const user of loadedUsers) {
        const row = userRowTemplate.content.cloneNode(true);
        const isSelf = Boolean(currentEmail) && normalizeText(user.email) === currentEmail;
        const canDelete = (isAdmin && !isSelf) || (!isAdmin && isSelf);

        row.querySelector('[data-field="fullName"]').textContent = user.fullName;
        row.querySelector('[data-field="email"]').textContent = user.email;

        const roleLabel = USER_ROLES[user.role] || user.role;
        const roleIcon = USER_ROLE_ICONS[user.role] || "bi-person-fill text-secondary";
        renderIconIndicator(row.querySelector('[data-field="role"]'), roleIcon, roleLabel);

        const deleteButton = row.querySelector('[data-action="delete-user"]');
        if (canDelete) {
            deleteButton.dataset.id = user.id;
            deleteButton.dataset.self = String(isSelf);
            setIconButton(deleteButton, isSelf ? "bi-person-x" : "bi-trash", isSelf ? "Excluir minha conta" : "Excluir usuário");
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

    const auth = getAuth();
    const isCustomer = auth?.role === "Customer";

    if (isCustomer) {
        const userId = getCurrentUserId();
        if (!userId) {
            loadedUsers = [];
            renderUsers();
            return;
        }

        usersEmpty.hidden = true;
        setLoading(usersTableWrapper, true, "Carregando seus dados...");
        setLoading(reloadUsersButton, true, "Atualizando seus dados...", false);

        try {
            const { data } = await api.get(`/api/v1/users/${userId}`);
            loadedUsers = data ? [data] : [];
            usersPaginator.clear();
            renderUsers();
        } catch (error) {
            loadedUsers = [];
            usersPaginator.clear();
            renderUsers();
            showMessage(getErrorMessage(error), "danger");
        } finally {
            setLoading(usersTableWrapper, false);
            setLoading(reloadUsersButton, false, "", false);
        }

        return;
    }

    const params = {
        ...usersPaginator.getParams(),
        ...getUserFilterParams()
    };

    usersEmpty.hidden = true;
    setLoading(usersTableWrapper, true, "Buscando usuários...");
    setLoading(reloadUsersButton, true, "Atualizando usuários...", false);

    try {
        const { data } = await api.get("/api/v1/users", { params });
        loadedUsers = Array.isArray(data?.items) ? data.items : [];
        usersPaginator.update(data);
        renderUsers();
    } catch (error) {
        loadedUsers = [];
        usersPaginator.clear();
        renderUsers();
        showMessage(getErrorMessage(error), "danger");
    } finally {
        setLoading(usersTableWrapper, false);
        setLoading(reloadUsersButton, false, "", false);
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

    setLoading(saveUserButton, true, "Salvando usuário...");

    try {
        await api.post("/api/v1/users", payload);

        userForm.reset();
        resetCitySelect(userCitySelect);
        showMessage("Usuário salvo com sucesso.");
        await loadUsers();
    } catch (error) {
        showMessage(getErrorMessage(error), "danger");
    } finally {
        setLoading(saveUserButton, false);
    }
}

async function deleteUser(id, isSelf, triggerButton) {
    if (!id) {
        return;
    }

    const confirmationMessage = isSelf ? "Tem certeza que deseja excluir a sua própria conta?" : "Tem certeza que deseja excluir este usuário?";

    if (!confirm(confirmationMessage)) {
        return;
    }

    setLoading(triggerButton, true, isSelf ? "Excluindo sua conta..." : "Excluindo usuário...");

    try {
        await api.delete(`/api/v1/users/${id}`);

        if (isSelf) {
            clearAuth();
            window.location.replace("/Guest");
            return;
        }

        usersPaginator.adjustAfterDelete(loadedUsers.length);
        showMessage("Usuário excluído com sucesso.");
        await loadUsers();
    } catch (error) {
        showMessage(getErrorMessage(error), "danger");
    } finally {
        setLoading(triggerButton, false);
    }
}

if (userForm) {
    userForm.addEventListener("submit", createUser);
}

if (usersSearchForm) {
    const debouncedLoadUsers = debounce(() => {
        usersPaginator.reset();
        loadUsers();
    });
    usersSearchForm.addEventListener("submit", event => event.preventDefault());
    usersSearchQuery.addEventListener("input", debouncedLoadUsers);
    usersFilterRole.addEventListener("change", () => {
        usersPaginator.reset();
        loadUsers();
    });
    usersFilterStatus.addEventListener("change", () => {
        usersPaginator.reset();
        loadUsers();
    });
}

if (usersSection) {
    usersSection.addEventListener("click", event => {
        const button = event.target.closest("[data-action]");
        if (!button) return;

        if (button.dataset.action === "reload-users") {
            loadUsers();
        } else if (button.dataset.action === "export-users-page") {
            downloadCsv("/api/v1/users/export", { ...usersPaginator.getParams(), ...getUserFilterParams(), exportAll: false }, "usuarios-pagina.csv", getCsvToggleButton(button));
        } else if (button.dataset.action === "export-users-all") {
            downloadCsv("/api/v1/users/export", { ...getUserFilterParams(), exportAll: true }, "usuarios.csv", getCsvToggleButton(button));
        } else if (button.dataset.action === "delete-user") {
            deleteUser(button.dataset.id, button.dataset.self === "true", button);
        } else if (button.dataset.action === "clear-user-search") {
            usersSearchForm.reset();
            usersPaginator.reset();
            loadUsers();
        }
    });
}

if (isAuthenticated()) {
    if (getAuth()?.role === "Customer") {
        if (usersPageTitle) usersPageTitle.textContent = "Minha Conta";
        if (usersPageSubtitle) usersPageSubtitle.textContent = "Visualize os dados da sua conta ou solicite a exclusão.";
        if (usersHeading) usersHeading.textContent = "Meus dados";
    } else {
        initLocationSelects(userStateSelect, userCitySelect);
    }

    loadUsers();
}
