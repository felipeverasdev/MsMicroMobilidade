const registerForm = document.getElementById("register-form");
const registerStateSelect = document.getElementById("register-state");
const registerCitySelect = document.getElementById("register-city");

async function handleRegister(event) {
    event.preventDefault();
    clearFormErrors(registerForm);

    const payload = buildUserPayload(registerForm, "Customer");

    if (!validateUserPayload(payload, registerForm)) {
        showMessage("Corrija os campos destacados antes de cadastrar.", "danger");
        return;
    }

    try {
        await api.post("/api/v1/users", payload);
        const { data: auth } = await api.post("/api/v1/auth/login", {
            email: payload.email,
            password: payload.password
        });

        setAuth(auth);
        window.location.replace("/");
    } catch (error) {
        showMessage(getErrorMessage(error), "danger");
    }
}

if (registerForm) {
    registerForm.addEventListener("submit", handleRegister);
    initLocationSelects(registerStateSelect, registerCitySelect);
}
