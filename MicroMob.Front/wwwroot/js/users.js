const usersSection = document.getElementById("users");
const userForm = document.getElementById("user-form");
const usersTbody = document.getElementById("users-tbody");
const userRowTemplate = document.getElementById("user-row-template");

async function loadUsers() {
    try {
        const { data } = await api.get("/api/v1/users");
        usersTbody.replaceChildren();

        if (!data || data.length === 0) {
            usersTbody.innerHTML = `<tr><td class="text-center text-warning">Nenhum usuário encontrado.</td></tr>`;
            return;
        }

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
        fullName: form.get("fullName")?.trim(),
        email: form.get("email")?.trim().toLowerCase(),
        cpf: form.get("cpf")?.replace(/\D/g, ''),
        role: form.get("role")?.trim(),
        address: {
            street: form.get("street")?.trim(),
            number: form.get("number")?.trim(),
            neighborhood: form.get("neighborhood")?.trim(),
            city: form.get("city")?.trim(),
            state: form.get("state")?.trim(),
            zipCode: form.get("zipCode")?.replace(/\D/g, ''),
            complement: form.get("complement") || null
        }
    };

    const requiredFields = [
        payload.fullName, payload.email, payload.cpf, payload.role, payload.address.street, payload.address.number, payload.address.neighborhood, payload.address.city, payload.address.state, payload.address.zipCode
    ];

    if (requiredFields.some(field => !field || !String(field))) {
        showMessage("Por favor, preencha todos os campos obrigatórios.", "danger");
        return;
    }

    if (payload.fullName.length < 3) {
        showMessage("O nome deve conter ao menos 3 caracteres.", "danger");
        return;
    }

    const nameRegex = /^[A-Za-zÀ-ÿ\s]+$/;
    if (!nameRegex.test(payload.fullName)) {
        showMessage("O nome deve conter apenas letras.", "danger");
        return;
    }

    if (!isValid(payload.email, "e-mail")) {
        showMessage("Por favor, informe um e-mail válido.", "danger");
        return;
    }

    if (!isValid(payload.cpf, "cpf")) {
        showMessage("Por favor, informe um CPF válido.", "danger");
        return;
    }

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

function isValid(field, format) {
    if (!field || !format)
        return;

    if (format === "cpf") {
        if (field.length !== 11) {
            return false;
        }
        if (/^(\d)\1{10}$/.test(field)) {
            return false;
        }
    }

    if (format === "e-mail") {
        const emailRegex = /^[^\s@]+@[^\s@]+\.[^\s@]+$/;
        if (!emailRegex.test(field)) {
            return false;
        }
    }

    if (format === "cep") {
        if (field.length !== 8) {
            return false;
        }
        if (/^(\d)\1{7}$/.test(field)) {
            return false;
        }
    }

    return true;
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
