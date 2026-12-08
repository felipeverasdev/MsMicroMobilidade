const usersSection = document.getElementById("users");
const userForm = document.getElementById("user-form");
const usersTbody = document.getElementById("users-tbody");
const userRowTemplate = document.getElementById("user-row-template");

async function loadUsers() {
    try {
        const { data } = await api.get("/api/v1/users");
        usersTbody.replaceChildren();

        for (const user of data) {
            const row = userRowTemplate.content.cloneNode(true);
            row.querySelector('[data-field="id"]').textContent = user.id;
            row.querySelector('[data-field="fullName"]').textContent = user.fullName;
            row.querySelector('[data-field="email"]').textContent = user.email;
            row.querySelector('[data-field="role"]').textContent = USER_ROLES[user.role] || user.role;
            row.querySelector('[data-action="delete-user"]').dataset.id = user.id;
            usersTbody.appendChild(row);
        }
    } catch (error) {
        showMessage(getErrorMessage(error), "danger");
    }
}

async function createUser(event) {
    event.preventDefault();
    const form = new FormData(userForm);

    const payload = {
        fullName: form.get("fullName"),
        email: form.get("email"),
        cpf: form.get("cpf"),
        role: form.get("role"),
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
        await api.post("/api/v1/users", payload);
        userForm.reset();
        showMessage("Usuário cadastrado com sucesso.");
        await loadUsers();
    } catch (error) {
        showMessage(getErrorMessage(error), "danger");
    }
}

async function deleteUser(id) {
    if (!confirm(`Excluir usuário #${id}?`)) {
        return;
    }

    try {
        await api.delete(`/api/v1/users/${id}`);
        showMessage(`Usuário #${id} excluído.`);
        await loadUsers();
    } catch (error) {
        showMessage(getErrorMessage(error), "danger");
    }
}

userForm.addEventListener("submit", createUser);

usersSection.addEventListener("click", (event) => {
    const button = event.target.closest("[data-action]");
    if (!button) {
        return;
    }

    if (button.dataset.action === "reload-users") {
        loadUsers();
    }

    if (button.dataset.action === "delete-user") {
        deleteUser(button.dataset.id);
    }
});

loadUsers();
